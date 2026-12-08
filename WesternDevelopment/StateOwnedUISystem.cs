using Colossal.Entities;
using Colossal.UI.Binding;
using Game;
using Game.Buildings;
using Game.City;
using Game.Simulation;
using Game.UI;
using Game.UI.InGame;
using Unity.Entities;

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

		protected override void OnCreate()
		{
			base.OnCreate();
			m_CitySystem = World.GetOrCreateSystemManaged<CitySystem>();
			m_SelectedInfoSystem = World.GetOrCreateSystemManaged<SelectedInfoUISystem>();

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
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "buildings", () => StateOwnedDividendSystem.TrackedBuildings));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedRate", GetSelectedRate));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedMaxRate", GetSelectedMaxRate));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedCompanyThisMonthProfit", GetSelectedCompanyThisMonthProfit));
			AddUpdateBinding(new GetterValueBinding<int>(kGroup, "selectedCompanyLastMonthProfit", GetSelectedCompanyLastMonthProfit));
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

