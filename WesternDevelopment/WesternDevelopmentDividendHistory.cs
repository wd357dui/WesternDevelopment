using Colossal.Serialization.Entities;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// One settled month of state-owned dividend history, kept in a ring buffer on the city
	/// entity (newest last, capped at 12 entries). Read by <c>StatisticsDividendHistoryPatch</c>
	/// to draw the "国有分红" line in the native city-statistics chart.
	///
	/// Stored as a <see cref="DynamicBuffer{T}"/> rather than packed into
	/// <see cref="WesternDevelopmentCityState"/>: that struct's layout is frozen (reserved
	/// slots only) and 12 months do not fit in the remaining slots.
	/// </summary>
	public struct WesternDevelopmentDividendHistory : IBufferElementData, ISerializable
	{
		/// <summary>Absolute in-game month index the record belongs to.</summary>
		public int m_Month;

		/// <summary>Total dividend paid to the city during that month.</summary>
		public long m_Paid;

		/// <summary>
		/// Simulation frame index at the month roll, used as the chart x-coordinate so the
		/// line aligns with the native statistics samples (x is in frames since the first frame).
		/// </summary>
		public uint m_FrameIndex;

		public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
		{
			writer.Write(m_Month);
			writer.Write(m_Paid);
			writer.Write(m_FrameIndex);
		}

		public void Deserialize<TReader>(TReader reader) where TReader : IReader
		{
			reader.Read(out m_Month);
			reader.Read(out m_Paid);
			reader.Read(out m_FrameIndex);
		}
	}
}
