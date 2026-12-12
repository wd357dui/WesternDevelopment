using System;
using System.Collections.Generic;
using System.Reflection;
using Colossal.UI.Binding;
using Game.City;
using Game.Common;
using Game.Prefabs;
using Game.Simulation;
using Game.UI.InGame;
using HarmonyLib;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace WesternDevelopment
{
	/// <summary>Shared state/reflection for the "国有分红" statistics series.</summary>
	internal static class StatisticsDividendShared
	{
		/// <summary>
		/// Stat key/prefab-name used for the synthetic item. Matches
		/// <see cref="BudgetUIShared.ItemId"/> so the existing budget locale entries plus the
		/// statistics locale entries registered in <c>StateOwnedLocale</c> all line up.
		/// </summary>
		public const string Key = "StateOwnedDividend";

		/// <summary>
		/// Old placeholder identity, kept only so a stat item still in memory from a previous
		/// build can be recognised. Never exposed to the UI any more: React subscribes to
		/// <c>groups[entity]</c> for every tree node, and querying a non-existent entity throws
		/// inside <c>EntityManager.HasComponent</c>, which took down the whole UI.
		/// </summary>
		public static readonly Entity Sentinel = new Entity { Index = 0x3FFFFF00, Version = 1 };

		/// <summary>
		/// Identity used for our synthetic item. The city entity exists, has no
		/// <c>UIGroupElement</c>/<c>StatisticsData</c>, so React can safely query its children
		/// (returns none) and no native prefab lookup is ever performed on it.
		/// </summary>
		public static Entity GetItemEntity(StatisticsUISystem ui) =>
			ui.World.GetOrCreateSystemManaged<CitySystem>().City;

		public static readonly FieldInfo SampleRangeField =
			AccessTools.Field(typeof(StatisticsUISystem), "m_SampleRange");

		public static readonly FieldInfo CityStatisticsField =
			AccessTools.Field(typeof(StatisticsUISystem), "m_CityStatisticsSystem");

		public static readonly FieldInfo TimeUIField =
			AccessTools.Field(typeof(StatisticsUISystem), "m_TimeUISystem");

		public static readonly FieldInfo TimeDataQueryField =
			AccessTools.Field(typeof(StatisticsUISystem), "m_TimeDataQuery");

		public static bool ReflectionReady =>
			SampleRangeField != null && CityStatisticsField != null &&
			TimeUIField != null && TimeDataQueryField != null;
	}

	/// <summary>
	/// Adds a selectable "国有分红" item to the native city-statistics tree, under the income
	/// group (the one whose children are all income subgroups such as tax / fees / trade).
	///
	/// <para>
	/// Appended in a <c>CacheChildren</c> postfix so both the tree binding
	/// (<c>BindGroups</c>) and "add whole group" (<c>TryAddChildren</c>) see it. Once selected,
	/// the normal selection plumbing (<c>ProcessAddStat</c>) treats it as a plain income leaf and
	/// stacks it with the other income lines; its values come from
	/// <see cref="StatisticsDividendDataPatch"/>.
	/// </para>
	/// </summary>
	[HarmonyPatch(typeof(StatisticsUISystem), "CacheChildren")]
	internal static class StatisticsDividendTreePatch
	{
		private static bool s_Logged;
		private static bool s_Diagnosed;

		private static bool s_ErrorLogged;

		[HarmonyPostfix]
		private static void Postfix(
			StatisticsUISystem __instance, Entity parentEntity, List<StatisticsUISystem.StatItem> cache)
		{
			// A throwing postfix breaks the whole 'statistics.groups' binding, which takes the
			// entire frontend down, so never let anything escape.
			try
			{
				Inject(__instance, parentEntity, cache);
			}
			catch (Exception exception)
			{
				if (!s_ErrorLogged)
				{
					s_ErrorLogged = true;
					Mod.log.Warn($"Dividend statistics item not injected: {exception}");
				}
			}
		}

		private static void Inject(
			StatisticsUISystem ui, Entity parentEntity, List<StatisticsUISystem.StatItem> cache)
		{
			if (cache == null || cache.Count == 0 || cache.Count > 64)
				return;
			if (!StatisticsDividendShared.ReflectionReady)
				return;
			var entityManager = ui.EntityManager;
			if (!entityManager.HasBuffer<UIGroupElement>(parentEntity))
				return;

			// Only the income level: every child is a subgroup. This excludes the category
			// level (money + groups) and the per-parameter leaf level.
			for (var i = 0; i < cache.Count; i++)
			{
				if (!cache[i].isSubgroup)
					return;
			}

			// ...and all of those subgroups are income (not expense/trade-export etc.).
			for (var i = 0; i < cache.Count; i++)
			{
				if (cache[i].statisticType != (int)StatisticType.Income)
				{
					if (!s_Diagnosed)
					{
						s_Diagnosed = true;
						Mod.LogSummary(
							$"Statistics subgroup type is {cache[i].statisticType} (key={cache[i].key}), " +
							"not Income; dividend item not injected here");
					}
					return;
				}
			}

			// The item needs a real entity: React subscribes to groups[entity] for every node.
			var itemEntity = StatisticsDividendShared.GetItemEntity(ui);
			if (itemEntity == Entity.Null)
				return;

			var color = BudgetUIShared.Color;
			if (!s_Logged)
			{
				s_Logged = true;
				Mod.LogSummary(
					$"Dividend statistics item injected under group {parentEntity} (children={cache.Count}, " +
					$"entity={itemEntity})");
			}
			cache.Add(new StatisticsUISystem.StatItem(
				100000,
				cache[0].category,
				parentEntity,
				itemEntity,
				(int)StatisticType.Income,
				StatisticUnitType.Money,
				0,
				StatisticsDividendShared.Key,
				color,
				false,
				false,
				false,
				true));
		}
	}

	/// <summary>
	/// Supplies the "国有分红" series. Reuses the native sampling/x mapping so the line stacks
	/// and aligns exactly like the other income bands, but the y values are the mod's own
	/// dividends (rolling one-month totals, matching how income statistics are stored).
	/// </summary>
	[HarmonyPatch(typeof(StatisticsUISystem), "GetStatisticData")]
	internal static class StatisticsDividendDataPatch
	{
		private static bool s_LoggedValues;
		private static bool s_LoggedError;

		[HarmonyPrefix]
		private static bool Prefix(
			StatisticsUISystem __instance,
			StatisticsUISystem.StatItem stat,
			ref NativeList<StatisticsUISystem.DataPoint> __result)
		{
			var itemEntity = StatisticsDividendShared.GetItemEntity(__instance);
			if (stat.key != StatisticsDividendShared.Key &&
			    stat.entity != StatisticsDividendShared.Sentinel &&
			    (itemEntity == Entity.Null || stat.entity != itemEntity))
				return true;
			if (!StatisticsDividendShared.ReflectionReady)
				return true;

			try
			{
				__result = BuildSeries(__instance);
				return false;
			}
			catch (Exception exception)
			{
				// Never fall back to vanilla here: our entity is not a real statistics prefab,
				// so GetStatisticData would throw and break the whole UI update.
				if (!s_LoggedError)
				{
					s_LoggedError = true;
					Mod.log.Warn($"Dividend statistics series failed, using empty series: {exception}");
				}
				__result = EmptySeries();
				return false;
			}
		}

		private static NativeList<StatisticsUISystem.DataPoint> EmptySeries()
		{
			var result = new NativeList<StatisticsUISystem.DataPoint>(1, Allocator.Temp);
			result.Add(new StatisticsUISystem.DataPoint { x = 0, y = 0 });
			return result;
		}

		private static NativeList<StatisticsUISystem.DataPoint> BuildSeries(StatisticsUISystem ui)
		{
			var cityStats = (ICityStatisticsSystem)StatisticsDividendShared.CityStatisticsField.GetValue(ui);
			var timeUi = (TimeUISystem)StatisticsDividendShared.TimeUIField.GetValue(ui);
			var timeQuery = (EntityQuery)StatisticsDividendShared.TimeDataQueryField.GetValue(ui);
			var range = (int)StatisticsDividendShared.SampleRangeField.GetValue(ui);

			cityStats.CompleteWriters();
			var samples = cityStats.sampleCount;

			var result = new NativeList<StatisticsUISystem.DataPoint>(8, Allocator.Temp);
			if (samples <= 1)
			{
				result.Add(new StatisticsUISystem.DataPoint { x = 0, y = 0 });
				return result;
			}

			// "Now" in the same absolute frame scale used by the history records.
			var lastFrame = SafeSampleFrame(cityStats, samples - 1);
			var series = DividendSeries.Capture(ui.EntityManager, ui.World, lastFrame);

			var firstFrame = (long)TimeData.GetSingleton(timeQuery).m_FirstFrame;

			// Mirror StatisticsUISystem.GetDataPoints: `num` is already clamped to the samples
			// that exist, and x is mapped from `samples - num`. Using the raw slider value would
			// index negatively whenever the range exceeds the recorded history (young city at
			// the one-year setting) and produced duplicated / underflowed x values.
			var num = Math.Min(range + 1, samples);
			if (num < 1)
				num = 1;
			var startIndex = samples - num;
			var startFrame = SafeSampleFrame(cityStats, startIndex);

			if (!s_LoggedValues)
			{
				s_LoggedValues = true;
				Mod.LogSummary(
					$"Dividend statistics series: samples={samples} range={range} num={num} " +
					$"start={startFrame} last={lastFrame} {series.Describe()}");
			}

			var firstX = Math.Max((long)startFrame - firstFrame, (long)timeUi.GetTicks() - 8192L * range);
			if (firstX < 0)
				firstX = 0;
			result.Add(new StatisticsUISystem.DataPoint { x = firstX, y = series.MonthlyAt(startFrame) });

			if (num > 2)
			{
				var interval = GetSampleInterval(num);
				// Same kept samples as GetDataPoints (counter starts at 0 for i = 1), but step
				// directly by `interval` instead of scanning every sample.
				for (var i = 1; i < num - 1; i += interval)
				{
					var frame = SafeSampleFrame(cityStats, startIndex + i);
					result.Add(new StatisticsUISystem.DataPoint
					{
						x = Math.Max((long)frame - firstFrame, 0L),
						y = series.MonthlyAt(frame),
					});
				}
			}

			result.Add(new StatisticsUISystem.DataPoint
			{
				x = (long)timeUi.GetTicks() + 183L,
				y = series.MonthlyAt(lastFrame),
			});
			return result;
		}

		private static int GetSampleInterval(int range)
		{
			const int kMaxPoints = 32;
			if (range <= kMaxPoints)
				return 1;
			return Math.Max(1, (range - 2) / (kMaxPoints - 2));
		}

		private static uint SafeSampleFrame(ICityStatisticsSystem stats, int index)
		{
			if (index < 0)
				return 0;
			if (index >= stats.sampleCount)
				index = stats.sampleCount - 1;
			if (index < 0)
				return 0;
			return stats.GetSampleFrameIndex(index);
		}

		/// <summary>
		/// Dividends expressed the way native income statistics are: the rolling total of the last
		/// <see cref="kSamplesPerMonth"/> samples (one displayed month), because income prefabs use
		/// <c>StatisticCollectionType.Daily</c> and the chart reads <c>CityStatistic.m_TotalValue</c>.
		/// Per-month totals come from the persisted history plus the still-open month.
		/// </summary>
		private struct DividendSeries
		{
			private const uint kFramesPerMonth = 262144u;
			private const int kSamplesPerMonth = 32;

			private int[] m_Months;
			private long[] m_PerSample;
			private int m_CurrentMonth;
			private long m_CurrentPerSample;
			private int m_EarlyFromMonth;
			private long m_EarlyPerSample;

			/// <summary>Rolling one-month sum ending at <paramref name="frame"/>.</summary>
			public long MonthlyAt(uint frame)
			{
				var month = (int)(frame / kFramesPerMonth);
				var offset = (int)((frame % kFramesPerMonth) / 8192u);
				if (offset < 0)
					offset = 0;
				if (offset > kSamplesPerMonth - 1)
					offset = kSamplesPerMonth - 1;

				var fromPrevious = kSamplesPerMonth - 1 - offset;
				var total = (kSamplesPerMonth - fromPrevious) * RateOf(month);
				if (fromPrevious > 0)
					total += fromPrevious * RateOf(month - 1);
				return total;
			}

			/// <summary>Dividends paid per statistics sample during <paramref name="month"/>.</summary>
			private long RateOf(int month)
			{
				if (month >= m_CurrentMonth)
					return m_CurrentPerSample;
				if (m_Months != null && m_Months.Length > 0)
				{
					var best = -1;
					for (var i = 0; i < m_Months.Length; i++)
					{
						if (m_Months[i] == month)
							return m_PerSample[i];
						if (m_Months[i] < month)
							best = i;
					}
					// Gaps (game closed across a month boundary) reuse the previous known month.
					if (best >= 0)
						return m_PerSample[best];
				}
				// Older than anything recorded: only the months inferred from the unaccounted
				// total are non-zero. Before the first payment there was no dividend at all.
				return month >= m_EarlyFromMonth ? m_EarlyPerSample : 0;
			}

			public string Describe() =>
				$"months={m_Months?.Length ?? 0} currentMonth={m_CurrentMonth} " +
				$"currentPerSample={m_CurrentPerSample} earlyFrom={m_EarlyFromMonth} " +
				$"earlyPerSample={m_EarlyPerSample}";

			public static DividendSeries Capture(EntityManager entityManager, World world, uint nowFrame)
			{
				var series = new DividendSeries { m_EarlyFromMonth = int.MaxValue };
				var city = world.GetOrCreateSystemManaged<CitySystem>().City;
				if (city == Entity.Null)
					return series;

				long total = 0;
				long partial = 0;
				long lastMonth = 0;
				if (entityManager.HasComponent<WesternDevelopmentCityState>(city))
				{
					var ledger = entityManager.GetComponentData<WesternDevelopmentCityState>(city);
					total = ledger.m_TotalPaid;
					partial = ledger.m_PaidThisMonth;
					lastMonth = ledger.m_LastMonthPaid;
				}

				var currentMonth = (int)(nowFrame / kFramesPerMonth);
				series.m_CurrentMonth = currentMonth;
				var monthStart = (uint)currentMonth * kFramesPerMonth;
				var elapsed = (int)((nowFrame - monthStart) / 8192u) + 1;
				if (elapsed < 1)
					elapsed = 1;

				// Payments are settled many times per day, so the open month accrues smoothly:
				// spread what has been paid so far over the samples elapsed so far.
				var lastPerSample = lastMonth / kSamplesPerMonth;
				series.m_CurrentPerSample = partial > 0 ? partial / elapsed : lastPerSample;

				long knownSum = 0;
				var knownCount = 0;
				if (entityManager.HasBuffer<WesternDevelopmentDividendHistory>(city))
				{
					var buffer = entityManager.GetBuffer<WesternDevelopmentDividendHistory>(city);
					if (buffer.Length > 0)
					{
						series.m_Months = new int[buffer.Length];
						series.m_PerSample = new long[buffer.Length];
						for (var i = 0; i < buffer.Length; i++)
						{
							series.m_Months[i] = buffer[i].m_Month;
							series.m_PerSample[i] = buffer[i].m_Paid / kSamplesPerMonth;
							knownSum += buffer[i].m_Paid;
						}
						knownCount = buffer.Length;
					}
				}
				if (knownCount == 0 && lastMonth > 0)
				{
					series.m_Months = new[] { currentMonth - 1 };
					series.m_PerSample = new[] { lastPerSample };
					knownSum = lastMonth;
					knownCount = 1;
				}

				// Whatever the recorded months do not account for was paid before the retained
				// window. Spread it over as many months as the average payout implies; anything
				// earlier stays at zero (no dividends before the buildings existed).
				var remaining = total - knownSum - partial;
				if (remaining < 0)
					remaining = 0;
				var average = knownCount > 0 ? knownSum / knownCount : 0;
				var extra = average > 0 ? (int)Math.Round((double)remaining / average) : 0;
				if (extra < 0)
					extra = 0;
				if (extra > 120)
					extra = 120;
				if (extra > 0)
				{
					var oldest = series.m_Months != null && series.m_Months.Length > 0
						? series.m_Months[0]
						: currentMonth - 1;
					series.m_EarlyFromMonth = oldest - extra;
					series.m_EarlyPerSample = remaining / extra / kSamplesPerMonth;
				}
				return series;
			}
		}
	}
}
