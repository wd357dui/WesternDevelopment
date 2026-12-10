using System;
using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Game.Prefabs;
using Unity.Entities;

namespace WesternDevelopment
{
	/// <summary>
	/// Marks a prefab as the state-owned variant of a signature building. The marker itself
	/// carries no data; the live payout state lives in <see cref="WesternDevelopmentBuildingState"/>.
	/// </summary>
	[ComponentMenu("Buildings/", new Type[] { typeof(BuildingPrefab) })]
	public class StateOwnedBuilding : ComponentBase
	{
		public override void GetPrefabComponents(HashSet<ComponentType> components)
		{
			components.Add(ComponentType.ReadWrite<StateOwnedBuildingData>());
		}

		public override void GetArchetypeComponents(HashSet<ComponentType> components)
		{
			components.Add(ComponentType.ReadWrite<StateOwnedBuildingData>());
		}
	}

	/// <summary>
	/// Marker component on state-owned building instances. It carries no data of its own; the
	/// live payout state lives in <see cref="WesternDevelopmentBuildingState"/>, which the
	/// dividend system creates on first settlement.
	///
	/// It implements <see cref="IEmptySerializable"/> (not <c>ISerializable</c>): a serializer with
	/// nothing to write must be declared empty, otherwise saving a city throws
	/// <c>ComponentSerializerException("Nothing serialized for component null")</c>.
	/// </summary>
	public struct StateOwnedBuildingData : IComponentData, IEmptySerializable
	{
	}
}
