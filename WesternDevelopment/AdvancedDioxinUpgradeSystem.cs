using Colossal.Entities;
using Colossal.UI;
using Colossal.UI.Binding;
using Game;
using Game.Prefabs;
using Game.UI.InGame;
using Unity.Collections;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Creates the "Advanced Dioxin Treatment" service upgrade for the incineration plant.
	/// The upgrade is built by cloning an existing incineration plant upgrade (so it keeps a
	/// valid visual/placement setup), stripping the inherited gameplay effects and adding a
	/// <see cref="PollutionModifier"/> that lowers ground and air pollution by 50%.
	/// </summary>
	public partial class AdvancedDioxinUpgradeSystem : GameSystemBase
	{
		public const string BuildingPrefabName = "IncinerationPlant01";
		public const string SourceUpgradeName = "IncinerationPlant01 Extra Incinerator Furnace";
		public const string UpgradePrefabName = "IncinerationPlant01 Advanced Dioxin Treatment";
		public const float PollutionMultiplier = -0.5f;

		private PrefabSystem m_PrefabSystem;
		private EntityQuery m_PrefabQuery;
		private PrefabBase m_UpgradePrefab;
		private BuildingPrefab m_Building;
		private ServiceUpgrade m_ServiceUpgrade;
		private bool m_Done;
		private bool m_Verified;
		private bool m_MissingLogged;
		private int m_FrameCounter;
		private bool m_IconHostRegistered;

		/// <summary>Entity of the generated upgrade prefab, or <see cref="Entity.Null"/>.</summary>
		public Entity UpgradePrefabEntity { get; private set; } = Entity.Null;

		protected override void OnCreate()
		{
			base.OnCreate();
			m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			m_PrefabQuery = GetEntityQuery(ComponentType.ReadOnly<PrefabData>());
		}

		protected override void OnUpdate()
		{
			RegisterIconHost();

			if (m_UpgradePrefab != null && m_PrefabSystem.TryGetEntity(m_UpgradePrefab, out var entity))
			{
				UpgradePrefabEntity = entity;
				if (!m_Verified)
				{
					// LateInitialize has run once the prefab knows its parent buildings.
					if (EntityManager.TryGetBuffer<ServiceUpgradeBuilding>(entity, true, out var parents) && parents.Length > 0)
						VerifyAndFix(entity);
				}
				return;
			}

			if (m_Done)
				return;

			// Prefabs are loaded after mods; retry until they exist.
			m_FrameCounter++;
			if ((m_FrameCounter % 30) != 0)
				return;

			try
			{
				m_Done = TryCreateUpgrade();
			}
			catch (System.Exception e)
			{
				Mod.log.Error(e, "Failed to create advanced dioxin upgrade");
				m_Done = true;
			}

			if (!m_Done && !m_MissingLogged && m_FrameCounter > 900)
			{
				Mod.log.Error($"Could not find prefab '{SourceUpgradeName}' or '{BuildingPrefabName}'");
				m_MissingLogged = true;
			}
		}

		private void RegisterIconHost()
		{
			if (m_IconHostRegistered || UIManager.instance == null)
				return;

			var uiSystem = UIManager.defaultUISystem;
			if (uiSystem == null)
				return;

			string modDirectory = Mod.ModDirectory;
			if (string.IsNullOrEmpty(modDirectory))
				return;

			uiSystem.AddHostLocation("western-dev", modDirectory);
			m_IconHostRegistered = true;
			Mod.log.Info($"Registered icon host 'western-dev' at '{modDirectory}'");
		}

		private bool TryCreateUpgrade()
		{
			if (!TryFindBuildingPrefab(out var building))
				return false;

			if (!TryFindPrefab(SourceUpgradeName, out var source))
				return false;

			var upgrade = source.Clone(UpgradePrefabName);
			if (upgrade == null)
			{
				Mod.log.Error($"Could not clone prefab '{SourceUpgradeName}'");
				return false;
			}

			Mod.log.Info(
				$"Cloned from '{SourceUpgradeName}' ({source.GetType().Name}): " +
				$"BuildingPrefab={upgrade.TryGet<BuildingPrefab>(out _)}, " +
				$"BuildingExtensionPrefab={upgrade.TryGet<BuildingExtensionPrefab>(out _)}, " +
				$"UIObject={upgrade.TryGet<UIObject>(out _)}, " +
				$"ServiceUpgrade={upgrade.TryGet<ServiceUpgrade>(out _)}");

			// The clone is only used as a carrier for the visual/placement setup.
			// Remove every effect of the original upgrade so only our modifier applies.
			upgrade.Remove<GarbageFacility>();
			upgrade.Remove<GarbagePowered>();
			upgrade.Remove<PowerPlant>();
			upgrade.Remove<Pollution>();
			upgrade.Remove<PollutionModifier>();
			upgrade.Remove<StorageLimit>();
			upgrade.Remove<ResourceProducer>();
			upgrade.Remove<ResourceConsumer>();
			upgrade.Remove<ResourceConsumption>();
			upgrade.Remove<BuildingProperties>();
			upgrade.Remove<BuildingModifiers>();
			upgrade.Remove<CityModifiers>();
			upgrade.Remove<DistrictModifiers>();
			upgrade.Remove<UpkeepModifier>();
			upgrade.Remove<Workplace>();
			upgrade.Remove<ServiceConsumption>();
			upgrade.Remove<Unlockable>();
			upgrade.Remove<ManualUnlockable>();
			upgrade.Remove<ObsoleteIdentifiers>();

			// Strip the inherited VISUAL components so this upgrade adds no geometry,
			// particles or terrain change. The source ("Extra Incinerator Furnace") would
			// otherwise graft an extra chimney + smoke onto the plant. Position/lot
			// placement is kept via BuildingExtensionData, which is independent of these.
			upgrade.Remove<ObjectSubObjects>();            // sub-meshes (chimney geometry)
			upgrade.Remove<EffectSource>();                // particle effects (smoke)
			upgrade.Remove<BuildingTerraformOverride>();   // terrain deformation (furnace pad)

			// The actual visible mesh is NOT a ComponentBase in the components list — it
			// lives on the base-class field ObjectGeometryPrefab.m_Meshes, which Remove<>
			// cannot touch (that is why the chimney survived the previous strip). Null it
			// out so the extension renders no geometry. Placement still works via
			// BuildingExtensionData (position/lot), which is independent of m_Meshes.
			var geometry = upgrade as ObjectGeometryPrefab;
			int inheritedMeshCount = geometry?.m_Meshes?.Length ?? 0;
			if (geometry != null)
			{
				geometry.m_Meshes = null;
			}
			Mod.log.Info($"Cleared inherited ObjectGeometryPrefab.m_Meshes ({inheritedMeshCount} entries)");

			upgrade.asset = null;

			// Replace the inherited (source prefab) icon with the custom dioxin icon shipped
			// with the mod. The SVG is deployed next to the assembly into an "images" folder
			// (see CopyModAssets in the csproj). RegisterIconHost exposes that directory through
			// a dedicated cohtml host; ResolveUri passes this non-assetdb URI to <img src> verbatim.
			var uiObject = upgrade.GetComponent<UIObject>();
			if (uiObject != null)
			{
				const string iconUri = "coui://western-dev/images/dioxin.svg";
				uiObject.m_Icon = iconUri;
				Mod.log.Info($"Set upgrade icon m_Icon='{iconUri}' (ResolveUri='{Colossal.UI.UIExtensions.ResolveUri(iconUri)}')");
			}
			else
			{
				Mod.log.Warn("Upgrade clone has no UIObject component; cannot set custom icon");
			}

			var serviceUpgrade = upgrade.GetComponent<ServiceUpgrade>();
			if (serviceUpgrade == null)
				serviceUpgrade = upgrade.AddComponent<ServiceUpgrade>();

			serviceUpgrade.m_Buildings = new[] { building };
			serviceUpgrade.m_UpgradeCost = 50000u;
			serviceUpgrade.m_XPReward = 10;
			serviceUpgrade.m_ForbidMultiple = true;

			var modifier = upgrade.AddOrGetComponent<PollutionModifier>();
			modifier.m_GroundPollutionMultiplier = 0f;   // only air pollution is reduced
			modifier.m_AirPollutionMultiplier = PollutionMultiplier;
			modifier.m_NoisePollutionMultiplier = 0f;

			// Upkeep cost shown on the upgrade detail panel (维护成本). Only the monetary upkeep
			// is set; all resource consumptions stay 0 so the upgrade adds no electricity/water/
			// garbage load. ServiceConsumption.m_Upkeep > 0 is what makes ServiceUpgrade emit
			// ServiceUpkeepData (see ServiceUpgrade.GetPrefabComponents).
			var consumption = upgrade.AddOrGetComponent<ServiceConsumption>();
			// The detail panel shows m_Upkeep / 2 per month, so 50000 displays as 25,000/月.
			consumption.m_Upkeep = 50000;
			consumption.m_ElectricityConsumption = 0;
			consumption.m_WaterConsumption = 0;
			consumption.m_GarbageAccumulation = 0;
			consumption.m_TelecomNeed = 0f;

			if (!m_PrefabSystem.AddPrefab(upgrade))
			{
				Mod.log.Error($"Failed to register prefab '{UpgradePrefabName}'");
				return false;
			}

			m_UpgradePrefab = upgrade;
			m_Building = building;
			m_ServiceUpgrade = serviceUpgrade;
			Mod.log.Info($"Registered upgrade prefab '{UpgradePrefabName}'");
			return true;
		}

		/// <summary>
		/// Runs once the game initialized the prefab. Verifies that the upgrade is visible in the
		/// building's upgrade list and repairs the relationship if a step of the prefab pipeline
		/// did not run for this runtime-created prefab.
		/// </summary>
		private void VerifyAndFix(Entity upgradeEntity)
		{
			m_Verified = true;

			bool hasUIObjectData = EntityManager.HasComponent<UIObjectData>(upgradeEntity);
			bool cloneHasUIObject = m_UpgradePrefab != null && m_UpgradePrefab.TryGet<UIObject>(out _);

			Entity parentEntity = m_PrefabSystem.GetEntity(m_Building);
			bool parentHasBuffer = EntityManager.HasBuffer<BuildingUpgradeElement>(parentEntity);
			bool linked = false;
			int parentUpgradeCount = 0;

			if (parentHasBuffer)
			{
				var existing = EntityManager.GetBuffer<BuildingUpgradeElement>(parentEntity);
				parentUpgradeCount = existing.Length;
				for (int i = 0; i < existing.Length; i++)
				{
					if (existing[i].m_Upgrade == upgradeEntity)
					{
						linked = true;
						break;
					}
				}
			}

			Mod.log.Info(
				$"Upgrade diagnostics: UIObjectData={hasUIObjectData}, cloneHasUIObject={cloneHasUIObject}, " +
				$"parentHasUpgradeBuffer={parentHasBuffer}, parentUpgradeCount={parentUpgradeCount}, linked={linked}");

			if (!hasUIObjectData)
			{
				EntityManager.AddComponentData(upgradeEntity, new UIObjectData
				{
					m_Group = Entity.Null,
					m_Priority = 0,
				});
				Mod.log.Warn("Upgrade prefab had no UIObjectData; added it manually");
			}

			if (!EntityManager.HasBuffer<BuildingUpgradeElement>(parentEntity) && m_ServiceUpgrade != null)
				m_Building.AddUpgrade(EntityManager, m_ServiceUpgrade);

			if (!linked)
			{
				var buffer = EntityManager.GetBuffer<BuildingUpgradeElement>(parentEntity);
				buffer.Add(new BuildingUpgradeElement(upgradeEntity));
				Mod.log.Warn("Upgrade was not linked to the building prefab; linked it manually");
			}
		}

		private bool TryFindBuildingPrefab(out BuildingPrefab building)
		{
			var entities = m_PrefabQuery.ToEntityArray(Allocator.Temp);
			try
			{
				for (int i = 0; i < entities.Length; i++)
				{
					if (!m_PrefabSystem.TryGetPrefab<PrefabBase>(entities[i], out var candidate) || candidate.name != BuildingPrefabName)
						continue;

					Mod.log.Info($"Found prefab '{candidate.name}' of type {candidate.GetType().Name}");
					if (candidate is BuildingPrefab buildingPrefab)
					{
						building = buildingPrefab;
						return true;
					}
				}
			}
			finally
			{
				entities.Dispose();
			}

			building = null;
			return false;
		}

		private bool TryFindPrefab(string name, out PrefabBase prefab)
		{
			var entities = m_PrefabQuery.ToEntityArray(Allocator.Temp);
			try
			{
				for (int i = 0; i < entities.Length; i++)
				{
					if (m_PrefabSystem.TryGetPrefab<PrefabBase>(entities[i], out var candidate) && candidate.name == name)
					{
						Mod.log.Info($"Found prefab '{candidate.name}' of type {candidate.GetType().Name}");
						prefab = candidate;
						return true;
					}
				}
			}
			finally
			{
				entities.Dispose();
			}

			prefab = null;
			return false;
		}
	}
}
