using Game.Areas;
using Game.Prefabs;
using Unity.Entities;
using Unity.Mathematics;

namespace WesternDevelopment
{
	/// <summary>
	/// One-time price of taking an asset into state ownership — both when the player places a
	/// state-owned variant and when an already built building is converted.
	///
	/// Footprint alone priced a skyscraper (small lot, tall tower) below a low warehouse with a
	/// big lot, so height is charged too — but only the part above <see cref="BaseFloors"/>,
	/// so ordinary low and mid-rise buildings keep the plain footprint price:
	///
	/// <list type="bullet">
	/// <item>footprint = lot cells × <see cref="SignatureCostPerCell"/> (industry: production space × <see cref="IndustryCostPerSpace"/>)</item>
	/// <item>tower premium = footprint units × (height / 8 m − <see cref="BaseFloors"/>) × <see cref="SignatureCostPerExtraFloor"/>, floored at zero</item>
	/// <item>plus <see cref="OriginalCostPercent"/>% of the original prefab construction cost</item>
	/// <item>area: <see cref="AreaBaseCost"/>, ×1.5 for oil/ore (finite natural resources)</item>
	/// </list>
	///
	/// Results are rounded to whole thousands and clamped into a band per category, so no single
	/// prefab produces an absurd price. <see cref="Quote.Breakdown"/> carries the same terms as
	/// text for the info panel and the log, so the number is explainable in game.
	/// </summary>
	internal static class StateOwnedPricing
	{
			/// <summary>Height of one floor, in metres (one lot cell is 8 m × 8 m).</summary>
		public const float FloorHeight = 8f;

		/// <summary>
		/// Floors included in the plain footprint price. Height is only charged above this, so
		/// low and mid-rise buildings do not get more expensive than they were before.
		/// </summary>
		public const float BaseFloors = 3f;

		/// <summary>Landmarks are priced per lot cell (covers up to <see cref="BaseFloors"/> floors).</summary>
		public const int SignatureCostPerCell = 3000;

		/// <summary>Industry is priced per unit of production space (cell × space multiplier).</summary>
		public const int IndustryCostPerSpace = 2200;

		/// <summary>Extra charge per lot cell for each floor above <see cref="BaseFloors"/>.</summary>
		public const int SignatureCostPerExtraFloor = 1500;

		/// <summary>Extra charge per production space unit for each floor above the base.</summary>
		public const int IndustryCostPerExtraFloor = 1100;

		/// <summary>Tallest structure counted, so a broken bounds value cannot skew the price.</summary>
		public const float MaxExtraFloors = 57f;

		/// <summary>Share of the prefab's own construction cost added on top.</summary>
		public const int OriginalCostPercent = 25;

		/// <summary>Base price of a specialised-industry area.</summary>
		public const int AreaBaseCost = 50000;

		/// <summary>Oil and ore are finite, so their areas cost more.</summary>
		public const int AreaScarceResourcePercent = 150;

		public const int MinBuildingCost = 10000;
		public const int MaxBuildingCost = 1000000;
		public const int MinAreaCost = 25000;
		public const int MaxAreaCost = 250000;

		/// <summary>
		/// Temporary global discount applied to every quote before the band clamp. Tune this one
		/// number to rebalance the whole mod instead of editing each rate.
		/// </summary>
		public const float PriceScale = 0.5f;

		/// <summary>Used when the prefab cannot be inspected at all.</summary>
		public const int FallbackCost = 50000;

		/// <summary>Applies <see cref="PriceScale"/> to a raw price.</summary>
		private static long Scale(long value) => (long)math.round(value * PriceScale);

		/// <summary>Price plus the human readable derivation of it.</summary>
		public readonly struct Quote
		{
			public readonly int Cost;
			public readonly string Breakdown;

			/// <summary>
			/// Money added by the prefab's own construction cost. Zero for most vanilla assets:
			/// signature buildings are built by companies and carry no player-facing cost, so
			/// their price comes from the footprint formula alone.
			/// </summary>
			public readonly int OriginalCostTerm;

			public Quote(int cost, string breakdown, int originalCostTerm = 0)
			{
				Cost = cost;
				Breakdown = breakdown;
				OriginalCostTerm = originalCostTerm;
			}
		}

		/// <summary>Price for any prefab we can make state-owned (building or area).</summary>
		public static Quote ForPrefab(
			EntityManager entityManager, PrefabSystem prefabSystem, Entity prefabEntity)
		{
			if (prefabEntity == Entity.Null ||
			    !prefabSystem.TryGetPrefab<PrefabBase>(prefabEntity, out var prefab) || prefab == null)
				return new Quote((int)Scale(FallbackCost),
					ModLocalization.T("WesternDevelopment.PRICE[Fallback]"));

			if (prefab is AreaPrefab)
				return ForArea(prefab, prefabEntity);

			return ForBuilding(entityManager, prefabEntity, prefab);
		}

		/// <summary>Price for a placed building (used by the convert section).</summary>
		public static Quote ForBuilding(
			EntityManager entityManager, PrefabSystem prefabSystem, Entity building)
		{
			if (!entityManager.HasComponent<PrefabRef>(building))
				return new Quote((int)Scale(FallbackCost),
					ModLocalization.T("WesternDevelopment.PRICE[Fallback]"));
			return ForPrefab(entityManager, prefabSystem,
				entityManager.GetComponentData<PrefabRef>(building).m_Prefab);
		}

		private static Quote ForBuilding(EntityManager entityManager, Entity prefabEntity, PrefabBase prefab)
		{
			var lotCells = LotCells(entityManager, prefabEntity);
			var height = Height(entityManager, prefabEntity);
			var originalCost = OriginalCost(entityManager, prefabEntity);
			var isSignature = prefab.TryGet<SignatureBuilding>(out _);

			// Only the height above the base floors is charged, so ordinary low and mid-rise
			// buildings keep the plain footprint price and the surcharge targets towers.
			var extraFloors = math.clamp(height / FloorHeight - BaseFloors, 0f, MaxExtraFloors);

			// Industrial output scales with production space, not just with the footprint:
			// BuildingPropertyData.m_SpaceMultiplier is the game's own "output per cell".
			var multiplier = SpaceMultiplier(entityManager, prefabEntity);
			var space = isSignature ? lotCells : math.max(1, (int)math.round(lotCells * multiplier));
			var baseRate = isSignature ? SignatureCostPerCell : IndustryCostPerSpace;
			var extraRate = isSignature ? SignatureCostPerExtraFloor : IndustryCostPerExtraFloor;

			var footprint = (long)space * baseRate;
			var towerPremium = (long)math.round(space * extraFloors * extraRate);
			var raw = Scale(footprint + towerPremium + (long)originalCost * OriginalCostPercent / 100);
			var cost = Clamp(RoundToThousand(raw), MinBuildingCost, MaxBuildingCost);

			var breakdown = isSignature
				? ModLocalization.T("WesternDevelopment.PRICE[Signature]",
					("CELLS", space), ("RATE", baseRate.ToString("N0")), ("HEIGHT", height.ToString("0")))
				: ModLocalization.T("WesternDevelopment.PRICE[Industry]",
					("CELLS", space), ("RATE", baseRate.ToString("N0")),
					("MULT", multiplier.ToString("0.##")), ("HEIGHT", height.ToString("0")));
			if (extraFloors > 0f)
				breakdown += ModLocalization.T("WesternDevelopment.PRICE[ExtraFloors]",
					("FLOORS", extraFloors.ToString("0.#")), ("RATE", extraRate.ToString("N0")));
			if (originalCost > 0)
				breakdown += ModLocalization.T("WesternDevelopment.PRICE[OriginalCost]",
					("COST", originalCost.ToString("N0")), ("PERCENT", OriginalCostPercent));
			breakdown += ModLocalization.T("WesternDevelopment.PRICE[Scale]",
				("SCALE", PriceScale.ToString("0.##")));
			if (raw < MinBuildingCost)
				breakdown += ModLocalization.T("WesternDevelopment.PRICE[ClampMin]",
					("MIN", MinBuildingCost.ToString("N0")));
			else if (raw > MaxBuildingCost)
				breakdown += ModLocalization.T("WesternDevelopment.PRICE[ClampMax]",
					("MAX", MaxBuildingCost.ToString("N0")));
			return new Quote(cost, breakdown, (int)((long)originalCost * OriginalCostPercent / 100));
		}

		private static Quote ForArea(PrefabBase prefab, Entity prefabEntity)
		{
			var feature = prefab.TryGet<ExtractorArea>(out var area) ? area.m_MapFeature : MapFeature.None;
			var scarce = feature == MapFeature.Oil || feature == MapFeature.Ore;
			var percent = scarce ? AreaScarceResourcePercent : 100;
			var cost = Clamp(RoundToThousand(Scale((long)AreaBaseCost * percent / 100)), MinAreaCost, MaxAreaCost);
			var breakdown = scarce
				? ModLocalization.T("WesternDevelopment.PRICE[AreaScarce]",
					("BASE", AreaBaseCost.ToString("N0")),
					("PERCENT", AreaScarceResourcePercent),
					("SCALE", PriceScale.ToString("0.##")))
				: ModLocalization.T("WesternDevelopment.PRICE[AreaRenewable]",
					("BASE", AreaBaseCost.ToString("N0")),
					("SCALE", PriceScale.ToString("0.##")));
			return new Quote(cost, breakdown);
		}

		private static int LotCells(EntityManager entityManager, Entity prefabEntity)
		{
			if (!entityManager.HasComponent<BuildingData>(prefabEntity))
				return 1;
			var size = entityManager.GetComponentData<BuildingData>(prefabEntity).m_LotSize;
			return math.max(1, size.x) * math.max(1, size.y);
		}

		/// <summary>Prefab height in metres (geometry bounds), 0 when the prefab has none.</summary>
		private static float Height(EntityManager entityManager, Entity prefabEntity)
		{
			if (!entityManager.HasComponent<ObjectGeometryData>(prefabEntity))
				return 0f;
			return entityManager.GetComponentData<ObjectGeometryData>(prefabEntity).m_Size.y;
		}

		private static uint OriginalCost(EntityManager entityManager, Entity prefabEntity)
		{
			if (!entityManager.HasComponent<PlaceableObjectData>(prefabEntity))
				return 0u;
			return entityManager.GetComponentData<PlaceableObjectData>(prefabEntity).m_ConstructionCost;
		}

		private static float SpaceMultiplier(EntityManager entityManager, Entity prefabEntity)
		{
			if (!entityManager.HasComponent<BuildingPropertyData>(prefabEntity))
				return 1f;
			var value = entityManager.GetComponentData<BuildingPropertyData>(prefabEntity).m_SpaceMultiplier;
			return value > 0.01f ? value : 1f;
		}

		private static long RoundToThousand(long value) => (value + 500) / 1000 * 1000;

		private static int Clamp(long value, int min, int max) =>
			value < min ? min : (value > max ? max : (int)value);
	}
}
