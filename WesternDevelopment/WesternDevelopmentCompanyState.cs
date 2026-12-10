using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Stable, versioned per-company save envelope.
	///
	/// DO NOT change this struct's field layout or serialization order. Future fields must
	/// use the reserved slots and bump <see cref="CurrentVersion"/>; if the slots run out,
	/// add a new component type instead of changing this one.
	/// </summary>
	public struct WesternDevelopmentCompanyState : IComponentData, ISerializable
	{
		public const uint CurrentVersion = 1;

		/// <summary>Cash baseline has been captured after the company moved in.</summary>
		public const uint kFlagCashBaselineReady = 1u << 0;

		public uint m_Version;
		public uint m_Flags;
		public int m_Month;

		/// <summary>
		/// Resource.Money at the start of <see cref="m_Month"/>. Previously named
		/// m_WorthAtMonthStart; slot and serialization order are unchanged.
		/// </summary>
		public int m_CashAtMonthStart;
		public int m_ThisMonthProfit;
		public int m_LastMonthProfit;
		public int m_OwnDividendThisMonth;

		// Reserved for future per-company data. Assign only; never add/remove fields.
		public int m_Reserved0;
		public int m_Reserved1;
		public int m_Reserved2;
		public int m_Reserved3;
		public int m_Reserved4;
		public int m_Reserved5;
		public long m_ReservedLong0;
		public long m_ReservedLong1;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(m_Version);
			writer.Write(m_Flags);
			writer.Write(m_Month);
			writer.Write(m_CashAtMonthStart);
			writer.Write(m_ThisMonthProfit);
			writer.Write(m_LastMonthProfit);
			writer.Write(m_OwnDividendThisMonth);
			writer.Write(m_Reserved0);
			writer.Write(m_Reserved1);
			writer.Write(m_Reserved2);
			writer.Write(m_Reserved3);
			writer.Write(m_Reserved4);
			writer.Write(m_Reserved5);
			writer.Write(m_ReservedLong0);
			writer.Write(m_ReservedLong1);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out m_Version);
			reader.Read(out m_Flags);
			reader.Read(out m_Month);
			reader.Read(out m_CashAtMonthStart);
			reader.Read(out m_ThisMonthProfit);
			reader.Read(out m_LastMonthProfit);
			reader.Read(out m_OwnDividendThisMonth);
			reader.Read(out m_Reserved0);
			reader.Read(out m_Reserved1);
			reader.Read(out m_Reserved2);
			reader.Read(out m_Reserved3);
			reader.Read(out m_Reserved4);
			reader.Read(out m_Reserved5);
			reader.Read(out m_ReservedLong0);
			reader.Read(out m_ReservedLong1);
		}
	}
}
