using Colossal.Entities;
using Colossal.UI.Binding;
using Game.Buildings;
using Game.Citizens;
using Game.City;
using Game.Common;
using Game.Companies;
using Game.Prefabs;
using Game.Simulation;
using Game.UI;
using Game.UI.InGame;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace WesternDevelopment
{
	/// <summary>
	/// Publishes, for the currently selected building, the pollution level it would have
	/// without the advanced dioxin upgrade. The UI uses this to show which levels were lowered.
	/// </summary>
	public partial class PollutionReductionUISystem : UISystemBase
	{
		private const string kBindingGroup = "WesternDevelopment";
		private const string kGroundPreLevelBinding = "groundPreLevel";
		private const string kAirPreLevelBinding = "airPreLevel";
		private const string kActiveBinding = "active";

		private PrefabSystem m_PrefabSystem;
		private AdvancedDioxinUpgradeSystem m_UpgradeSystem;
		private SelectedInfoUISystem m_SelectedInfo;

		private EntityQuery m_UIConfigQuery;
		private EntityQuery m_PollutionParameterQuery;
		private EntityQuery m_CityModifierQuery;

		private ComponentLookup<PrefabRef> m_PrefabRefs;
		private ComponentLookup<BuildingData> m_BuildingDatas;
		private ComponentLookup<SpawnableBuildingData> m_SpawnableDatas;
		private ComponentLookup<PollutionData> m_PollutionDatas;
		private ComponentLookup<PollutionModifierData> m_PollutionModifierDatas;
		private ComponentLookup<ZoneData> m_ZoneDatas;
		private BufferLookup<Employee> m_Employees;
		private BufferLookup<HouseholdCitizen> m_HouseholdCitizens;
		private ComponentLookup<Citizen> m_Citizens;
		private ComponentLookup<PollutionEmitModifier> m_PollutionEmitModifiers;

		private ValueBinding<int> m_GroundPreLevelBinding;
		private ValueBinding<int> m_AirPreLevelBinding;
		private ValueBinding<int> m_ActiveBinding;

		private int m_LastGroundPreLevel = -1;
		private int m_LastAirPreLevel = -1;
		private int m_LastActive = -1;
		private Entity m_LastLoggedSelected = Entity.Null;
		private int m_LastLoggedGround = -1;
		private int m_LastLoggedAir = -1;
		private bool m_ErrorLogged;

		protected override void OnCreate()
		{
			base.OnCreate();

			m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			m_UpgradeSystem = World.GetOrCreateSystemManaged<AdvancedDioxinUpgradeSystem>();
			m_SelectedInfo = World.GetOrCreateSystemManaged<SelectedInfoUISystem>();

			m_UIConfigQuery = GetEntityQuery(ComponentType.ReadOnly<UIPollutionConfigurationData>());

			var builder = new EntityQueryBuilder(Allocator.Temp)
				.WithAll<PollutionParameterData>()
				.WithOptions(EntityQueryOptions.IncludeSystems);
			m_PollutionParameterQuery = builder.Build(ref CheckedStateRef);
			builder.Reset();

			builder = builder
				.WithAllRW<CityModifier>()
				.WithOptions(EntityQueryOptions.IncludeSystems);
			m_CityModifierQuery = builder.Build(ref CheckedStateRef);
			builder.Dispose();

			m_PrefabRefs = GetComponentLookup<PrefabRef>(true);
			m_BuildingDatas = GetComponentLookup<BuildingData>(true);
			m_SpawnableDatas = GetComponentLookup<SpawnableBuildingData>(true);
			m_PollutionDatas = GetComponentLookup<PollutionData>(true);
			m_PollutionModifierDatas = GetComponentLookup<PollutionModifierData>(true);
			m_ZoneDatas = GetComponentLookup<ZoneData>(true);
			m_Employees = GetBufferLookup<Employee>(true);
			m_HouseholdCitizens = GetBufferLookup<HouseholdCitizen>(true);
			m_Citizens = GetComponentLookup<Citizen>(true);
			m_PollutionEmitModifiers = GetComponentLookup<PollutionEmitModifier>(true);

			AddBinding(m_GroundPreLevelBinding = new ValueBinding<int>(kBindingGroup, kGroundPreLevelBinding, 0));
			AddBinding(m_AirPreLevelBinding = new ValueBinding<int>(kBindingGroup, kAirPreLevelBinding, 0));
			AddBinding(m_ActiveBinding = new ValueBinding<int>(kBindingGroup, kActiveBinding, 0));
		}

		protected override void OnUpdate()
		{
			int groundPreLevel = 0;
			int airPreLevel = 0;
			int active = 0;

			try
			{
				CalculatePreLevels(ref groundPreLevel, ref airPreLevel, ref active);
			}
			catch (System.Exception e)
			{
				if (!m_ErrorLogged)
				{
					m_ErrorLogged = true;
					Mod.log.Error(e, "Failed to calculate pollution reduction levels");
				}
			}

			if (groundPreLevel != m_LastGroundPreLevel)
			{
				m_LastGroundPreLevel = groundPreLevel;
				m_GroundPreLevelBinding.Update(groundPreLevel);
			}

			if (airPreLevel != m_LastAirPreLevel)
			{
				m_LastAirPreLevel = airPreLevel;
				m_AirPreLevelBinding.Update(airPreLevel);
			}

			if (active != m_LastActive)
			{
				m_LastActive = active;
				m_ActiveBinding.Update(active);
			}
		}

		private void CalculatePreLevels(ref int groundPreLevel, ref int airPreLevel, ref int active)
		{
			Entity upgradePrefab = m_UpgradeSystem.UpgradePrefabEntity;
			Entity selected = m_SelectedInfo.selectedEntity;

			if (upgradePrefab == Entity.Null || selected == Entity.Null)
				return;

			if (!EntityManager.HasComponent<Game.Buildings.Building>(selected))
				return;

			if (!EntityManager.TryGetComponent<PrefabRef>(selected, out var prefabRef))
				return;

			EntityManager.TryGetBuffer(selected, true, out DynamicBuffer<InstalledUpgrade> installedUpgrades);

			if (!HasOurUpgrade(installedUpgrades, upgradePrefab))
				return;

			active = 1;

			bool destroyed = EntityManager.HasComponent<Destroyed>(selected);
			bool abandoned = EntityManager.HasComponent<Abandoned>(selected);
			bool isPark = EntityManager.HasComponent<Game.Buildings.Park>(selected);

			float efficiency = 1f;
			if (EntityManager.TryGetBuffer(selected, true, out DynamicBuffer<Efficiency> efficiencyBuffer))
				efficiency = BuildingUtils.GetEfficiency(efficiencyBuffer);

			EntityManager.TryGetBuffer(selected, true, out DynamicBuffer<Renter> renters);

			var pollutionParameters = m_PollutionParameterQuery.GetSingleton<PollutionParameterData>();
			var cityModifiers = m_CityModifierQuery.GetSingletonBuffer<CityModifier>(true);

			var actual = BuildingPollutionAddSystem.GetBuildingPollution(
				selected,
				prefabRef.m_Prefab,
				destroyed,
				abandoned,
				isPark,
				efficiency,
				renters,
				installedUpgrades,
				pollutionParameters,
				cityModifiers,
				ref m_PrefabRefs,
				ref m_BuildingDatas,
				ref m_SpawnableDatas,
				ref m_PollutionDatas,
				ref m_PollutionModifierDatas,
				ref m_ZoneDatas,
				ref m_Employees,
				ref m_HouseholdCitizens,
				ref m_Citizens,
				ref m_PollutionEmitModifiers,
				OverlayDistrictContext.CreateOnMainThread(this));

			float otherGroundMultiplier = 0f;
			float otherAirMultiplier = 0f;
			for (int i = 0; i < installedUpgrades.Length; i++)
			{
				var installedUpgrade = installedUpgrades[i];
				if (BuildingUtils.CheckOption(installedUpgrade, BuildingOption.Inactive))
					continue;

				if (!m_PrefabRefs.TryGetComponent(installedUpgrade.m_Upgrade, out var upgradeRef))
					continue;

				if (upgradeRef.m_Prefab == upgradePrefab)
					continue;

				if (m_PollutionModifierDatas.TryGetComponent(upgradeRef.m_Prefab, out var modifier))
				{
					otherGroundMultiplier += modifier.m_GroundPollutionMultiplier;
					otherAirMultiplier += modifier.m_AirPollutionMultiplier;
				}
			}

			float afterGround = math.max(0f, 1f + otherGroundMultiplier + AdvancedDioxinUpgradeSystem.PollutionMultiplier);
			float beforeGround = math.max(0f, 1f + otherGroundMultiplier);
			float afterAir = math.max(0f, 1f + otherAirMultiplier + AdvancedDioxinUpgradeSystem.PollutionMultiplier);
			float beforeAir = math.max(0f, 1f + otherAirMultiplier);

			float preGround = afterGround > 0.0001f ? actual.m_GroundPollution / afterGround * beforeGround : actual.m_GroundPollution;
			float preAir = afterAir > 0.0001f ? actual.m_AirPollution / afterAir * beforeAir : actual.m_AirPollution;

			if (!m_PrefabSystem.TryGetSingletonPrefab<UIPollutionConfigurationPrefab>(m_UIConfigQuery, out var config))
				return;

			groundPreLevel = (int)PollutionUIUtils.GetPollutionKey(config.m_GroundPollution, preGround);
			airPreLevel = (int)PollutionUIUtils.GetPollutionKey(config.m_AirPollution, preAir);

			if (selected != m_LastLoggedSelected || groundPreLevel != m_LastLoggedGround || airPreLevel != m_LastLoggedAir)
			{
				m_LastLoggedSelected = selected;
				m_LastLoggedGround = groundPreLevel;
				m_LastLoggedAir = airPreLevel;

				int groundLevel = (int)PollutionUIUtils.GetPollutionKey(config.m_GroundPollution, actual.m_GroundPollution);
				int airLevel = (int)PollutionUIUtils.GetPollutionKey(config.m_AirPollution, actual.m_AirPollution);
				Mod.log.Info(
					$"Pollution pre-levels: ground actual={actual.m_GroundPollution:F1} level={groundLevel} pre={preGround:F1} preLevel={groundPreLevel}; " +
					$"air actual={actual.m_AirPollution:F1} level={airLevel} pre={preAir:F1} preLevel={airPreLevel}; " +
					$"thresholds ground=({config.m_GroundPollution.m_Low},{config.m_GroundPollution.m_Medium},{config.m_GroundPollution.m_High}) " +
					$"air=({config.m_AirPollution.m_Low},{config.m_AirPollution.m_Medium},{config.m_AirPollution.m_High})");
			}
		}

		private bool HasOurUpgrade(DynamicBuffer<InstalledUpgrade> installedUpgrades, Entity upgradePrefab)
		{
			if (!installedUpgrades.IsCreated)
				return false;

			for (int i = 0; i < installedUpgrades.Length; i++)
			{
				if (m_PrefabRefs.TryGetComponent(installedUpgrades[i].m_Upgrade, out var upgradeRef) && upgradeRef.m_Prefab == upgradePrefab)
					return true;
			}

			return false;
		}
	}
}
