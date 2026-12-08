using System;
using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Game.Prefabs;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Marks a prefab as the state-owned variant of a signature building. The default share is
	/// the ceiling for this building type; players may lower it at runtime (not yet exposed in UI).
	/// </summary>
	[ComponentMenu("Buildings/", new Type[] { typeof(BuildingPrefab) })]
	public class StateOwnedBuilding : ComponentBase
	{
		/// <summary>Share of monthly profit paid to the city, in percent (0-100).</summary>
		public int m_DividendRate = 50;

		public override void GetPrefabComponents(HashSet<ComponentType> components)
		{
			components.Add(ComponentType.ReadWrite<StateOwnedBuildingData>());
		}

		public override void GetArchetypeComponents(HashSet<ComponentType> components)
		{
			components.Add(ComponentType.ReadWrite<StateOwnedBuildingData>());
		}

		public override void Initialize(EntityManager entityManager, Entity entity)
		{
			base.Initialize(entityManager, entity);
			entityManager.SetComponentData(entity, new StateOwnedBuildingData
			{
				m_DividendRate = m_DividendRate,
				m_Accumulator = 0f,
			});
		}
	}

	/// <summary>Runtime state for one state-owned building: payout rate and fractional remainder.</summary>
	public struct StateOwnedBuildingData : IComponentData, ISerializable
	{
		public int m_DividendRate;

		/// <summary>
		/// Fractional money below one unit carried between settlements. Unpaid whole units are
		/// discarded rather than accumulated as company debt.
		/// </summary>
		public float m_Accumulator;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			int rate = m_DividendRate;
			float accumulator = m_Accumulator;
			writer.Write(rate);
			writer.Write(accumulator);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out m_DividendRate);
			reader.Read(out m_Accumulator);
		}
	}
}
