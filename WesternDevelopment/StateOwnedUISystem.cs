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
		private EntityQuery m_EconomyParameterQuery;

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
			m_EconomyParameterQuery = GetEntityQuery(ComponentType.ReadOnly<EconomyParameterData>());

			// Register our info-panel section directly instead of patching
			// SelectedInfoUISystem.OnCreate: the section list is written every frame, so
			// adding it here is enough and does not depend on Harmony timing.
			var section = World.GetOrCreateSystemManaged<StateOwnedInfoSection>();
			m_SelectedInfoSystem.AddMiddleSection(section);
			m_SelectedInfoSystem.AddMiddleSection(World.GetOrCreateSystemManaged<ConvertToStateOwnedSection>());
			Mod.LogSummary("StateOwnedInfoSection / ConvertToStateOwnedSection registered to middle sections");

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
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "buildings", CountBuildings));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedRate", GetSelectedRate));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedMaxRate", GetSelectedMaxRate));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedCompanyThisMonthProfit", GetSelectedCompanyThisMonthProfit));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedCompanyLastMonthProfit", GetSelectedCompanyLastMonthProfit));
			AddUpdateBinding(new GetterValueBinding<bool>(kGroup, "selectedIsStateOwned", GetSelectedIsStateOwned));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedCompanyTopUp", GetSelectedCompanyTopUp));
			AddUpdateBinding(new RawValueBinding(kGroup, "buildingRows", WriteBuildingRows));
			AddBinding(new TriggerBinding<int, int, int>(kGroup, "setBuildingRate", SetBuildingRate));
			AddBinding(new TriggerBinding<int>(kGroup, "setAllBuildingRates", SetAllBuildingRates));
			AddBinding(new TriggerBinding<int>(kGroup, "setSelectedRate", SetSelectedRate));
			AddBinding(new TriggerBinding<int>(kGroup, "injectCapital", InjectCapital));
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
				return state.m_DividendRate < 0 ? 0 : state.m_DividendRate;

			// Freshly placed, before the dividend system's first tick: report the category
			// default it will adopt.
			return GetDefaultRate(entity);
		}

		/// <summary>
		/// Ceiling of the selected building's rate. It is fixed when the building state is created
		/// and equals the category default at that moment.
		/// </summary>
		private int GetSelectedMaxRate()
		{
			var entity = m_SelectedInfoSystem.selectedEntity;
			if (entity == Entity.Null || !EntityManager.HasComponent<StateOwnedBuildingData>(entity))
				return -1;

			if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(entity, out var state))
				return state.m_RateCeiling < 0 ? 0 : math.min(state.m_RateCeiling, 100);

			// Freshly placed: the ceiling it will adopt is the category default.
			return GetDefaultRate(entity);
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

		/// <summary>
		/// First company tenant of the selected building that can hold money. Capital injection
		/// and cash readout target this one entity (a state-owned building normally has one tenant).
		/// </summary>
		private Entity GetSelectedTenant()
		{
			var entity = m_SelectedInfoSystem.selectedEntity;
			if (entity == Entity.Null || !EntityManager.HasBuffer<Renter>(entity))
				return Entity.Null;

			var renters = EntityManager.GetBuffer<Renter>(entity);
			for (var i = 0; i < renters.Length; i++)
			{
				var company = renters[i].m_Renter;
				if (company != Entity.Null &&
				    EntityManager.HasComponent<CompanyStatisticData>(company) &&
				    EntityManager.HasBuffer<Resources>(company))
					return company;
			}
			return Entity.Null;
		}

		/// <summary>Whether the selected building is state-owned (gates the injection panel).</summary>
		private bool GetSelectedIsStateOwned()
		{
			var entity = m_SelectedInfoSystem.selectedEntity;
			return entity != Entity.Null && EntityManager.HasComponent<StateOwnedBuildingData>(entity);
		}

		/// <summary>
		/// Suggested injection that lifts the tenant above its wage reserve plus a 1000 buffer,
		/// so the next settlement can actually pay dividends. Pre-fill only; the player decides.
		/// </summary>
		private int GetSelectedCompanyTopUp()
		{
			var company = GetSelectedTenant();
			if (company == Entity.Null || m_EconomyParameterQuery.IsEmptyIgnoreFilter)
				return 0;

			var parameters = m_EconomyParameterQuery.GetSingleton<EconomyParameterData>();
			var cash = EconomyUtils.GetResources(Resource.Money, EntityManager.GetBuffer<Resources>(company));
			var reserve = StateOwnedDividendSystem.GetReserve(EntityManager, company, ref parameters);
			var suggestion = (long)reserve + 1000 - cash;
			return suggestion > 0 ? (int)math.min(suggestion, int.MaxValue) : 0;
		}

		/// <summary>
		/// Manual capital injection: city treasury pays, tenant receives cash. The company's
		/// month-start cash baseline is raised by the same amount so the injection is excluded
		/// from the realized cash-flow row (it is a transfer, not operating income). Dividends
		/// remain available immediately because settlement reads the live cash, not the baseline.
		/// </summary>
		private void InjectCapital(int amount)
		{
			if (amount <= 0)
				return;

			var company = GetSelectedTenant();
			var city = m_CitySystem.City;
			if (company == Entity.Null || city == Entity.Null ||
			    !EntityManager.HasComponent<PlayerMoney>(city))
				return;

			var playerMoney = EntityManager.GetComponentData<PlayerMoney>(city);
			if (playerMoney.money < amount)
				return;

			playerMoney.Subtract(amount);
			EntityManager.SetComponentData(city, playerMoney);
			EconomyUtils.AddResources(Resource.Money, amount, EntityManager.GetBuffer<Resources>(company));

			// Keep the injection out of "本月现金流水" by lifting the baseline in step.
			if (EntityManager.TryGetComponent<WesternDevelopmentCompanyState>(company, out var companyState) &&
			    (companyState.m_Flags & WesternDevelopmentCompanyState.kFlagCashBaselineReady) != 0)
			{
				companyState.m_CashAtMonthStart = (int)math.min(
					(long)companyState.m_CashAtMonthStart + amount, int.MaxValue);
				EntityManager.SetComponentData(company, companyState);
			}

			// Force the selected-info panel to re-run CompanySection.OnProcess next frame, so
			// the "账户余额" row (patched by CompanySectionCashPatch to read live cash) updates
			// immediately instead of waiting for the native 256-tick refresh cycle.
			m_SelectedInfoSystem.SetDirty();

			Mod.LogSummary($"Capital injected: company={company.Index} amount={amount}");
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

		/// <summary>
		/// Header count, same source as buildingRows but excluding purely residential
		/// buildings (which are hidden from the management list and never pay dividends).
		/// </summary>
		private int CountBuildings()
		{
			var count = 0;
			var buildings = m_BuildingQuery.ToEntityArray(Allocator.Temp);
			try
			{
				for (var i = 0; i < buildings.Length; i++)
				{
					if (!StateOwnedDividendSystem.IsResidential(EntityManager, buildings[i]))
						count++;
				}
			}
			finally
			{
				buildings.Dispose();
			}
			return count;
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
					if (StateOwnedDividendSystem.IsResidential(EntityManager, entity))
						continue;
					GetRateAndCeiling(entity, out var rate, out var ceiling);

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
		/// Reads the effective rate and ceiling. A freshly placed building whose state has not
		/// been created yet reports its category default for both.
		/// </summary>
		private void GetRateAndCeiling(Entity entity, out int rate, out int ceiling)
		{
			if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(entity, out var state))
			{
				rate = state.m_DividendRate > 0 ? state.m_DividendRate : 0;
				ceiling = math.clamp(state.m_RateCeiling, 0, 100);
				return;
			}

			rate = GetDefaultRate(entity);
			ceiling = rate;
		}

		/// <summary>
		/// Returns the building state, creating it at the category default when the dividend
		/// system has not run for this freshly placed building yet. m_Month is left at -1 so the
		/// dividend system initializes the calendar on its next tick (all counters start at 0).
		/// </summary>
		private WesternDevelopmentBuildingState EnsureState(Entity entity)
			=> StateOwnedDividendSystem.EnsureBuildingState(EntityManager, entity, -1);

		private int GetDefaultRate(Entity entity)
			=> StateOwnedDividendSystem.GetDefaultRate(EntityManager, entity);

		/// <summary>Sets one building's rate from the management list (0 pauses settlement).</summary>
		private void SetBuildingRate(int index, int version, int rate)
		{
			var entity = new Entity { Index = index, Version = version };
			if (!EntityManager.Exists(entity) ||
				!EntityManager.HasComponent<StateOwnedBuildingData>(entity))
				return;

			var state = EnsureState(entity);
			var ceiling = math.clamp(state.m_RateCeiling, 0, 100);
			rate = math.clamp(rate, 0, ceiling);
			state.m_DividendRate = rate <= 0 ? -1 : rate;
			EntityManager.SetComponentData(entity, state);

			if (Mod.LogLevel >= ModLogLevel.Verbose)
				Mod.LogVerbose($"State-owned list rate set: entity={entity.Index} rate={rate}");
		}

		/// <summary>
		/// Batch control for the management list. 0 pauses every building; 1 sets every
		/// building to its own ceiling (which also resumes paused ones).
		/// </summary>
		private void SetAllBuildingRates(int mode)
		{
			var buildings = m_BuildingQuery.ToEntityArray(Allocator.Temp);
			var count = 0;
			try
			{
				for (var i = 0; i < buildings.Length; i++)
				{
					var entity = buildings[i];
					if (StateOwnedDividendSystem.IsResidential(EntityManager, entity))
						continue;
					count++;
					var state = EnsureState(entity);
					var ceiling = math.clamp(state.m_RateCeiling, 0, 100);
					state.m_DividendRate = mode == 0 || ceiling <= 0 ? -1 : ceiling;
					EntityManager.SetComponentData(entity, state);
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

			var state = EnsureState(entity);
			state.m_DividendRate = stored;
			EntityManager.SetComponentData(entity, state);
			Mod.LogVerbose($"State-owned rate set: entity={entity.Index} rate={stored} ceiling={ceiling}");
		}

		/// <summary>PlayerMoney is already capped at 2e9, so the only risk is the long totals.</summary>
		private static int ToInt(long value) => value > int.MaxValue ? int.MaxValue : (int)value;
	}
}

