using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Stable, versioned per-building save envelope for state-owned buildings.
	///
	/// DO NOT change this struct's field layout or serialization order. Future fields must
	/// use the reserved slots and bump <see cref="CurrentVersion"/>; if the slots run out,
	/// add a new component type instead.
	/// </summary>
	public struct WesternDevelopmentBuildingState : IComponentData, ISerializable
	{
		public const uint CurrentVersion = 1;

		public uint m_Version;
		public uint m_Flags;
		public int m_Month;
		public int m_DividendRate;   // -1 = paused, 0 = uninitialized, 1..100 active
		public int m_RateCeiling;    // fixed at building creation
		public float m_Accumulator;  // fractional money carried between settlements
		public long m_PaidThisMonth;
		public long m_LastMonthPaid;

		// Reserved for future per-building data. Assign only; never add/remove fields.
		public int m_Reserved0;
		public int m_Reserved1;
		public int m_Reserved2;
		public int m_Reserved3;
		public int m_Reserved4;
		public int m_Reserved5;
		public int m_Reserved6;
		public int m_Reserved7;
		public long m_ReservedLong0;
		public long m_ReservedLong1;
		public long m_ReservedLong2;
		public long m_ReservedLong3;
		public long m_ReservedLong4;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(m_Version);
			writer.Write(m_Flags);
			writer.Write(m_Month);
			writer.Write(m_DividendRate);
			writer.Write(m_RateCeiling);
			writer.Write(m_Accumulator);
			writer.Write(m_PaidThisMonth);
			writer.Write(m_LastMonthPaid);
			writer.Write(m_Reserved0);
			writer.Write(m_Reserved1);
			writer.Write(m_Reserved2);
			writer.Write(m_Reserved3);
			writer.Write(m_Reserved4);
			writer.Write(m_Reserved5);
			writer.Write(m_Reserved6);
			writer.Write(m_Reserved7);
			writer.Write(m_ReservedLong0);
			writer.Write(m_ReservedLong1);
			writer.Write(m_ReservedLong2);
			writer.Write(m_ReservedLong3);
			writer.Write(m_ReservedLong4);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out m_Version);
			reader.Read(out m_Flags);
			reader.Read(out m_Month);
			reader.Read(out m_DividendRate);
			reader.Read(out m_RateCeiling);
			reader.Read(out m_Accumulator);
			reader.Read(out m_PaidThisMonth);
			reader.Read(out m_LastMonthPaid);
			reader.Read(out m_Reserved0);
			reader.Read(out m_Reserved1);
			reader.Read(out m_Reserved2);
			reader.Read(out m_Reserved3);
			reader.Read(out m_Reserved4);
			reader.Read(out m_Reserved5);
			reader.Read(out m_Reserved6);
			reader.Read(out m_Reserved7);
			reader.Read(out m_ReservedLong0);
			reader.Read(out m_ReservedLong1);
			reader.Read(out m_ReservedLong2);
			reader.Read(out m_ReservedLong3);
			reader.Read(out m_ReservedLong4);
		}
	}
}
