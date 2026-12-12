using System;
using System.Collections.Generic;
using Game;
using Game.Prefabs;
using Game.SceneFlow;
using Unity.Collections;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Creates state-owned variants of the specialised-industry areas (Agriculture, Forestry,
	/// Oil and Ore). Each variant is a normal <see cref="AreaPrefab"/> with a build cost and the
	/// <see cref="StateOwnedArea"/> marker. Its sub-object placeholders and the extractor
	/// buildings that spawn through them are replaced with state-owned clones, so the area spawns
	/// only state-owned buildings while the original area keeps spawning the original ones.
	/// </summary>
	public partial class StateOwnedAreaSystem : GameSystemBase
	{
		public const string PrefabSuffix = " StateOwned";

		/// <summary>Price of the state-owned variant of <paramref name="prefab"/>.</summary>
		private StateOwnedPricing.Quote QuoteFor(PrefabBase prefab)
		{
			var prefabEntity = m_PrefabSystem.TryGetEntity(prefab, out var entity) ? entity : Entity.Null;
			return StateOwnedPricing.ForPrefab(EntityManager, m_PrefabSystem, prefabEntity);
		}

		private PrefabSystem m_PrefabSystem;
		private EntityQuery m_PrefabQuery;
		private int m_FrameCounter;
		private bool m_Done;
		private bool m_MissingLogged;

		private static readonly Dictionary<string, string> s_ClonedNames = new();

		/// <summary>Clone prefab name -> original prefab name, read by the localization source.</summary>
		public static IReadOnlyDictionary<string, string> ClonedNames => s_ClonedNames;

		protected override void OnCreate()
		{
			base.OnCreate();
			m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			m_PrefabQuery = GetEntityQuery(ComponentType.ReadOnly<PrefabData>());
		}

		protected override void OnUpdate()
		{
			if (m_Done)
				return;

			// Base-game prefabs are loaded after mods; retry until they exist.
			m_FrameCounter++;
			if (m_FrameCounter % 30 != 0)
				return;

			try
			{
				m_Done = TryCreateVariants();
			}
			catch (Exception exception)
			{
				Mod.log.Error(exception, "Failed to create state-owned area variants");
				m_Done = true;
			}

			if (!m_Done && !m_MissingLogged && m_FrameCounter > 900)
			{
				Mod.log.Error("Specialised-industry area prefabs were not found in time");
				m_MissingLogged = true;
			}
		}

		private bool TryCreateVariants()
		{
			var entities = m_PrefabQuery.ToEntityArray(Allocator.Temp);
			try
			{
				var prefabs = new List<PrefabBase>();
				var byName = new Dictionary<string, PrefabBase>();
				for (var i = 0; i < entities.Length; i++)
				{
					if (!m_PrefabSystem.TryGetPrefab<PrefabBase>(entities[i], out var prefab))
						continue;
					prefabs.Add(prefab);
					byName[prefab.name] = prefab;
				}

				var areas = new List<AreaPrefab>();
				var buildings = new List<BuildingPrefab>();
				var menuEntries = new List<BuildingPrefab>();
				for (var i = 0; i < prefabs.Count; i++)
				{
					var prefab = prefabs[i];
					if (prefab is AreaPrefab area)
					{
						if (!area.name.EndsWith(PrefabSuffix, StringComparison.Ordinal) &&
							area.TryGet<ExtractorArea>(out _))
							areas.Add(area);
						continue;
					}

					if (!(prefab is BuildingPrefab building) ||
						building.name.EndsWith(PrefabSuffix, StringComparison.Ordinal))
						continue;

					var isMenuEntry = building.TryGet<UIObject>(out var uiObject) &&
						uiObject.m_Group != null &&
						uiObject.m_Group.name == "ZonesExtractors";
					if (isMenuEntry)
						menuEntries.Add(building);

					if (building.TryGet<SpawnableObject>(out var spawnable) &&
						spawnable.m_Placeholders != null &&
						spawnable.m_Placeholders.Length > 0)
					{
						// Any building that can spawn through an area placeholder, not only the
						// extractor facilities: the clone must keep every sub-object of the chain.
						buildings.Add(building);
					}
				}

				if (areas.Count == 0)
					return false;

				// Clone the zone types behind the extractor menu entries first. The menu
				// placeholders and the farm buildings are both re-pointed at these clones, so a
				// placed state-owned entry can only attach state-owned buildings.
				var zoneClones = new Dictionary<PrefabBase, PrefabBase>();
				var createdZones = 0;
				for (var i = 0; i < menuEntries.Count; i++)
				{
					var entry = menuEntries[i];
					if (!entry.TryGet<PlaceholderBuilding>(out var placeholder) ||
						placeholder.m_ZoneType == null)
						continue;

					var sourceZone = placeholder.m_ZoneType;
					if (zoneClones.ContainsKey(sourceZone))
						continue;

					var zoneCloneName = sourceZone.name + PrefabSuffix;
					if (s_ClonedNames.ContainsKey(zoneCloneName))
						continue;
					if (byName.TryGetValue(zoneCloneName, out var existingZone))
					{
						zoneClones[sourceZone] = existingZone;
						continue;
					}

					var zoneClone = sourceZone.Clone(zoneCloneName);
					if (zoneClone == null)
						continue;

					zoneClone.asset = null;
					zoneClone.Remove<ObsoleteIdentifiers>();
					// The zone itself stays out of the toolbar; only the menu placeholder is shown.
					zoneClone.Remove<UIObject>();

					if (!m_PrefabSystem.AddPrefab(zoneClone))
						continue;

					s_ClonedNames[zoneCloneName] = sourceZone.name;
					zoneClones[sourceZone] = zoneClone;
					createdZones++;
				}

				Mod.LogSummary(
					$"State-owned zones: menuEntries={menuEntries.Count}, zoneCreated={createdZones}");

				var areaClones = new Dictionary<PrefabBase, PrefabBase>();
				var subObjectClones = new Dictionary<PrefabBase, PrefabBase>();
				var createdAreas = 0;
				var createdSubObjects = 0;
				var createdBuildings = 0;
				var subObjectTotal = 0;

				// First pass: clone each extractor area and its area sub-objects (the placeholders
				// through which the extractor buildings are spawned).
				for (var i = 0; i < areas.Count; i++)
				{
					var area = areas[i];
					if (!area.TryGet<AreaSubObjects>(out var areaSubObjects) ||
						areaSubObjects.m_SubObjects == null ||
						areaSubObjects.m_SubObjects.Length == 0)
					{
						Mod.LogSummary($"State-owned area: '{area.name}' has no sub-objects, skipped");
						continue;
					}

					var cloneName = area.name + PrefabSuffix;
					if (s_ClonedNames.ContainsKey(cloneName))
						continue;
					if (byName.TryGetValue(cloneName, out var existingArea))
					{
						areaClones[area] = existingArea;
						continue;
					}

					var areaClone = area.Clone(cloneName);
					if (areaClone == null)
					{
						Mod.log.Error($"Could not clone area '{area.name}'");
						continue;
					}

					areaClone.asset = null;
					areaClone.Remove<ObsoleteIdentifiers>();
					areaClone.AddOrGetComponent<StateOwnedArea>();
					var areaQuote = QuoteFor(area);
					areaClone.AddOrGetComponent<PlaceableObject>().m_ConstructionCost = (uint)areaQuote.Cost;
					Mod.LogSummary(
						$"Pricing area '{area.name}' -> {areaQuote.Cost:N0} [{areaQuote.Breakdown}]");
					FixIcon(area, areaClone);

					if (!m_PrefabSystem.AddPrefab(areaClone))
					{
						Mod.log.Error($"Failed to register state-owned area '{cloneName}'");
						continue;
					}

					s_ClonedNames[cloneName] = area.name;
					areaClones[area] = areaClone;
					createdAreas++;

					// Re-point the area clone at cloned sub-objects.
					var newSubObjects = new List<AreaSubObjectInfo>();
					for (var j = 0; j < areaSubObjects.m_SubObjects.Length; j++)
					{
						var info = areaSubObjects.m_SubObjects[j];
						subObjectTotal++;
						if (info == null || info.m_Object == null)
						{
							newSubObjects.Add(info);
							continue;
						}

						var originalSubObject = info.m_Object;
						if (originalSubObject.name.EndsWith(PrefabSuffix, StringComparison.Ordinal))
						{
							newSubObjects.Add(info);
							continue;
						}
						if (subObjectClones.TryGetValue(originalSubObject, out var existingSubObject))
						{
							newSubObjects.Add(new AreaSubObjectInfo
							{
								m_Object = (ObjectPrefab)existingSubObject,
								m_BorderPlacement = info.m_BorderPlacement,
							});
							continue;
						}

						var subObjectName = originalSubObject.name + PrefabSuffix;
						if (byName.TryGetValue(subObjectName, out var registeredSubObject))
						{
							subObjectClones[originalSubObject] = registeredSubObject;
							newSubObjects.Add(new AreaSubObjectInfo
							{
								m_Object = (ObjectPrefab)registeredSubObject,
								m_BorderPlacement = info.m_BorderPlacement,
							});
							continue;
						}

						var subObjectClone = originalSubObject.Clone(subObjectName);
						if (subObjectClone == null)
						{
							newSubObjects.Add(info);
							continue;
						}

						subObjectClone.asset = null;
						subObjectClone.Remove<ObsoleteIdentifiers>();
						if (subObjectClone is BuildingPrefab)
							subObjectClone.AddOrGetComponent<StateOwnedBuilding>();

						if (!m_PrefabSystem.AddPrefab(subObjectClone))
						{
							newSubObjects.Add(info);
							continue;
						}

						s_ClonedNames[subObjectName] = originalSubObject.name;
						subObjectClones[originalSubObject] = subObjectClone;
						createdSubObjects++;
						newSubObjects.Add(new AreaSubObjectInfo
						{
							m_Object = (ObjectPrefab)subObjectClone,
							m_BorderPlacement = info.m_BorderPlacement,
						});
					}

					areaClone.AddOrGetComponent<AreaSubObjects>().m_SubObjects = newSubObjects.ToArray();
				}

				// Second pass: clone the extractor buildings that spawn through the cloned
				// placeholders, and point their SpawnableObject placeholders at the clones.
				for (var i = 0; i < buildings.Count; i++)
				{
					var building = buildings[i];
					if (!building.TryGet<SpawnableObject>(out var spawnable) ||
						spawnable.m_Placeholders == null ||
						spawnable.m_Placeholders.Length == 0)
						continue;

					var mappedPlaceholders = new List<ObjectPrefab>(spawnable.m_Placeholders.Length);
					var rewired = false;
					for (var j = 0; j < spawnable.m_Placeholders.Length; j++)
					{
						var placeholder = spawnable.m_Placeholders[j];
						if (placeholder != null &&
							subObjectClones.TryGetValue(placeholder, out var placeholderClone))
						{
							mappedPlaceholders.Add((ObjectPrefab)placeholderClone);
							rewired = true;
						}
						else
						{
							mappedPlaceholders.Add(placeholder);
						}
					}

					if (!rewired)
						continue;

					var cloneName = building.name + PrefabSuffix;
					if (byName.TryGetValue(cloneName, out var existingBuilding))
					{
						// The building variant already exists (e.g. it is also a signature
						// building); only its spawning chain needs to be redirected.
						existingBuilding.AddOrGetComponent<StateOwnedBuilding>();
						if (existingBuilding.TryGet<SpawnableObject>(out var existingSpawnable))
							existingSpawnable.m_Placeholders = mappedPlaceholders.ToArray();
						continue;
					}
					if (s_ClonedNames.ContainsKey(cloneName))
						continue;

					var buildingClone = building.Clone(cloneName);
					if (buildingClone == null)
					{
						Mod.log.Error($"Could not clone extractor building '{building.name}'");
						continue;
					}

					buildingClone.asset = null;
					buildingClone.Remove<ObsoleteIdentifiers>();
					buildingClone.AddOrGetComponent<StateOwnedBuilding>();
					if (buildingClone.TryGet<SpawnableObject>(out var cloneSpawnable))
						cloneSpawnable.m_Placeholders = mappedPlaceholders.ToArray();

					if (!m_PrefabSystem.AddPrefab(buildingClone))
						continue;

					s_ClonedNames[cloneName] = building.name;
					createdBuildings++;
				}

				// Zoned farm buildings: re-point them at the cloned zone and mark them state-owned.
				var createdZonedBuildings = 0;
				for (var i = 0; i < prefabs.Count; i++)
				{
					if (!(prefabs[i] is BuildingPrefab zonedBuilding) ||
						zonedBuilding.name.EndsWith(PrefabSuffix, StringComparison.Ordinal))
						continue;
					if (!zonedBuilding.TryGet<SpawnableBuilding>(out var spawnableBuilding) ||
						spawnableBuilding.m_ZoneType == null ||
						!zoneClones.TryGetValue(spawnableBuilding.m_ZoneType, out var zoneClone))
						continue;

					var cloneName = zonedBuilding.name + PrefabSuffix;
					if (byName.TryGetValue(cloneName, out var existingZoned))
					{
						existingZoned.AddOrGetComponent<StateOwnedBuilding>();
						if (existingZoned.TryGet<SpawnableBuilding>(out var existingSpawnableBuilding))
							existingSpawnableBuilding.m_ZoneType = (ZonePrefab)zoneClone;
						continue;
					}
					if (s_ClonedNames.ContainsKey(cloneName))
						continue;

					var zonedClone = zonedBuilding.Clone(cloneName);
					if (zonedClone == null)
						continue;

					zonedClone.asset = null;
					zonedClone.Remove<ObsoleteIdentifiers>();
					zonedClone.AddOrGetComponent<StateOwnedBuilding>();
					if (zonedClone.TryGet<SpawnableBuilding>(out var cloneSpawnableBuilding))
						cloneSpawnableBuilding.m_ZoneType = (ZonePrefab)zoneClone;

					if (!m_PrefabSystem.AddPrefab(zonedClone))
						continue;

					s_ClonedNames[cloneName] = zonedBuilding.name;
					createdZonedBuildings++;
				}

				Mod.LogSummary($"State-owned zoned buildings created: {createdZonedBuildings}");

				// Third pass: clone the actual toolbar entries of the specialised-industry group.
				// These are placeable "Area Placeholder" buildings, not AreaPrefabs.
				var createdEntries = 0;
				for (var i = 0; i < menuEntries.Count; i++)
				{
					var prefab = menuEntries[i];
					var cloneName = prefab.name + PrefabSuffix;
					if (byName.TryGetValue(cloneName, out var existingEntry))
					{
						// The toolbar entry is a tool placeholder, not an income-producing
						// building; marking it would add a tenantless row to the management list.
						existingEntry.AddOrGetComponent<PlaceableObject>().m_ConstructionCost =
							(uint)QuoteFor(prefab).Cost;
						RewirePlaceholderZone(existingEntry, prefab, zoneClones);
						continue;
					}
					if (s_ClonedNames.ContainsKey(cloneName))
						continue;

					var entryClone = prefab.Clone(cloneName);
					if (entryClone == null)
					{
						Mod.log.Error($"Could not clone extractor menu entry '{prefab.name}'");
						continue;
					}

					entryClone.asset = null;
					entryClone.Remove<ObsoleteIdentifiers>();
					entryClone.AddOrGetComponent<PlaceableObject>().m_ConstructionCost =
						(uint)QuoteFor(prefab).Cost;
					RewirePlaceholderZone(entryClone, prefab, zoneClones);
					FixIcon(prefab, entryClone);

					if (!m_PrefabSystem.AddPrefab(entryClone))
						continue;

					s_ClonedNames[cloneName] = prefab.name;
					createdEntries++;
				}

				Mod.LogSummary(
					$"State-owned area scan: areas={areas.Count}, subObjects={subObjectTotal}, " +
					$"extractorBuildings={buildings.Count}, areaCreated={createdAreas}, " +
					$"subObjectCreated={createdSubObjects}, buildingCreated={createdBuildings}, " +
					$"zonedBuildingCreated={createdZonedBuildings}, zoneCreated={createdZones}, " +
					$"menuEntryCreated={createdEntries}");

				if (createdAreas + createdSubObjects + createdBuildings +
					createdZonedBuildings + createdZones + createdEntries > 0)
					GameManager.instance.localizationManager.ReloadActiveLocale();

				return true;
			}
			finally
			{
				entities.Dispose();
			}
		}

		private static void RewirePlaceholderZone(
			PrefabBase clone,
			PrefabBase source,
			Dictionary<PrefabBase, PrefabBase> zoneClones)
		{
			if (!clone.TryGet<PlaceholderBuilding>(out var clonePlaceholder) ||
				!source.TryGet<PlaceholderBuilding>(out var sourcePlaceholder) ||
				sourcePlaceholder.m_ZoneType == null ||
				!zoneClones.TryGetValue(sourcePlaceholder.m_ZoneType, out var zoneClone))
				return;

			clonePlaceholder.m_ZoneType = (ZonePrefab)zoneClone;
		}

		private static void FixIcon(PrefabBase source, PrefabBase clone)
		{
			if (!clone.TryGet<UIObject>(out var cloneUi) || !string.IsNullOrEmpty(cloneUi.m_Icon))
				return;

			cloneUi.m_Icon = source.thumbnailUrl + "?width=128&height=128";
		}
	}
}
