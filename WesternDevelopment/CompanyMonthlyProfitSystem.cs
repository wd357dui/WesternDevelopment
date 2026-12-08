using Game;
using Game.Companies;
using Game.Prefabs;
using Game.Simulation;
using Unity.Collections;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Tracks actual month-to-date company value change for the company panel.
	///
	/// The native <c>m_Profit</c> is a projection. This system instead compares the current
	/// <see cref="CompanyStatisticData.m_Worth"/> (cash + inventory + cargo) with the worth at
	/// the start of the month, and adds back state-owned dividends (a distribution, not an
	/// expense). The result is actual, not a forecast, but includes inventory revaluation.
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

					var statistic = EntityManager.GetComponentData<CompanyStatisticData>(company);
					if (!EntityManager.HasComponent<WesternDevelopmentCompanyState>(company))
					{
						EntityManager.AddComponentData(company, new WesternDevelopmentCompanyState
						{
							m_Version = WesternDevelopmentCompanyState.CurrentVersion,
							m_Month = month,
							m_WorthAtMonthStart = statistic.m_Worth,
						});
					}


					var data = EntityManager.GetComponentData<WesternDevelopmentCompanyState>(company);
					if (data.m_Month != month)
					{
						data.m_LastMonthProfit = data.m_ThisMonthProfit;
						data.m_ThisMonthProfit = 0;
						data.m_WorthAtMonthStart = statistic.m_Worth;
						data.m_OwnDividendThisMonth = 0;
						data.m_Month = month;
					}
					else
					{
						data.m_ThisMonthProfit =
							statistic.m_Worth - data.m_WorthAtMonthStart + data.m_OwnDividendThisMonth;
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
