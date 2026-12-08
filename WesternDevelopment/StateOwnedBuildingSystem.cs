using System;
using System.Collections.Generic;
using Game;
using Game.Prefabs;
using Game.SceneFlow;
using Unity.Collections;
using Unity.Entities;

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

		/// <summary>Build cost of a state-owned variant. Exact balance is still to be decided.</summary>
		public const uint ConstructionCost = 50000u;

		public const int DefaultDividendRate = 50;

		/// <summary>Specialised-industry buildings use the lower 30% ceiling.</summary>
		public const int ExtractorDividendRate = 30;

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

					var owned = clone.AddOrGetComponent<StateOwnedBuilding>();
					// 0 means "resolve from the current settings when the instance is first
					// migrated into WesternDevelopmentBuildingState".
					owned.m_DividendRate = 0;

					var placeable = clone.AddOrGetComponent<PlaceableObject>();
					placeable.m_ConstructionCost = ConstructionCost;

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
				GameManager.instance.localizationManager.ReloadActiveLocale();
			}

			return true;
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
