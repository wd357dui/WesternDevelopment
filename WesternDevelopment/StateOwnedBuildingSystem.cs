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

		/// <summary>Build cost of a state-owned variant. Exact balance is still to be decided.</summary>
		public const uint ConstructionCost = 50000u;

		/// <summary>Suffix for eased requirement prefabs cloned from the base game's shared ones.</summary>
		private const string EasedRequirementSuffix = " StateOwnedEased";

		private PrefabSystem m_PrefabSystem;
		private EntityQuery m_PrefabQuery;
		private int m_FrameCounter;
		private bool m_Done;
		private bool m_MissingLogged;

		// index -> milestone prefab, built once before cloning variants
		private readonly Dictionary<int, MilestonePrefab> m_MilestonesByIndex = new();
		// original requirement prefab -> eased clone, so each base prefab is cloned once
		private readonly Dictionary<PrefabBase, PrefabBase> m_EasedRequirements = new();
		private int m_MilestoneLoweredCount;
		private int m_RequirementEasedCount;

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
				// Collect milestones first so unlock requirements can be re-pointed to a
				// lower tier before the cloned buildings are registered.
				// NOTE: TryGetPrefab<T> returns true for any valid PrefabData even when the
				// prefab is not of type T (it does `as T`), so the result must be null-checked.
				for (var i = 0; i < entities.Length; i++)
				{
					if (!m_PrefabSystem.TryGetPrefab<PrefabBase>(entities[i], out var candidate))
						continue;
					if (candidate is not MilestonePrefab milestone)
						continue;
					if (!m_MilestonesByIndex.ContainsKey(milestone.m_Index))
						m_MilestonesByIndex[milestone.m_Index] = milestone;
				}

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

					// Ease unlock conditions on the state-owned variant only: milestone
					// requirements drop one tier, other numeric requirements are halved.
					LowerUnlockRequirements(clone);

					clone.AddOrGetComponent<StateOwnedBuilding>();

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
				$"extractorNotBuilding={extractorNotBuilding}, extractorWithoutUi={extractorWithoutUi}, created={created}, " +
				$"milestonesLowered={m_MilestoneLoweredCount}, requirementsEased={m_RequirementEasedCount}");

			if (created > 0)
			{
				Mod.LogSummary($"Created {created} state-owned building variant(s)");
				GameManager.instance.localizationManager.ReloadActiveLocale();
			}

			return true;
		}

		/// <summary>
		/// Rewrites the cloned building's Unlockable requirements: milestone requirements are
		/// replaced with the previous milestone tier (lowest tier -> requirement removed), and
		/// numeric requirement prefabs are replaced with eased clones whose thresholds are halved.
		/// The original prefabs are never modified.
		/// </summary>
		private void LowerUnlockRequirements(PrefabBase clone)
		{
			if (!clone.TryGet<Unlockable>(out var unlockable))
				return;

			unlockable.m_RequireAll = EaseRequirementArray(unlockable.m_RequireAll);
			unlockable.m_RequireAny = EaseRequirementArray(unlockable.m_RequireAny);
		}

		private PrefabBase[] EaseRequirementArray(PrefabBase[] requirements)
		{
			if (requirements == null || requirements.Length == 0)
				return requirements;

			var result = new List<PrefabBase>(requirements.Length);
			foreach (var requirement in requirements)
			{
				if (requirement == null)
				{
					result.Add(null);
					continue;
				}

				if (requirement is MilestonePrefab milestone)
				{
					// Drop one tier. Lowest tier (no lower milestone exists) removes the requirement.
					if (m_MilestonesByIndex.TryGetValue(milestone.m_Index - 1, out var lowerMilestone))
					{
						result.Add(lowerMilestone);
						m_MilestoneLoweredCount++;
					}
					continue;
				}

				result.Add(EaseNumericRequirement(requirement));
			}
			return result.ToArray();
		}

		/// <summary>
		/// Returns an eased clone of a numeric requirement prefab (thresholds halved), cached
		/// per original prefab. Prefabs without numeric thresholds are returned unchanged.
		/// </summary>
		private PrefabBase EaseNumericRequirement(PrefabBase requirement)
		{
			if (!HasNumericThreshold(requirement))
				return requirement;
			if (m_EasedRequirements.TryGetValue(requirement, out var eased))
				return eased;

			var cloneName = requirement.name + EasedRequirementSuffix;
			var clone = requirement.Clone(cloneName);
			if (clone == null)
			{
				Mod.log.Error($"Could not clone unlock requirement '{requirement.name}'");
				return requirement;
			}

			clone.asset = null;
			clone.Remove<ObsoleteIdentifiers>();
			HalveThresholds(clone);

			if (!m_PrefabSystem.AddPrefab(clone))
			{
				Mod.log.Error($"Failed to register eased unlock requirement '{cloneName}'");
				return requirement;
			}

			m_EasedRequirements[requirement] = clone;
			m_RequirementEasedCount++;
			return clone;
		}

		private static bool HasNumericThreshold(PrefabBase requirement)
		{
			return requirement is CitizenRequirementPrefab ||
			       requirement is ZoneBuiltRequirementPrefab ||
			       requirement is ObjectBuiltRequirementPrefab ||
			       requirement is StrictObjectBuiltRequirementPrefab ||
			       requirement is ProcessingRequirementPrefab ||
			       requirement is TransportRequirementPrefab;
		}

		private static void HalveThresholds(PrefabBase clone)
		{
			switch (clone)
			{
				case CitizenRequirementPrefab citizen:
					citizen.m_MinimumPopulation = Half(citizen.m_MinimumPopulation);
					citizen.m_MinimumHappiness = Half(citizen.m_MinimumHappiness);
					break;
				case ZoneBuiltRequirementPrefab zone:
					zone.m_MinimumSquares = Half(zone.m_MinimumSquares);
					zone.m_MinimumCount = Half(zone.m_MinimumCount);
					zone.m_MinimumLevel = Half(zone.m_MinimumLevel);
					break;
				case ObjectBuiltRequirementPrefab obj:
					obj.m_MinimumCount = Half(obj.m_MinimumCount);
					break;
				case StrictObjectBuiltRequirementPrefab strict:
					strict.m_MinimumCount = Half(strict.m_MinimumCount);
					break;
				case ProcessingRequirementPrefab processing:
					processing.m_MinimumProducedAmount = Half(processing.m_MinimumProducedAmount);
					break;
				case TransportRequirementPrefab transport:
					transport.m_MinimumTransportedPassenger = Half(transport.m_MinimumTransportedPassenger);
					transport.m_MinimumTransportedCargo = Half(transport.m_MinimumTransportedCargo);
					break;
			}
		}

		private static int Half(int value) => value <= 1 ? value : value / 2;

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
