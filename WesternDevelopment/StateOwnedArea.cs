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
				m_Version = StateOwnedAreaData.CurrentVersion,
			});
		}
	}

	/// <summary>
	/// Runtime marker for a state-owned specialised-industry area.
	///
	/// Versioned, reserved-slot save envelope, matching the other WesternDevelopment base
	/// components. Every save written by this build carries <see cref="CurrentVersion"/> as its
	/// first field, so deserialization always reads the full versioned layout.
	/// </summary>
	public struct StateOwnedAreaData : IComponentData, ISerializable
	{
		public const uint CurrentVersion = 1;

		public uint m_Version;
		public uint m_Flags;

		// Reserved for future per-area data. Assign only; never add/remove fields.
		public int m_Reserved0;
		public int m_Reserved1;
		public int m_Reserved2;
		public int m_Reserved3;
		public int m_Reserved4;
		public int m_Reserved5;
		public int m_Reserved6;
		public int m_Reserved7;
		public int m_Reserved8;
		public long m_ReservedLong0;
		public long m_ReservedLong1;
		public long m_ReservedLong2;
		public long m_ReservedLong3;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(m_Version);
			writer.Write(m_Flags);
			writer.Write(m_Reserved0);
			writer.Write(m_Reserved1);
			writer.Write(m_Reserved2);
			writer.Write(m_Reserved3);
			writer.Write(m_Reserved4);
			writer.Write(m_Reserved5);
			writer.Write(m_Reserved6);
			writer.Write(m_Reserved7);
			writer.Write(m_Reserved8);
			writer.Write(m_ReservedLong0);
			writer.Write(m_ReservedLong1);
			writer.Write(m_ReservedLong2);
			writer.Write(m_ReservedLong3);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out m_Version);
			reader.Read(out m_Flags);
			reader.Read(out m_Reserved0);
			reader.Read(out m_Reserved1);
			reader.Read(out m_Reserved2);
			reader.Read(out m_Reserved3);
			reader.Read(out m_Reserved4);
			reader.Read(out m_Reserved5);
			reader.Read(out m_Reserved6);
			reader.Read(out m_Reserved7);
			reader.Read(out m_Reserved8);
			reader.Read(out m_ReservedLong0);
			reader.Read(out m_ReservedLong1);
			reader.Read(out m_ReservedLong2);
			reader.Read(out m_ReservedLong3);
		}
	}
}
