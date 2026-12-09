using System;
using System.Collections.Generic;
using Colossal.Entities;
using Colossal.UI.Binding;
using Game;
using Game.Buildings;
using Game.City;
using Game.Common;
using Game.Companies;
using Game.Economy;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Game.UI;
using Game.UI.InGame;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WesternDevelopment
{
	/// <summary>
	/// Exposes state-owned dividend status to the React UI module through the
	/// Colossal binding system. The UI reads these values with
	/// <c>bindValue("StateOwned", name)</c> from <c>cs2/api</c>.
	/// </summary>
	public partial class StateOwnedUISystem : UISystemBase
	{
		private const string kGroup = "StateOwned";

		private CitySystem m_CitySystem;
		private SelectedInfoUISystem m_SelectedInfoSystem;
		private NameSystem m_NameSystem;
		private EntityQuery m_BuildingQuery;

		protected override void OnCreate()
		{
			base.OnCreate();
			m_CitySystem = World.GetOrCreateSystemManaged<CitySystem>();
			m_SelectedInfoSystem = World.GetOrCreateSystemManaged<SelectedInfoUISystem>();
			m_NameSystem = World.GetOrCreateSystemManaged<NameSystem>();
			// Real, placed building instances only. The marker also lives on prefabs, and
			// tool previews inherit it from the building archetype; exclude both Temp and
			// Deleted so hovering a zone cannot add ghost rows to the management list.
			m_BuildingQuery = GetEntityQuery(
				ComponentType.ReadOnly<StateOwnedBuildingData>(),
				ComponentType.ReadOnly<Building>(),
				ComponentType.ReadOnly<PrefabRef>(),
				ComponentType.Exclude<PrefabData>(),
				ComponentType.Exclude<Temp>(),
				ComponentType.Exclude<Deleted>(),
				ComponentType.Exclude<Placeholder>());

			// Register our info-panel section directly instead of patching
			// SelectedInfoUISystem.OnCreate: the section list is written every frame, so
			// adding it here is enough and does not depend on Harmony timing.
			var section = World.GetOrCreateSystemManaged<StateOwnedInfoSection>();
			m_SelectedInfoSystem.AddMiddleSection(section);
			Mod.LogSummary("StateOwnedInfoSection registered to middle sections");

			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "cash", GetCash));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "paidThisMonth", () => ToInt(StateOwnedDividendSystem.PaidThisMonth)));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "lastMonthPaid", () => ToInt(StateOwnedDividendSystem.LastMonthPaid)));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "totalPaid", () => ToInt(StateOwnedDividendSystem.TotalDividendPaid)));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "expectedDividend", () => StateOwnedDividendSystem.ExpectedMonthlyDividend));
			// Count from this UI system's own query, the same source as buildingRows, so the
			// header count matches the list on the very first UIUpdate frame. TrackedBuildings
			// is written by StateOwnedDividendSystem only on its slow GameSimulation interval
			// (and returns early before a city/economy exists), so a freshly loaded save shows
			// 0 until the first dividend tick advances simulation.
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "buildings", () => m_BuildingQuery.CalculateEntityCount()));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedRate", GetSelectedRate));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedMaxRate", GetSelectedMaxRate));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedCompanyThisMonthProfit", GetSelectedCompanyThisMonthProfit));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedCompanyLastMonthProfit", GetSelectedCompanyLastMonthProfit));
			AddUpdateBinding(new RawValueBinding(kGroup, "buildingRows", WriteBuildingRows));
			AddBinding(new TriggerBinding<int, int, int>(kGroup, "setBuildingRate", SetBuildingRate));
			AddBinding(new TriggerBinding<int>(kGroup, "setAllBuildingRates", SetAllBuildingRates));
			AddBinding(new TriggerBinding<int>(kGroup, "setSelectedRate", SetSelectedRate));
			Mod.LogSummary("StateOwnedUISystem created");
		}

		private int GetCash()
		{
			var city = m_CitySystem.City;
			if (city == Entity.Null || !EntityManager.HasComponent<PlayerMoney>(city))
				return 0;
			return EntityManager.GetComponentData<PlayerMoney>(city).money;
		}

		/// <summary>Rate of the selected state-owned building, or -1 when the selection is not one.</summary>
		private int GetSelectedRate()
		{
			var entity = m_SelectedInfoSystem.selectedEntity;
			if (entity == Entity.Null || !EntityManager.HasComponent<StateOwnedBuildingData>(entity))
				return -1;

			if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(entity, out var state))
			{
				if (state.m_DividendRate < 0)
					return 0;
				if (state.m_DividendRate > 0)
					return state.m_DividendRate;
			}

			// Not migrated yet: show the global default this building would inherit.
			var legacy = EntityManager.GetComponentData<StateOwnedBuildingData>(entity).m_DividendRate;
			if (legacy < 0)
				return 0;
			if (legacy > 0)
				return legacy;
			var isIndustry = !EntityManager.HasComponent<Signature>(entity);
			return isIndustry
				? Mod.Settings?.IndustryDividendRate ?? 30
				: Mod.Settings?.SignatureDividendRate ?? 50;
		}

		/// <summary>
		/// Ceiling of the selected building's rate: the global default for its category is the
		/// maximum, as documented on <see cref="StateOwnedBuilding"/>. Legacy saves that already
		/// hold a rate above the current default remain adjustable (they cannot be raised further).
		/// </summary>
		private int GetSelectedMaxRate()
		{
			var entity = m_SelectedInfoSystem.selectedEntity;
			if (entity == Entity.Null || !EntityManager.HasComponent<StateOwnedBuildingData>(entity))
				return -1;

			if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(entity, out var state))
			{
				if (state.m_RateCeiling < 0)
					return 0;
				return state.m_RateCeiling > 100 ? 100 : state.m_RateCeiling;
			}

			// Not migrated yet: keep the old behavior so the slider still works this frame.
			var isIndustry = !EntityManager.HasComponent<Signature>(entity);
			var ceiling = isIndustry
				? Mod.Settings?.IndustryDividendRate ?? 30
				: Mod.Settings?.SignatureDividendRate ?? 50;
			var rate = EntityManager.GetComponentData<StateOwnedBuildingData>(entity).m_DividendRate;

			if (ceiling < 0)
				ceiling = 0;
			if (ceiling > 100)
				ceiling = 100;
			return rate > ceiling ? rate : ceiling;
		}

		private int GetSelectedCompanyThisMonthProfit()
		{
			return GetSelectedCompanyMonthlyProfit(true);
		}

		private int GetSelectedCompanyLastMonthProfit()
		{
			return GetSelectedCompanyMonthlyProfit(false);
		}

		/// <summary>
		/// Sum the actual month-to-date (or previous-month) net worth change of every
		/// company renting the selected building. Not a projection.
		/// </summary>
		private int GetSelectedCompanyMonthlyProfit(bool thisMonth)
		{
			var entity = m_SelectedInfoSystem.selectedEntity;
			if (entity == Entity.Null || !EntityManager.HasBuffer<Renter>(entity))
				return 0;

			var sum = 0;
			var renters = EntityManager.GetBuffer<Renter>(entity);
			for (var i = 0; i < renters.Length; i++)
			{
				var company = renters[i].m_Renter;
				if (company == Entity.Null)
					continue;
				if (EntityManager.TryGetComponent<WesternDevelopmentCompanyState>(company, out var state))
				{
					sum += thisMonth ? state.m_ThisMonthProfit : state.m_LastMonthProfit;
				}

			}
			return sum;
		}

		/// <summary>Row data for the state-owned building management list.</summary>
		private struct BuildingRow
		{
			public Entity Entity;
			public string Name;
			public int Rate;
			public int Ceiling;
			public int Expected;
			public long PaidThisMonth;
			public long LastMonthPaid;
			public bool Signature;
			public int CompanyProfit;
			public long CompanyCash;
			public int CompanyCount;
		}

		/// <summary>
		/// Writes every state-owned building instance for the management panel. Rows are sorted
		/// by expected dividend (descending) so the most valuable buildings come first; the UI
		/// keeps that order stable while values update.
		/// </summary>
		private void WriteBuildingRows(IJsonWriter writer)
		{
			List<BuildingRow> rows;
			try
			{
				rows = CollectBuildingRows();
			}
			catch (Exception exception)
			{
				Mod.log.Error(exception, "Failed to collect state-owned building rows");
				rows = new List<BuildingRow>();
			}

			writer.ArrayBegin((uint)rows.Count);
			for (var i = 0; i < rows.Count; i++)
			{
				var row = rows[i];
				writer.TypeBegin("WesternDevelopment.StateOwnedBuildingRow");
				writer.PropertyName("entityIndex");
				writer.Write(row.Entity.Index);
				writer.PropertyName("entityVersion");
				writer.Write(row.Entity.Version);
				writer.PropertyName("name");
				writer.Write(row.Name);
				writer.PropertyName("rate");
				writer.Write(row.Rate);
				writer.PropertyName("ceiling");
				writer.Write(row.Ceiling);
				writer.PropertyName("expected");
				writer.Write(row.Expected);
				writer.PropertyName("paidThisMonth");
				writer.Write(ToInt(row.PaidThisMonth));
				writer.PropertyName("lastMonthPaid");
				writer.Write(ToInt(row.LastMonthPaid));
				writer.PropertyName("signature");
				writer.Write(row.Signature ? 1 : 0);
				writer.PropertyName("companyProfit");
				writer.Write(row.CompanyProfit);
				writer.PropertyName("companyCash");
				writer.Write(ToInt(row.CompanyCash));
				writer.PropertyName("companyCount");
				writer.Write(row.CompanyCount);
				writer.TypeEnd();
			}
			writer.ArrayEnd();
		}

		private List<BuildingRow> CollectBuildingRows()
		{
			var rows = new List<BuildingRow>();
			var buildings = m_BuildingQuery.ToEntityArray(Allocator.Temp);
			try
			{
				for (var i = 0; i < buildings.Length; i++)
				{
					var entity = buildings[i];
					var legacy = EntityManager.GetComponentData<StateOwnedBuildingData>(entity);
					GetRateAndCeiling(entity, legacy, out var rate, out var ceiling);

					var expected = 0f;
					var companyProfit = 0;
					var companyCash = 0L;
					var companyCount = 0;
					if (EntityManager.HasBuffer<Renter>(entity))
					{
						var renters = EntityManager.GetBuffer<Renter>(entity);
						for (var r = 0; r < renters.Length; r++)
						{
							var company = renters[r].m_Renter;
							if (company == Entity.Null ||
								!EntityManager.HasComponent<CompanyData>(company))
								continue;

							companyCount++;
							if (EntityManager.TryGetComponent<CompanyStatisticData>(company, out var statistic))
							{
								companyProfit += statistic.m_Profit;
								if (rate > 0 && statistic.m_Profit > 0)
									expected += statistic.m_Profit * rate / 100f;
							}
							if (EntityManager.HasBuffer<Resources>(company))
							{
								companyCash += EconomyUtils.GetResources(
									Resource.Money,
									EntityManager.GetBuffer<Resources>(company));
							}
						}
					}

					var paidThisMonth = 0L;
					var lastMonthPaid = 0L;
					if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(entity, out var state))
					{
						paidThisMonth = state.m_PaidThisMonth;
						lastMonthPaid = state.m_LastMonthPaid;
					}

					var name = string.Empty;
					try
					{
						name = m_NameSystem.GetRenderedLabelName(entity);
					}
					catch (Exception exception)
					{
						Mod.LogVerbose($"Could not resolve building name for entity {entity.Index}: {exception.Message}");
					}
					if (string.IsNullOrEmpty(name))
						name = $"#{entity.Index}";

					rows.Add(new BuildingRow
					{
						Entity = entity,
						Name = name,
						Rate = rate,
						Ceiling = ceiling,
						Expected = (int)math.round(expected),
						PaidThisMonth = paidThisMonth,
						LastMonthPaid = lastMonthPaid,
						Signature = EntityManager.HasComponent<Signature>(entity),
						CompanyProfit = companyProfit,
						CompanyCash = companyCash,
						CompanyCount = companyCount,
					});
				}
			}
			finally
			{
				buildings.Dispose();
			}

			rows.Sort((a, b) =>
			{
				var byExpected = b.Expected.CompareTo(a.Expected);
				return byExpected != 0 ? byExpected : string.CompareOrdinal(a.Name, b.Name);
			});
			return rows;
		}

		/// <summary>
		/// Reads the effective rate and ceiling, falling back to the legacy component for
		/// buildings the dividend system has not migrated yet.
		/// </summary>
		private void GetRateAndCeiling(Entity entity, StateOwnedBuildingData legacy, out int rate, out int ceiling)
		{
			if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(entity, out var state))
			{
				rate = state.m_DividendRate > 0 ? state.m_DividendRate : 0;
				ceiling = math.clamp(state.m_RateCeiling, 0, 100);
				return;
			}

			var defaultRate = GetDefaultRate(entity);
			rate = legacy.m_DividendRate == 0 ? defaultRate : legacy.m_DividendRate;
			rate = math.clamp(rate, 0, 100);
			ceiling = math.clamp(math.max(defaultRate, rate), 0, 100);
		}

		private int GetDefaultRate(Entity entity)
		{
			var isIndustry = !EntityManager.HasComponent<Signature>(entity);
			var rate = isIndustry
				? Mod.Settings?.IndustryDividendRate ?? 30
				: Mod.Settings?.SignatureDividendRate ?? 50;
			return math.clamp(rate, 0, 100);
		}

		/// <summary>Sets one building's rate from the management list (0 pauses settlement).</summary>
		private void SetBuildingRate(int index, int version, int rate)
		{
			var entity = new Entity { Index = index, Version = version };
			if (!EntityManager.Exists(entity) ||
				!EntityManager.HasComponent<StateOwnedBuildingData>(entity))
				return;

			if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(entity, out var state))
			{
				var ceiling = math.clamp(state.m_RateCeiling, 0, 100);
				rate = math.clamp(rate, 0, ceiling);
				state.m_DividendRate = rate <= 0 ? -1 : rate;
				EntityManager.SetComponentData(entity, state);
			}
			else
			{
				// The dividend system migrates this value into the base state next update.
				var legacy = EntityManager.GetComponentData<StateOwnedBuildingData>(entity);
				var ceiling = math.clamp(
					math.max(GetDefaultRate(entity), legacy.m_DividendRate > 0 ? legacy.m_DividendRate : 0),
					0,
					100);
				rate = math.clamp(rate, 0, ceiling);
				legacy.m_DividendRate = rate <= 0 ? -1 : rate;
				EntityManager.SetComponentData(entity, legacy);
			}
			Mod.LogVerbose($"State-owned list rate set: entity={entity.Index} rate={rate}");
		}

		/// <summary>
		/// Batch control for the management list. 0 pauses every building; 1 sets every
		/// building to its own ceiling (which also resumes paused ones).
		/// </summary>
		private void SetAllBuildingRates(int mode)
		{
			var buildings = m_BuildingQuery.ToEntityArray(Allocator.Temp);
			var count = buildings.Length;
			try
			{
				for (var i = 0; i < buildings.Length; i++)
				{
					var entity = buildings[i];
					if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(entity, out var state))
					{
						var ceiling = math.clamp(state.m_RateCeiling, 0, 100);
						state.m_DividendRate = mode == 0 || ceiling <= 0 ? -1 : ceiling;
						EntityManager.SetComponentData(entity, state);
					}
					else
					{
						var legacy = EntityManager.GetComponentData<StateOwnedBuildingData>(entity);
						legacy.m_DividendRate = mode == 0 ? -1 : GetDefaultRate(entity);
						EntityManager.SetComponentData(entity, legacy);
					}
				}
			}
			finally
			{
				buildings.Dispose();
			}
			Mod.LogSummary($"State-owned batch rate applied: mode={mode}, buildings={count}");
		}

		private void SetSelectedRate(int rate)
		{
			var entity = m_SelectedInfoSystem.selectedEntity;
			if (entity == Entity.Null || !EntityManager.HasComponent<StateOwnedBuildingData>(entity))
				return;

			var ceiling = GetSelectedMaxRate();
			if (rate > ceiling)
				rate = ceiling;
			var stored = rate <= 0 ? -1 : rate;

			if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(entity, out var state))
			{
				state.m_DividendRate = stored;
				EntityManager.SetComponentData(entity, state);
			}
			else
			{
				// The dividend system will migrate this value into the base state next update.
				var data = EntityManager.GetComponentData<StateOwnedBuildingData>(entity);
				data.m_DividendRate = stored;
				EntityManager.SetComponentData(entity, data);
			}
			Mod.LogVerbose($"State-owned rate set: entity={entity.Index} rate={stored} ceiling={ceiling}");
		}

		/// <summary>PlayerMoney is already capped at 2e9, so the only risk is the long totals.</summary>
		private static int ToInt(long value) => value > int.MaxValue ? int.MaxValue : (int)value;
	}
}

