using System.Text;
using Colossal.Entities;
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
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WesternDevelopment
{
	/// <summary>
	/// Pays a share of each state-owned building's projected monthly profit to the city treasury.
	/// Settlement follows <see cref="CompanyEconomyStatisticSystem"/>: every company is recalculated
	/// <c>kUpdatesPerDay</c> times per day, and this system settles right after each of those updates.
	/// </summary>
	public partial class StateOwnedDividendSystem : GameSystemBase
	{
		/// <summary>Profit statistics are rebuilt this many times per day, per company.</summary>
		private const int kUpdatesPerDay = 128;

		/// <summary>Update groups used by the economy statistics system.</summary>
		private const int kUpdateGroups = 16;

		private const int kMinimumReserve = 1000;
		private const int kReserveWageDays = 3;

		/// <summary>How many settled months of dividend history are kept for the statistics chart.</summary>
		private const int kHistoryMonths = 12;

		/// <summary>Total money paid by this system, used by the budget panel.</summary>
		public static long TotalDividendPaid { get; private set; }

		/// <summary>Money paid during the current in-game month, exposed to the UI.</summary>
		public static long PaidThisMonth { get; private set; }

		/// <summary>Money paid during the previous in-game month, exposed to the UI.</summary>
		public static long LastMonthPaid { get; private set; }

		/// <summary>Number of state-owned building entities seen by the last update.</summary>
		public static int TrackedBuildings { get; private set; }

		/// <summary>
		/// City-wide projection: sum of each state-owned company's monthly profit projection
		/// times its building's dividend rate. It is an estimate based on current stats, not
		/// money already received.
		/// </summary>
		public static int ExpectedMonthlyDividend { get; private set; }

		private CitySystem m_CitySystem;
		private SimulationSystem m_SimulationSystem;
		private PrefabSystem m_PrefabSystem;
		private EntityQuery m_BuildingQuery;
		private EntityQuery m_EconomyParameterQuery;
		private bool m_StartLogged;
		private uint m_NextDiagnosticFrame;

		protected override void OnCreate()
		{
			base.OnCreate();
			m_CitySystem = World.GetOrCreateSystemManaged<CitySystem>();
			m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
			m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			// Settlement and the building count must see the same real instances as the
			// management list: no prefabs, no tool previews, no deleted buildings.
			m_BuildingQuery = GetEntityQuery(
				ComponentType.ReadWrite<StateOwnedBuildingData>(),
				ComponentType.ReadOnly<Building>(),
				ComponentType.ReadOnly<PrefabRef>(),
				ComponentType.Exclude<PrefabData>(),
				ComponentType.Exclude<Temp>(),
				ComponentType.Exclude<Deleted>(),
				ComponentType.Exclude<Placeholder>());
			m_EconomyParameterQuery = GetEntityQuery(ComponentType.ReadOnly<EconomyParameterData>());
			Mod.LogSummary("StateOwnedDividendSystem created");
		}

		public override int GetUpdateInterval(SystemUpdatePhase phase)
		{
			return 262144 / (kUpdatesPerDay * kUpdateGroups);
		}

		protected override void OnUpdate()
		{
			var city = m_CitySystem.City;

			// Only report once a city is actually loaded: the system also updates on the main menu.
			if (!m_StartLogged && city != Entity.Null)
			{
				m_StartLogged = true;
				m_NextDiagnosticFrame = m_SimulationSystem.frameIndex + 2048u;
				Mod.LogSummary(
					$"Dividend system running: economyParams={!m_EconomyParameterQuery.IsEmptyIgnoreFilter}, " +
					$"stateOwnedEntities={m_BuildingQuery.CalculateEntityCount()}");
			}
			if (city == Entity.Null || m_EconomyParameterQuery.IsEmptyIgnoreFilter)
				return;

			if (!EntityManager.HasComponent<WesternDevelopmentCityState>(city))
			{
				EntityManager.AddComponentData(city, new WesternDevelopmentCityState
				{
					m_Version = WesternDevelopmentCityState.CurrentVersion,
				});
			}
			var ledger = EntityManager.GetComponentData<WesternDevelopmentCityState>(city);
			// Load persisted values.
			TotalDividendPaid = ledger.m_TotalPaid;
			PaidThisMonth = ledger.m_PaidThisMonth;
			LastMonthPaid = ledger.m_LastMonthPaid;

			var buildings = m_BuildingQuery.ToEntityArray(Allocator.Temp);
			try
			{
				TrackedBuildings = buildings.Length;
				if (buildings.Length == 0)
				{
					ExpectedMonthlyDividend = 0;
					return;
				}

				var currentMonth = (int)(m_SimulationSystem.frameIndex / 262144u);

				// City-wide expected payout from the current monthly profit projections.
				// This is independent of the per-tick settlement below.
				var expected = 0f;
				for (var i = 0; i < buildings.Length; i++)
				{
					var building = buildings[i];
					var state = EnsureBuildingState(EntityManager, building, currentMonth);
					if (state.m_DividendRate <= 0 || !EntityManager.HasBuffer<Renter>(building))
						continue;

					var renters = EntityManager.GetBuffer<Renter>(building);
					for (var r = 0; r < renters.Length; r++)
					{
						var company = renters[r].m_Renter;
						if (company == Entity.Null ||
							!EntityManager.TryGetComponent<CompanyStatisticData>(company, out var statistic))
							continue;
						if (statistic.m_Profit > 0)
							expected += statistic.m_Profit * state.m_DividendRate / 100f;
					}
				}
				ExpectedMonthlyDividend = (int)math.round(expected);

				var updateFrame = SimulationUtils.GetUpdateFrame(
					m_SimulationSystem.frameIndex, kUpdatesPerDay, kUpdateGroups);
				var parameters = m_EconomyParameterQuery.GetSingleton<EconomyParameterData>();
				var verbose = Mod.LogLevel >= ModLogLevel.Verbose;
				if (verbose && m_SimulationSystem.frameIndex >= m_NextDiagnosticFrame)
				{
					m_NextDiagnosticFrame = m_SimulationSystem.frameIndex + 16384u;
					LogDiagnosticSnapshot(buildings, updateFrame, currentMonth, ref parameters);
				}
				var playerMoney = EntityManager.GetComponentData<PlayerMoney>(city);
				var paidTotal = 0;
				var paidLog = new StringBuilder();

				for (var i = 0; i < buildings.Length; i++)
				{
					var building = buildings[i];
					var state = EnsureBuildingState(EntityManager, building, currentMonth);
					var changed = false;

					// Per-building month roll happens even for paused/no-renter buildings.
					if (state.m_Month != currentMonth)
					{
						state.m_LastMonthPaid = state.m_PaidThisMonth;
						state.m_PaidThisMonth = 0;
						state.m_Month = currentMonth;
						changed = true;
					}

					if (state.m_DividendRate <= 0 || !EntityManager.HasBuffer<Renter>(building))
					{
						if (changed)
							EntityManager.SetComponentData(building, state);
						continue;
					}

					var renters = EntityManager.GetBuffer<Renter>(building);
					for (var r = 0; r < renters.Length; r++)
					{
						var company = renters[r].m_Renter;
						if (company == Entity.Null ||
							!EntityManager.HasComponent<CompanyStatisticData>(company) ||
							!EntityManager.HasBuffer<Resources>(company) ||
							!EntityManager.HasComponent<UpdateFrame>(company))
							continue;
						if (EntityManager.GetSharedComponent<UpdateFrame>(company).m_Index != updateFrame)
							continue;

						var statistic = EntityManager.GetComponentData<CompanyStatisticData>(company);
						if (statistic.m_Profit <= 0)
							continue;

						// m_Profit is the projected profit for one whole day. Each company is
						// recalculated kUpdatesPerDay times per day, so one update owes 1/128 of it.
						state.m_Accumulator +=
							statistic.m_Profit / (float)kUpdatesPerDay * state.m_DividendRate / 100f;
						var due = (int)state.m_Accumulator;
						if (due <= 0)
						{
							// The accumulated remainder is still below one unit; persist it.
							changed = true;
							continue;
						}

						// Whole units belong to this settlement only. Discard any unpaid part instead
						// of turning it into long-term debt; only the fractional remainder is carried.
						state.m_Accumulator -= due;
						var resources = EntityManager.GetBuffer<Resources>(company);
						var cash = EconomyUtils.GetResources(Resource.Money, resources);
						var available = math.max(0, cash - GetReserve(EntityManager, company, ref parameters));
						var pay = math.min(due, available);
						if (pay > 0)
						{
							EconomyUtils.AddResources(Resource.Money, -pay, resources);

							// Per-building actual dividend totals.
							state.m_PaidThisMonth += pay;

							// Add back our dividend when reporting actual company value change:
							// it is a distribution, not an operating expense.
							if (EntityManager.HasComponent<WesternDevelopmentCompanyState>(company))
							{
								var companyState = EntityManager.GetComponentData<WesternDevelopmentCompanyState>(company);
								companyState.m_OwnDividendThisMonth += pay;
								EntityManager.SetComponentData(company, companyState);
							}

							playerMoney.Add(pay);
							paidTotal += pay;
							var paidName = "<none>";
							if (EntityManager.HasComponent<PrefabRef>(building))
							{
								var prefabEntity = EntityManager.GetComponentData<PrefabRef>(building).m_Prefab;
								if (m_PrefabSystem.TryGetPrefab<PrefabBase>(prefabEntity, out var paidPrefab))
									paidName = paidPrefab.name;
							}
							paidLog.Append($" [{paidName}: +{pay}]");
						}
						changed = true;
					}

					if (changed)
						EntityManager.SetComponentData(building, state);
				}

				if (paidTotal > 0)
				{
					EntityManager.SetComponentData(city, playerMoney);
					TotalDividendPaid += paidTotal;
					PaidThisMonth += paidTotal;
					if (verbose)
						Mod.log.Info($"Dividend PAID +{paidTotal}:{paidLog.ToString()}");
				}

				// One in-game day is one calendar month (24h = 1 month in the city date display).
				// At each month boundary, roll the current month's total into "last month" so the
				// panel can show both without double counting.
				var month = m_SimulationSystem.frameIndex / 262144u;
				if ((int)month != ledger.m_Month)
				{
					// Record the month that just ended before resetting its counter, so the
					// statistics chart keeps a rolling 12-month history.
					RecordHistory(city, ledger.m_Month, PaidThisMonth, m_SimulationSystem.frameIndex);
					ledger.m_Month = (int)month;
					LastMonthPaid = PaidThisMonth;
					PaidThisMonth = 0;
					ledger.m_LastMonthPaid = LastMonthPaid;
					ledger.m_PaidThisMonth = 0;
					var sb = new StringBuilder();
					sb.Append($"Dividend month {month}: lastMonth={LastMonthPaid} total={TotalDividendPaid}");
					if (verbose)
						sb.Append(" |");
					for (var i = 0; verbose && i < buildings.Length && i < 8; i++)
					{
						var building = buildings[i];
						var state = EnsureBuildingState(EntityManager, building, currentMonth);
						var prefabName = "<none>";
						if (EntityManager.HasComponent<PrefabRef>(building))
						{
							var prefabEntity = EntityManager.GetComponentData<PrefabRef>(building).m_Prefab;
							if (m_PrefabSystem.TryGetPrefab<PrefabBase>(prefabEntity, out var pb))
								prefabName = pb.name;
						}
						var profit = 0;
						var cash = -1;
						var reserve = -1;
						if (EntityManager.HasBuffer<Renter>(building))
						{
							var renters = EntityManager.GetBuffer<Renter>(building);
							for (var r = 0; r < renters.Length; r++)
							{
								var company = renters[r].m_Renter;
								if (company == Entity.Null)
									continue;
								if (EntityManager.HasComponent<CompanyStatisticData>(company))
									profit = EntityManager.GetComponentData<CompanyStatisticData>(company).m_Profit;
								if (EntityManager.HasBuffer<Resources>(company))
								{
									var resources = EntityManager.GetBuffer<Resources>(company);
									cash = EconomyUtils.GetResources(Resource.Money, resources);
									reserve = GetReserve(EntityManager, company, ref parameters);
								}
								break;
							}
						}
						sb.Append($" [{prefabName}: p={profit} c={cash} r={reserve} a={state.m_Accumulator:F2}]");
					}
					Mod.LogSummary(sb.ToString());
				}

				// Persist the ledger for the next save/load.
				ledger.m_TotalPaid = TotalDividendPaid;
				ledger.m_PaidThisMonth = PaidThisMonth;
				ledger.m_LastMonthPaid = LastMonthPaid;
				EntityManager.SetComponentData(city, ledger);
			}
			finally
			{
				buildings.Dispose();
			}
		}

		/// <summary>
		/// Appends one settled month to the city-wide rolling history (kept in a
		/// <see cref="WesternDevelopmentDividendHistory"/> buffer, newest last, capped at
		/// <see cref="kHistoryMonths"/>).
		/// </summary>
		private void RecordHistory(Entity city, int month, long paid, uint frameIndex)
		{
			if (!EntityManager.HasBuffer<WesternDevelopmentDividendHistory>(city))
				EntityManager.AddBuffer<WesternDevelopmentDividendHistory>(city);

			var history = EntityManager.GetBuffer<WesternDevelopmentDividendHistory>(city);
			history.Add(new WesternDevelopmentDividendHistory
			{
				m_Month = month,
				m_Paid = paid,
				m_FrameIndex = frameIndex,
			});
			while (history.Length > kHistoryMonths)
				history.RemoveAt(0);
		}

		/// <summary>Temporary one-shot dump of the exact entities used by dividend settlement.</summary>
		private void LogDiagnosticSnapshot(
			NativeArray<Entity> buildings,
			uint updateFrame,
			int currentMonth,
			ref EconomyParameterData parameters)
		{
			Mod.log.Info(
				$"Dividend snapshot: frame={m_SimulationSystem.frameIndex}, updateFrame={updateFrame}, buildings={buildings.Length}");
			for (var i = 0; i < buildings.Length && i < 8; i++)
			{
				var building = buildings[i];
				var state = EnsureBuildingState(EntityManager, building, currentMonth);
				var prefabName = "<none>";
				if (EntityManager.HasComponent<PrefabRef>(building) &&
					m_PrefabSystem.TryGetPrefab<PrefabBase>(
						EntityManager.GetComponentData<PrefabRef>(building).m_Prefab, out var prefab))
					prefabName = prefab.name;

				var detail = string.Empty;
				if (EntityManager.HasBuffer<Renter>(building))
				{
					var renters = EntityManager.GetBuffer<Renter>(building);
					detail = $" renters={renters.Length}";
					for (var r = 0; r < renters.Length && r < 3; r++)
					{
						var company = renters[r].m_Renter;
						if (company == Entity.Null)
						{
							detail += $" [r{r}: null]";
							continue;
						}

						var hasStat = EntityManager.HasComponent<CompanyStatisticData>(company);
						var hasResources = EntityManager.HasBuffer<Resources>(company);
						var hasFrame = EntityManager.HasComponent<UpdateFrame>(company);
						var statistic = hasStat ? EntityManager.GetComponentData<CompanyStatisticData>(company) : default;
						var companyFrame = hasFrame ? EntityManager.GetSharedComponent<UpdateFrame>(company).m_Index : 999u;
						var cash = hasResources
							? EconomyUtils.GetResources(Resource.Money, EntityManager.GetBuffer<Resources>(company))
							: -1;
						var reserve = hasResources ? GetReserve(EntityManager, company, ref parameters) : -1;
						var available = hasResources ? math.max(0, cash - reserve) : -1;
						var due = (int)(state.m_Accumulator +
							math.max(0, statistic.m_Profit) / (float)kUpdatesPerDay * state.m_DividendRate / 100f);
						detail +=
							$" [r{r}: stat={hasStat}, res={hasResources}, frame={companyFrame}/{updateFrame}, " +
							$"profit={statistic.m_Profit}, income={statistic.m_Income}, cash={cash}, " +
							$"reserve={reserve}, available={available}, due={due}]";
					}
				}
				else
				{
					detail = " no-renter-buffer";
				}

				Mod.log.Info(
					$"Dividend snapshot: '{prefabName}' entity={building.Index}, rate={state.m_DividendRate}, " +
					$"accumulator={state.m_Accumulator:F3}{detail}");
			}
		}

		/// <summary>
		/// Whether a building is purely residential (has residential properties and no
		/// sellable/manufactured/stored output). Such buildings have no company tenants and
		/// never pay dividends, so both the info-panel section and the management list hide them.
		/// </summary>
		internal static bool IsResidential(EntityManager entityManager, Entity building)
		{
			if (!entityManager.TryGetComponent<PrefabRef>(building, out var prefabRef))
				return false;
			if (!entityManager.TryGetComponent<BuildingPropertyData>(prefabRef.m_Prefab, out var properties))
				return false;
			return properties.m_ResidentialProperties > 0 &&
			       properties.m_AllowedSold == Resource.NoResource &&
			       properties.m_AllowedManufactured == Resource.NoResource &&
			       properties.m_AllowedStored == Resource.NoResource;
		}

		/// <summary>
		/// Whether a placed building can be converted to state-owned: it must be a real
		/// signature building, an extractor-facility hub, or a specialised-industry building (a
		/// company building that manufactures an extractor resource, flagged at runtime by
		/// <see cref="ExtractorProperty"/>). Must not already be state-owned, must not be purely
		/// residential, and must be a real placed instance (not a prefab/tool preview/deleted/
		/// placeholder).
		/// </summary>
		internal static bool CanConvertToStateOwned(
			EntityManager entityManager, PrefabSystem prefabSystem, Entity building)
		{
			if (building == Entity.Null)
				return false;
			if (entityManager.HasComponent<StateOwnedBuildingData>(building))
				return false;
			if (entityManager.HasComponent<PrefabData>(building) ||
			    entityManager.HasComponent<Temp>(building) ||
			    entityManager.HasComponent<Deleted>(building) ||
			    entityManager.HasComponent<Placeholder>(building))
				return false;
			if (IsResidential(entityManager, building))
				return false;
			if (!entityManager.TryGetComponent<PrefabRef>(building, out var prefabRef))
				return false;
			if (!prefabSystem.TryGetPrefab<PrefabBase>(prefabRef.m_Prefab, out var prefab) || prefab == null)
				return false;
			return prefab.TryGet<SignatureBuilding>(out _) ||
			       prefab.TryGet<Game.Prefabs.ExtractorFacility>(out _) ||
			       entityManager.HasComponent<ExtractorProperty>(building);
		}

		/// <summary>
		/// Category default dividend rate (industry vs. signature) from the current settings,
		/// clamped to 0..100. This is the ceiling a freshly placed building adopts.
		/// </summary>
		internal static int GetDefaultRate(EntityManager entityManager, Entity building)
		{
			var isIndustry = !entityManager.HasComponent<Signature>(building);
			var rate = isIndustry
				? Mod.Settings?.IndustryDividendRate ?? 30
				: Mod.Settings?.SignatureDividendRate ?? 50;
			return math.clamp(rate, 0, 100);
		}

		/// <summary>
		/// Returns the building state, creating it at the category default when it does not exist
		/// yet. The ceiling is fixed at creation time, so later global-default changes do not
		/// alter existing buildings. <paramref name="month"/> seeds the calendar; pass -1 to let
		/// the dividend system initialise it on its next tick.
		/// </summary>
		internal static WesternDevelopmentBuildingState EnsureBuildingState(
			EntityManager entityManager, Entity building, int month)
		{
			if (entityManager.TryGetComponent<WesternDevelopmentBuildingState>(building, out var state))
				return state;

			var rate = GetDefaultRate(entityManager, building);
			state = new WesternDevelopmentBuildingState
			{
				m_Version = WesternDevelopmentBuildingState.CurrentVersion,
				m_Month = month,
				m_DividendRate = rate,
				m_RateCeiling = rate,
			};
			entityManager.AddComponentData(building, state);
			return state;
		}

		/// <summary>Cash the company must keep to pay wages; never touched by dividends.</summary>
		internal static int GetReserve(EntityManager entityManager, Entity company, ref EconomyParameterData parameters)
		{
			var wage = 0;
			if (entityManager.HasBuffer<Employee>(company))
				wage = EconomyUtils.CalculateTotalWage(entityManager.GetBuffer<Employee>(company), ref parameters);
			// CalculateTotalWage returns a monthly wage, so keep only a few days of it.
			return math.max(kMinimumReserve, wage * kReserveWageDays / 30);
		}
	}
}

