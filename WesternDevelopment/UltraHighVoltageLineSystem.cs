using Colossal.Entities;
using Game;
using Game.Common;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Adds an 8000 MW ultra-high-voltage power line and its native electricity dev-tree node.
	/// Purchasing the node costs 2 development points and unlocks the line through the
	/// game's normal Unlockable/UnlockSystem pipeline.
	/// </summary>
	public partial class UltraHighVoltageLineSystem : GameSystemBase
	{
		public const string SourceLineName = "High-voltage Line";
		public const string LinePrefabName = "Ultra High Voltage Line";
		public const string NodePrefabName = "UltraHighVoltageLineNode";
		public const string EmergencyNodeName = "EmergencyBatteryStationNode";
		public const string HydroNodeName = "HydroelectricPowerPlantNode";

		// The UI formats 10,000 internal power units as 1 MW.
		public const int LineCapacity = 8000 * 10000;
		public const int NodeCost = 2;

		// Net construction and upkeep are charged per 8 m; the UI multiplies them by 125 for 1 km.
		public const int CostUnitsPerKilometer = 125;
		public const int ConstructionCostPerKilometer = 3000;
		public const int UpkeepCostPerKilometerPerMonth = 500;
		public const int ConstructionCostPerSegment = ConstructionCostPerKilometer / CostUnitsPerKilometer;
		public const float UpkeepCostPerSegment = UpkeepCostPerKilometerPerMonth / (float)CostUnitsPerKilometer;

		/// <summary>Entity of the generated line prefab, or <see cref="Entity.Null"/>.</summary>
		public Entity LinePrefabEntity { get; private set; } = Entity.Null;

		private PrefabSystem m_PrefabSystem;
		private EntityQuery m_PrefabQuery;
		private PrefabBase m_LinePrefab;
		private DevTreeNodePrefab m_NodePrefab;
		private int m_FrameCounter;
		private bool m_Done;
		private bool m_Verified;
		private bool m_MissingLogged;

		protected override void OnCreate()
		{
			base.OnCreate();
			m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			m_PrefabQuery = GetEntityQuery(ComponentType.ReadOnly<PrefabData>());
		}

		protected override void OnUpdate()
		{
			if (m_LinePrefab != null && m_NodePrefab != null &&
				m_PrefabSystem.TryGetEntity(m_LinePrefab, out var lineEntity) &&
				m_PrefabSystem.TryGetEntity(m_NodePrefab, out var nodeEntity))
			{
				if (!m_Verified)
					VerifyInitialized(lineEntity, nodeEntity);
				return;
			}

			if (m_Done)
				return;

			// Base-game prefabs are loaded after mods; retry until the source assets exist.
			m_FrameCounter++;
			if (m_FrameCounter % 30 != 0)
				return;

			try
			{
				m_Done = TryCreateLineAndNode();
			}
			catch (System.Exception exception)
			{
				Mod.log.Error(exception, "Failed to create the ultra-high-voltage line");
				m_Done = true;
			}

			if (!m_Done && !m_MissingLogged && m_FrameCounter > 900)
			{
				Mod.log.Error($"Could not find prefabs '{SourceLineName}', '{EmergencyNodeName}' or '{HydroNodeName}'");
				m_MissingLogged = true;
			}
		}

		private bool TryCreateLineAndNode()
		{
			if (!TryFindPrefab(SourceLineName, out var sourceLine))
				return false;

			var emergencyNode = FindDevTreeNode("EmergencyBatteryStation01", EmergencyNodeName);
			var hydroNode = FindDevTreeNode("HydroelectricPowerPlant01", HydroNodeName);
			if (emergencyNode == null || hydroNode == null)
				return false;

			var line = sourceLine.Clone(LinePrefabName);
			var node = hydroNode.Clone(NodePrefabName) as DevTreeNodePrefab;
			if (line == null || node == null)
			{
				Mod.log.Error("Could not clone the source power line or hydroelectric dev-tree node");
				return true;
			}

			line.asset = null;
			node.asset = null;

			var connection = line.GetComponent<ElectricityConnection>();
			if (connection == null)
			{
				Mod.log.Error($"'{SourceLineName}' has no ElectricityConnection component");
				return true;
			}
			connection.m_Voltage = ElectricityConnection.Voltage.High;
			connection.m_Capacity = LineCapacity;

			var uiObject = line.GetComponent<UIObject>();
			if (uiObject == null)
			{
				Mod.log.Error($"'{SourceLineName}' has no UIObject; the cloned line would not appear in the toolbar");
				return true;
			}
			uiObject.m_Priority++;

			// Cloning the hydro node preserves ManualUnlockable and the electricity service.
			// Only the emergency-battery node is a prerequisite; being drawn below hydro does
			// not require purchasing hydro.
			node.m_Requirements = new[] { emergencyNode };
			node.m_Cost = NodeCost;
			node.m_HorizontalPosition = hydroNode.m_HorizontalPosition;
			node.m_VerticalPosition = hydroNode.m_VerticalPosition + 1f;
			node.m_IconPath = null;
			node.m_IconPrefab = line;
			node.Remove<DevTreePointsBonus>();
			node.Remove<ObsoleteIdentifiers>();

			// Once the node is purchased, UnlockSystem sees this requirement as fulfilled and
			// unlocks the line automatically. No custom production-threshold system is needed.
			var unlockable = line.AddOrGetComponent<Unlockable>();
			unlockable.m_RequireAll = new PrefabBase[] { node };
			unlockable.m_RequireAny = null;
			unlockable.m_IgnoreDependencies = false;
			line.Remove<ManualUnlockable>();
			line.Remove<ObsoleteIdentifiers>();

			if (!m_PrefabSystem.AddPrefab(node))
			{
				Mod.log.Error($"Failed to register dev-tree node '{NodePrefabName}'");
				return true;
			}
			if (!m_PrefabSystem.AddPrefab(line))
			{
				Mod.log.Error($"Failed to register power-line prefab '{LinePrefabName}'");
				return true;
			}

			m_NodePrefab = node;
			m_LinePrefab = line;
			if (m_PrefabSystem.TryGetEntity(line, out var registeredLineEntity))
				LinePrefabEntity = registeredLineEntity;
			Mod.LogSummary(
				$"Registered '{LinePrefabName}' ({LineCapacity / 10000} MW) and '{NodePrefabName}' " +
				$"(cost {NodeCost}, position {node.m_HorizontalPosition}/{node.m_VerticalPosition})");
			return true;
		}

		private void VerifyInitialized(Entity lineEntity, Entity nodeEntity)
		{
			if (!EntityManager.TryGetComponent<DevTreeNodeData>(nodeEntity, out var nodeData) ||
				nodeData.m_Service == Entity.Null || nodeData.m_Cost != NodeCost ||
				!EntityManager.TryGetComponent<UIObjectData>(lineEntity, out var uiData) ||
				uiData.m_Group == Entity.Null)
				return;

			m_Verified = true;
			bool hasRequirement = false;
			if (EntityManager.TryGetBuffer<UnlockRequirement>(lineEntity, true, out var requirements))
			{
				for (int i = 0; i < requirements.Length; i++)
				{
					if (requirements[i].m_Prefab == nodeEntity)
					{
						hasRequirement = true;
						break;
					}
				}
			}

			bool inToolbarGroup = false;
			if (EntityManager.TryGetBuffer<UIGroupElement>(uiData.m_Group, true, out var elements))
			{
				for (int i = 0; i < elements.Length; i++)
				{
					if (elements[i].m_Prefab == lineEntity)
					{
						inToolbarGroup = true;
						break;
					}
				}
			}

			int capacity = EntityManager.TryGetComponent<ElectricityConnectionData>(lineEntity, out var connection)
				? connection.m_Capacity
				: 0;
			Mod.LogSummary(
				$"Ultra-high-voltage line initialized: capacity={capacity}, nodeCost={nodeData.m_Cost}, " +
				$"nodeRequirement={hasRequirement}, inToolbarGroup={inToolbarGroup}, " +
				$"lineLocked={EntityManager.HasEnabledComponent<Locked>(lineEntity)}, " +
				$"nodeLocked={EntityManager.HasEnabledComponent<Locked>(nodeEntity)}");

			if (capacity != LineCapacity || !hasRequirement || !inToolbarGroup)
				Mod.log.Error("Ultra-high-voltage line initialization is incomplete; see the diagnostic line above");
		}

		private DevTreeNodePrefab FindDevTreeNode(string iconBuildingName, string fallbackNodeName)
		{
			var entities = m_PrefabQuery.ToEntityArray(Allocator.Temp);
			try
			{
				for (int i = 0; i < entities.Length; i++)
				{
					if (!m_PrefabSystem.TryGetPrefab<PrefabBase>(entities[i], out var candidate) ||
						candidate is not DevTreeNodePrefab node)
						continue;

					if ((node.m_IconPrefab != null && node.m_IconPrefab.name == iconBuildingName) ||
						node.name == fallbackNodeName)
					{
						Mod.LogSummary($"Found dev-tree node '{node.name}' at {node.m_HorizontalPosition}/{node.m_VerticalPosition}");
						return node;
					}
				}
			}
			finally
			{
				entities.Dispose();
			}
			return null;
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
						Mod.LogSummary($"Found prefab '{candidate.name}' of type {candidate.GetType().Name}");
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

	/// <summary>
	/// Applies the line's per-kilometre cost after native composition initialization and before
	/// CostSystem reads it. Attached objects (pylons) are charged separately by the game, so their
	/// estimated cost per 8 m is deducted from the net cost to keep the total at 3000/km.
	/// </summary>
	public partial class UltraHighVoltageCostSystem : GameSystemBase
	{
		private UltraHighVoltageLineSystem m_LineSystem;
		private EntityQuery m_CompositionQuery;
		private bool m_ObjectCostWarningLogged;

		protected override void OnCreate()
		{
			base.OnCreate();
			m_LineSystem = World.GetOrCreateSystemManaged<UltraHighVoltageLineSystem>();
			m_CompositionQuery = GetEntityQuery(
				ComponentType.ReadWrite<PlaceableNetComposition>(),
				ComponentType.ReadOnly<PrefabRef>(),
				ComponentType.ReadOnly<NetCompositionObject>(),
				ComponentType.ReadOnly<Created>());
		}

		protected override void OnUpdate()
		{
			Entity lineEntity = m_LineSystem.LinePrefabEntity;
			if (lineEntity == Entity.Null)
				return;

			// Complete the native initialization job before overwriting its calculated costs.
			EntityManager.CompleteDependencyBeforeRW<PlaceableNetComposition>();
			ApplyDisplayedCost(lineEntity);

			var entities = m_CompositionQuery.ToEntityArray(Allocator.Temp);
			try
			{
				for (int i = 0; i < entities.Length; i++)
				{
					Entity entity = entities[i];
					if (EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab == lineEntity)
						ApplyCompositionCost(entity);
				}
			}
			finally
			{
				entities.Dispose();
			}
		}

		private void ApplyDisplayedCost(Entity lineEntity)
		{
			if (!EntityManager.TryGetComponent<PlaceableNetData>(lineEntity, out var data))
				return;
			if (data.m_DefaultConstructionCost == UltraHighVoltageLineSystem.ConstructionCostPerSegment &&
				data.m_DefaultUpkeepCost == UltraHighVoltageLineSystem.UpkeepCostPerSegment)
				return;

			data.m_DefaultConstructionCost = UltraHighVoltageLineSystem.ConstructionCostPerSegment;
			data.m_DefaultUpkeepCost = UltraHighVoltageLineSystem.UpkeepCostPerSegment;
			EntityManager.SetComponentData(lineEntity, data);
		}

		private void ApplyCompositionCost(Entity entity)
		{
			uint objectCost = GetObjectCost(entity);
			if (objectCost > UltraHighVoltageLineSystem.ConstructionCostPerSegment && !m_ObjectCostWarningLogged)
			{
				Mod.log.Error($"Attached power-line objects cost {objectCost * UltraHighVoltageLineSystem.CostUnitsPerKilometer}/km, exceeding the requested total");
				m_ObjectCostWarningLogged = true;
			}

			var data = EntityManager.GetComponentData<PlaceableNetComposition>(entity);
			data.m_ConstructionCost = objectCost >= UltraHighVoltageLineSystem.ConstructionCostPerSegment
				? 0u
				: (uint)(UltraHighVoltageLineSystem.ConstructionCostPerSegment - objectCost);
			data.m_UpkeepCost = UltraHighVoltageLineSystem.UpkeepCostPerSegment;
			EntityManager.SetComponentData(entity, data);
		}

		private uint GetObjectCost(Entity entity)
		{
			uint total = 0u;
			var objects = EntityManager.GetBuffer<NetCompositionObject>(entity, true);
			for (int i = 0; i < objects.Length; i++)
			{
				var compositionObject = objects[i];
				if (!EntityManager.TryGetComponent<PlaceableObjectData>(compositionObject.m_Prefab, out var data))
					continue;

				uint cost = data.m_ConstructionCost;
				if (compositionObject.m_Spacing > 0.1f)
					cost = (uint)UnityEngine.Mathf.RoundToInt(cost * (8f / compositionObject.m_Spacing));
				total += cost;
			}
			return total;
		}

	}
}
