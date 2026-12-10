using Game;
using Game.Buildings;
using Game.Companies;
using Game.Economy;
using Game.Prefabs;
using Game.Simulation;
using Unity.Collections;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Tracks realized month-to-date cash change for the company panel.
	///
	/// The native <c>m_Profit</c> is a full-capacity projection. This system instead measures
	/// the change in the company's cash (<c>Resource.Money</c>) since the start of the month,
	/// adding back state-owned dividends (a distribution, not an operating expense). Cash is
	/// used deliberately instead of <c>CompanyStatisticData.m_Worth</c>: worth revalues stock at
	/// market prices, which masks a genuine cash drain (money spent on goods shows up as stock,
	/// not as a loss).
	///
	/// The baseline is only captured once the company has actually moved into a building
	/// (<see cref="PropertyRenter"/>), so initial assets injected at spawn are never mistaken
	/// for profit. Saves created by the old worth-based version are detected via
	/// <see cref="WesternDevelopmentCompanyState.kFlagCashBaselineReady"/> and re-baselined.
	///
	/// Data is stored in the stable <see cref="WesternDevelopmentCompanyState"/> envelope.
	/// </summary>
	[UpdateAfter(typeof(CompanyEconomyStatisticSystem))]
	public partial class CompanyMonthlyProfitSystem : GameSystemBase
	{
		private const int kUpdatesPerDay = 128;
		private const int kUpdateGroups = 16;

		private SimulationSystem m_SimulationSystem;
		private EntityQuery m_CompanyQuery;

		protected override void OnCreate()
		{
			base.OnCreate();
			m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
			m_CompanyQuery = GetEntityQuery(
				ComponentType.ReadOnly<CompanyStatisticData>(),
				ComponentType.ReadOnly<UpdateFrame>(),
				ComponentType.ReadOnly<PropertyRenter>(),
				ComponentType.Exclude<PrefabData>());
			Mod.LogSummary("CompanyMonthlyProfitSystem created");
		}

		public override int GetUpdateInterval(SystemUpdatePhase phase)
		{
			return 262144 / (kUpdatesPerDay * kUpdateGroups);
		}

		protected override void OnUpdate()
		{
			if (m_CompanyQuery.IsEmptyIgnoreFilter)
				return;

			var updateFrame = SimulationUtils.GetUpdateFrame(
				m_SimulationSystem.frameIndex, kUpdatesPerDay, kUpdateGroups);
			var month = (int)(m_SimulationSystem.frameIndex / 262144u);
			var companies = m_CompanyQuery.ToEntityArray(Allocator.Temp);
			try
			{
				for (var i = 0; i < companies.Length; i++)
				{
					var company = companies[i];
					if (EntityManager.GetSharedComponent<UpdateFrame>(company).m_Index != updateFrame)
						continue;
					if (!EntityManager.HasBuffer<Resources>(company))
						continue;

					var cash = EconomyUtils.GetResources(
						Resource.Money, EntityManager.GetBuffer<Resources>(company));

					if (!EntityManager.HasComponent<WesternDevelopmentCompanyState>(company))
					{
						// First sight of a settled company: capture its cash as the baseline.
						EntityManager.AddComponentData(company, new WesternDevelopmentCompanyState
						{
							m_Version = WesternDevelopmentCompanyState.CurrentVersion,
							m_Flags = WesternDevelopmentCompanyState.kFlagCashBaselineReady,
							m_Month = month,
							m_CashAtMonthStart = cash,
						});
						continue;
					}

					var data = EntityManager.GetComponentData<WesternDevelopmentCompanyState>(company);
					var ready = (data.m_Flags & WesternDevelopmentCompanyState.kFlagCashBaselineReady) != 0;
					if (!ready)
					{
						// Old worth-based save: discard its stale baseline and start fresh this month.
						data.m_Flags |= WesternDevelopmentCompanyState.kFlagCashBaselineReady;
						data.m_Month = month;
						data.m_CashAtMonthStart = cash;
						data.m_ThisMonthProfit = 0;
						data.m_LastMonthProfit = 0;
						data.m_OwnDividendThisMonth = 0;
					}
					else if (data.m_Month != month)
					{
						data.m_LastMonthProfit = data.m_ThisMonthProfit;
						data.m_ThisMonthProfit = 0;
						data.m_CashAtMonthStart = cash;
						data.m_OwnDividendThisMonth = 0;
						data.m_Month = month;
					}
					else
					{
						data.m_ThisMonthProfit =
							cash - data.m_CashAtMonthStart + data.m_OwnDividendThisMonth;
					}

					EntityManager.SetComponentData(company, data);
				}
			}
			finally
			{
				companies.Dispose();
			}
		}
	}
}
