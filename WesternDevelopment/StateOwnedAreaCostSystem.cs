using Game;
using Game.Prefabs;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Writes the construction cost of a state-owned area into its <see cref="Temp"/> entity.
	///
	/// This mirrors the game's own <c>Game.Net.CostSystem</c>: the tool creates temp entities,
	/// a cost system fills in <c>Temp.m_Cost</c>, and <c>ToolApplySystem</c> charges the sum once
	/// when the action is applied. Because the native apply path is unchanged, cancelling while
	/// paused costs nothing and deleting or relocating an existing area is never charged again.
	/// </summary>
	public partial class StateOwnedAreaCostSystem : GameSystemBase
	{
		private EntityQuery m_TempQuery;

		protected override void OnCreate()
		{
			base.OnCreate();
			m_TempQuery = GetEntityQuery(
				ComponentType.ReadWrite<Temp>(),
				ComponentType.ReadOnly<PrefabRef>(),
				ComponentType.ReadOnly<Game.Areas.Area>());
		}

		protected override void OnUpdate()
		{
			var entities = m_TempQuery.ToEntityArray(Allocator.Temp);
			try
			{
				for (var i = 0; i < entities.Length; i++)
				{
					var entity = entities[i];
					var prefab = EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab;
					if (!EntityManager.HasComponent<StateOwnedAreaData>(prefab))
						continue;

					var temp = EntityManager.GetComponentData<Temp>(entity);
					var cost = GetCost(entity, prefab, temp);
					if (temp.m_Cost == cost)
						continue;

					temp.m_Cost = cost;
					EntityManager.SetComponentData(entity, temp);
				}
			}
			finally
			{
				entities.Dispose();
			}
		}

		private int GetCost(Entity entity, Entity prefab, Temp temp)
		{
			// Cancelled or invalid placements are never charged.
			if ((temp.m_Flags & TempFlags.Cancel) != 0)
				return 0;
			if (EntityManager.HasComponent<Warning>(entity))
				return 0;

			// Only a newly created area costs money. Moving, editing or deleting an existing
			// state-owned area is free, which matches the native "no double charge" semantics.
			if ((temp.m_Flags & TempFlags.Create) == 0)
				return 0;

			if (!EntityManager.HasComponent<PlaceableObjectData>(prefab))
				return 0;

			return (int)EntityManager.GetComponentData<PlaceableObjectData>(prefab).m_ConstructionCost;
		}
	}
}
