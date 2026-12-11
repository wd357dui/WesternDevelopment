using Colossal.Entities;
using Colossal.UI.Binding;
using Game.Buildings;
using Game.Companies;
using Game.Economy;
using Game.Prefabs;
using Game.UI.InGame;
using Unity.Entities;
using UnityEngine.Scripting;

namespace WesternDevelopment
{
	/// <summary>
	/// Info-panel section for state-owned buildings. The neighboring UI mod renders it by
	/// registering a React component under this type's full name, and
	/// <see cref="StateOwnedUISystem"/> adds it to the middle section list.
	/// </summary>
	public partial class StateOwnedInfoSection : InfoSectionBase
	{
		private int m_Rate;
		private int m_Profit;
		private int m_PaidThisMonth;
		private int m_LastMonthPaid;
		private bool m_LoggedSelection;

		protected override string group => "StateOwnedSection";

		protected override void Reset()
		{
			m_Rate = 0;
			m_Profit = 0;
			m_PaidThisMonth = 0;
			m_LastMonthPaid = 0;
		}

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			Mod.LogSummary("StateOwnedInfoSection created");
		}

		protected override void OnUpdate()
		{
			visible = EntityManager.HasComponent<StateOwnedBuildingData>(selectedEntity) &&
			          !IsResidentialBuilding();
		}

		/// <summary>
		/// Purely residential signature buildings have no company tenants, so they never
		/// pay dividends. Hiding the whole section avoids a misleading zero-rate slider.
		/// A building is residential only when it has residential properties and no
		/// economic output (no sellable/manufactured/stored resources).
		/// </summary>
		private bool IsResidentialBuilding()
		{
			if (!EntityManager.TryGetComponent<BuildingPropertyData>(selectedPrefab, out var properties))
				return false;
			return properties.m_ResidentialProperties > 0 &&
			       properties.m_AllowedSold == Resource.NoResource &&
			       properties.m_AllowedManufactured == Resource.NoResource &&
			       properties.m_AllowedStored == Resource.NoResource;
		}

		protected override void OnProcess()
		{
			if (!EntityManager.HasComponent<StateOwnedBuildingData>(selectedEntity))
				return;

			if (EntityManager.TryGetComponent<WesternDevelopmentBuildingState>(selectedEntity, out var state))
			{
				m_Rate = state.m_DividendRate < 0 ? 0 : state.m_DividendRate;
				m_PaidThisMonth = ToInt(state.m_PaidThisMonth);
				m_LastMonthPaid = ToInt(state.m_LastMonthPaid);
			}
			else
			{
				// Freshly placed building: the dividend system creates its state on the next tick.
				m_Rate = 0;
				m_PaidThisMonth = 0;
				m_LastMonthPaid = 0;
			}

			m_Profit = 0;

			// The company statistic is the same monthly projection the dividend system uses,
			// so the UI can show the expected monthly payout next to the rate slider.
			if (EntityManager.HasBuffer<Renter>(selectedEntity))
			{
				var renters = EntityManager.GetBuffer<Renter>(selectedEntity);
				for (var i = 0; i < renters.Length; i++)
				{
					var company = renters[i].m_Renter;
					if (company != Entity.Null &&
						EntityManager.TryGetComponent<CompanyStatisticData>(company, out var statistic))
					{
						// A building can host more than one company; the dividend system
						// settles each renter, so the projection must sum them too.
						m_Profit += statistic.m_Profit;
					}
				}
			}

			if (!m_LoggedSelection)
			{
				m_LoggedSelection = true;
				Mod.LogSummary(
					$"StateOwnedInfoSection processing selected state-owned building: " +
					$"rate={m_Rate} profit={m_Profit} paidThisMonth={m_PaidThisMonth}");
			}
		}

		public override void OnWriteProperties(IJsonWriter writer)
		{
			writer.PropertyName("rate");
			writer.Write(m_Rate);
			writer.PropertyName("profit");
			writer.Write(m_Profit);
			writer.PropertyName("paidThisMonth");
			writer.Write(m_PaidThisMonth);
			writer.PropertyName("lastMonthPaid");
			writer.Write(m_LastMonthPaid);
		}

		private static int ToInt(long value) =>
			value > int.MaxValue ? int.MaxValue : (int)value;

		[Preserve]
		public StateOwnedInfoSection()
		{
		}
	}
}
