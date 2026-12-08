using Colossal.Entities;
using Colossal.UI.Binding;
using Game.Buildings;
using Game.Companies;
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
		private bool m_LoggedSelection;

		protected override string group => "StateOwnedSection";

		protected override void Reset()
		{
			m_Rate = 0;
			m_Profit = 0;
		}

		[Preserve]
		protected override void OnCreate()
		{
			base.OnCreate();
			Mod.LogSummary("StateOwnedInfoSection created");
		}

		protected override void OnUpdate()
		{
			visible = EntityManager.HasComponent<StateOwnedBuildingData>(selectedEntity);
		}

		protected override void OnProcess()
		{
			if (!EntityManager.TryGetComponent<StateOwnedBuildingData>(selectedEntity, out var data))
				return;

			m_Rate = data.m_DividendRate;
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
				Mod.LogSummary($"StateOwnedInfoSection processing selected state-owned building: rate={m_Rate} profit={m_Profit}");
			}
		}

		public override void OnWriteProperties(IJsonWriter writer)
		{
			writer.PropertyName("rate");
			writer.Write(m_Rate);
			writer.PropertyName("profit");
			writer.Write(m_Profit);
		}

		[Preserve]
		public StateOwnedInfoSection()
		{
		}
	}
}
