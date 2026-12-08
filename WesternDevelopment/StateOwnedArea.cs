using System;
using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Game.Prefabs;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Marks a specialised-industry area prefab as its state-owned variant. The marker is written
	/// to both the prefab and the area instances, so cost and UI code can recognise it cheaply.
	/// </summary>
	[ComponentMenu("Areas/", new Type[] { typeof(AreaPrefab) })]
	public class StateOwnedArea : ComponentBase
	{
		/// <summary>Share of the extractor companies' monthly profit paid to the city, in percent.</summary>
		public int m_DividendRate = 30;

		public override void GetPrefabComponents(HashSet<ComponentType> components)
		{
			components.Add(ComponentType.ReadWrite<StateOwnedAreaData>());
		}

		public override void GetArchetypeComponents(HashSet<ComponentType> components)
		{
			components.Add(ComponentType.ReadWrite<StateOwnedAreaData>());
		}

		public override void Initialize(EntityManager entityManager, Entity entity)
		{
			base.Initialize(entityManager, entity);
			entityManager.SetComponentData(entity, new StateOwnedAreaData
			{
				m_DividendRate = m_DividendRate,
			});
		}
	}

	/// <summary>Runtime marker for a state-owned specialised-industry area.</summary>
	public struct StateOwnedAreaData : IComponentData, ISerializable
	{
		public int m_DividendRate;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			int rate = m_DividendRate;
			writer.Write(rate);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out m_DividendRate);
		}
	}
}
