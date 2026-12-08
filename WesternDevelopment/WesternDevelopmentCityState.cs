using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Stable, versioned city-level save envelope.
	///
	/// DO NOT change this struct's field layout or serialization order. Future fields must
	/// use the reserved slots and bump <see cref="CurrentVersion"/>; if the slots run out,
	/// add a new component type instead of changing this one.
	/// </summary>
	public struct WesternDevelopmentCityState : IComponentData, ISerializable
	{
		public const uint CurrentVersion = 1;

		public uint m_Version;
		public uint m_Flags;
		public int m_Month;
		public long m_TotalPaid;
		public long m_PaidThisMonth;
		public long m_LastMonthPaid;

		// Reserved for future city-wide data. Assign only; never add/remove fields.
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

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(m_Version);
			writer.Write(m_Flags);
			writer.Write(m_Month);
			writer.Write(m_TotalPaid);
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
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out m_Version);
			reader.Read(out m_Flags);
			reader.Read(out m_Month);
			reader.Read(out m_TotalPaid);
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
		}
	}
}
