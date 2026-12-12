using System;
using System.Collections.Generic;
using Game;
using Game.Prefabs;
using Game.SceneFlow;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace WesternDevelopment
{
	/// <summary>
	/// Creates "state-owned" variants of the game's non-residential signature buildings.
	/// The variants are regular building prefabs, but carry a build cost and the
	/// <see cref="StateOwnedBuilding"/> marker used by <see cref="StateOwnedDividendSystem"/>.
	/// </summary>
	public partial class StateOwnedBuildingSystem : GameSystemBase
	{
		public const string PrefabSuffix = " StateOwned";

		/// <summary>
		/// Price of the state-owned variant of <paramref name="prefab"/>. See
		/// <see cref="StateOwnedPricing"/> for how the footprint and production space are turned
		/// into money.
		/// </summary>
		private StateOwnedPricing.Quote QuoteFor(PrefabBase prefab)
		{
			var prefabEntity = m_PrefabSystem.TryGetEntity(prefab, out var entity) ? entity : Entity.Null;
			return StateOwnedPricing.ForPrefab(EntityManager, m_PrefabSystem, prefabEntity);
		}

		private PrefabSystem m_PrefabSystem;
		private EntityQuery m_PrefabQuery;
		private int m_FrameCounter;
		private bool m_Done;
		private bool m_MissingLogged;

		private static readonly Dictionary<string, string> s_ClonedNames = new();

		/// <summary>Clone prefab name -> original prefab name, read by the localization source.</summary>
		public static IReadOnlyDictionary<string, string> ClonedNames => s_ClonedNames;

		protected override void OnCreate()
		{
			base.OnCreate();
			m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
			m_PrefabQuery = GetEntityQuery(ComponentType.ReadOnly<PrefabData>());
		}

		protected override void OnUpdate()
		{
			if (m_Done)
				return;

			// Base-game prefabs are loaded after mods; retry until they exist.
			m_FrameCounter++;
			if (m_FrameCounter % 30 != 0)
				return;

			try
			{
				m_Done = TryCreateVariants();
			}
			catch (Exception exception)
			{
				Mod.log.Error(exception, "Failed to create state-owned building variants");
				m_Done = true;
			}

			if (!m_Done && !m_MissingLogged && m_FrameCounter > 900)
			{
				Mod.log.Error("Signature building prefabs were not found in time");
				m_MissingLogged = true;
			}
		}

		private bool TryCreateVariants()
		{
			var entities = m_PrefabQuery.ToEntityArray(Allocator.Temp);
			var created = 0;
			var signatures = 0;
			var extractors = 0;
			var extractorNotBuilding = 0;
			var extractorWithoutUi = 0;
			var minCost = int.MaxValue;
			var maxCost = 0;
			var withOriginalCost = 0;
			var priced = new List<(string Name, int Cost, string Breakdown)>();
			try
			{
				for (var i = 0; i < entities.Length; i++)
				{
					if (!m_PrefabSystem.TryGetPrefab<PrefabBase>(entities[i], out var prefab))
						continue;

					// Two sources: city signature buildings (including residential and mixed use)
					// and specialised-industry buildings.
					var isSignature = prefab.TryGet<SignatureBuilding>(out _);
					var isExtractor = prefab.TryGet<ExtractorFacility>(out _);
					if (!isSignature && !isExtractor)
						continue;

					if (isSignature)
						signatures++;
					if (isExtractor)
					{
						extractors++;
						if (prefab is not BuildingPrefab)
						{
							extractorNotBuilding++;
							continue;
						}

						if (!prefab.TryGet<UIObject>(out _))
						{
							extractorWithoutUi++;
							continue;
						}
					}

					if (prefab is not BuildingPrefab)
						continue;

					var cloneName = prefab.name + PrefabSuffix;
					if (s_ClonedNames.ContainsKey(cloneName))
						continue;
					if (PrefabExists(cloneName))
					{
						s_ClonedNames[cloneName] = prefab.name;
						continue;
					}

					var clone = prefab.Clone(cloneName);
					if (clone == null)
					{
						Mod.log.Error($"Could not clone building '{prefab.name}'");
						continue;
					}

					clone.asset = null;
					clone.Remove<ObsoleteIdentifiers>();

					clone.AddOrGetComponent<StateOwnedBuilding>();

					// Priced from the source asset (footprint, production space, original cost).
					var quote = QuoteFor(prefab);
					minCost = Math.Min(minCost, quote.Cost);
					maxCost = Math.Max(maxCost, quote.Cost);
					priced.Add((prefab.name, quote.Cost, quote.Breakdown));
					if (quote.OriginalCostTerm > 0)
					{
						withOriginalCost++;
						Mod.LogSummary($"Pricing '{prefab.name}' -> {quote.Cost:N0} [{quote.Breakdown}]");
					}
					else if (Mod.LogLevel >= ModLogLevel.Verbose)
					{
						Mod.LogVerbose($"Pricing '{prefab.name}' -> {quote.Cost:N0} [{quote.Breakdown}]");
					}
					var placeable = clone.AddOrGetComponent<PlaceableObject>();
					placeable.m_ConstructionCost = (uint)quote.Cost;

					// Building thumbnails are rendered per prefab, so a clone has none.
					// Reuse the source prefab's thumbnail URL (with the same query the native
					// thumbnail path uses) so the menu shows the right picture.
					var uiObject = clone.GetComponent<UIObject>();
					if (uiObject != null && string.IsNullOrEmpty(uiObject.m_Icon))
						uiObject.m_Icon = prefab.thumbnailUrl + "?width=128&height=128";

					if (!m_PrefabSystem.AddPrefab(clone))
					{
						Mod.log.Error($"Failed to register state-owned prefab '{cloneName}'");
						continue;
					}

					s_ClonedNames[cloneName] = prefab.name;
					created++;
				}
			}
			finally
			{
				entities.Dispose();
			}

			Mod.LogSummary(
				$"State-owned scan: signatures={signatures}, extractors={extractors}, " +
				$"extractorNotBuilding={extractorNotBuilding}, extractorWithoutUi={extractorWithoutUi}, created={created}");

			if (created > 0)
			{
				Mod.LogSummary($"Created {created} state-owned building variant(s)");
				Mod.LogSummary(
					$"State-owned building pricing: {minCost:N0} – {maxCost:N0}, " +
					$"originalCostTerm={withOriginalCost}/{created} " +
					$"(set log level to Verbose for the full per-building breakdown)");
				LogPriceExtremes(priced);
				GameManager.instance.localizationManager.ReloadActiveLocale();
			}

			return true;
		}

		/// <summary>Logs the cheapest and most expensive variants so the bands can be sanity checked.</summary>
		private static void LogPriceExtremes(List<(string Name, int Cost, string Breakdown)> priced)
		{
			if (priced == null || priced.Count == 0)
				return;

			priced.Sort((a, b) => a.Cost.CompareTo(b.Cost));
			var wanted = Math.Min(3, priced.Count);

			var text = new System.Text.StringBuilder();
			for (var i = 0; i < wanted; i++)
				Append(text, priced[i]);
			Mod.LogSummary($"Pricing cheapest: {text}");

			text.Length = 0;
			for (var i = priced.Count - wanted; i < priced.Count; i++)
				Append(text, priced[i]);
			Mod.LogSummary($"Pricing priciest: {text}");
		}

		private static void Append(System.Text.StringBuilder text, (string Name, int Cost, string Breakdown) entry)
		{
			if (text.Length > 0)
				text.Append(" | ");
			text.Append($"{entry.Name} {entry.Cost:N0} [{entry.Breakdown}]");
		}

		private bool PrefabExists(string name)
		{
			var entities = m_PrefabQuery.ToEntityArray(Allocator.Temp);
			try
			{
				for (var i = 0; i < entities.Length; i++)
				{
					if (m_PrefabSystem.TryGetPrefab<PrefabBase>(entities[i], out var candidate) &&
						candidate.name == name)
						return true;
				}
			}
			finally
			{
				entities.Dispose();
			}

			return false;
		}
	}
}
