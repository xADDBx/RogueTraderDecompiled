using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence.JsonUtility;
using Kingmaker.Globalmap.Blueprints;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.Globalmap.SystemMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.StateHasher.Hashers;
using Newtonsoft.Json;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Globalmap.Interaction;

[Serializable]
public class BasePointOfInterest : IStarSystemInteraction, IHashable
{
	public enum ExplorationStatus
	{
		NotExplored,
		NeedInteraction,
		Explored
	}

	[JsonProperty]
	public BlueprintPointOfInterest Blueprint;

	[JsonProperty]
	public ExplorationStatus Status { get; set; }

	public BasePointOfInterest(BlueprintPointOfInterest blueprint)
	{
		Blueprint = blueprint;
		Status = ExplorationStatus.NotExplored;
	}

	public BasePointOfInterest(JsonConstructorMark _)
	{
	}

	public void Scan()
	{
		Status = ExplorationStatus.NeedInteraction;
	}

	public void ChangeStatusToInteracted()
	{
		SetInteracted();
	}

	public void SetInteracted()
	{
		if (Status == ExplorationStatus.Explored)
		{
			return;
		}
		Status = ExplorationStatus.Explored;
		if (Game.Instance.CurrentlyLoadedArea is BlueprintStarSystemMap key)
		{
			Dictionary<BlueprintStarSystemMap, List<BlueprintPointOfInterest>> interactedPoints = Game.Instance.Player.StarSystemsState.InteractedPoints;
			if (interactedPoints.TryGetValue(key, out var value))
			{
				value.Add(Blueprint);
			}
			else
			{
				interactedPoints.Add(key, new List<BlueprintPointOfInterest> { Blueprint });
			}
		}
		Blueprint.OnInteractedActions?.Run();
		EventBus.RaiseEvent(delegate(IExplorationHandler h)
		{
			h.HandlePointOfInterestInteracted(this);
		});
	}

	public virtual bool IsVisible()
	{
		return Blueprint?.IsVisible() ?? true;
	}

	public virtual bool IsInteractable()
	{
		return Blueprint?.IsInteractable() ?? true;
	}

	public virtual void Interact(MechanicEntity entity)
	{
	}

	[CanBeNull]
	public static BasePointOfInterest FindInLoadedState(BlueprintPointOfInterest blueprint)
	{
		if (blueprint == null)
		{
			return null;
		}
		foreach (StarSystemObjectEntity starSystemObject in Game.Instance.State.StarSystemObjects)
		{
			BasePointOfInterest basePointOfInterest = starSystemObject.PointOfInterests.FirstOrDefault((BasePointOfInterest p) => p.Blueprint == blueprint);
			if (basePointOfInterest != null)
			{
				return basePointOfInterest;
			}
		}
		foreach (ProcessionalMapObjectEntity processionalMapObject in Game.Instance.State.ProcessionalMapObjects)
		{
			BasePointOfInterest basePointOfInterest2 = processionalMapObject.PointOfInterests.FirstOrDefault((BasePointOfInterest p) => p.Blueprint == blueprint);
			if (basePointOfInterest2 != null)
			{
				return basePointOfInterest2;
			}
		}
		return null;
	}

	public static BasePointOfInterest CreatePointOfInterest(BlueprintPointOfInterest blueprint)
	{
		if (!(blueprint is BlueprintPointOfInterestActions blueprint2))
		{
			if (!(blueprint is BlueprintPointOfInterestBookEvent blueprint3))
			{
				if (!(blueprint is BlueprintPointOfInterestCargo blueprint4))
				{
					if (!(blueprint is BlueprintPointOfInterestColonyTrait blueprint5))
					{
						if (!(blueprint is BlueprintPointOfInterestExpedition blueprint6))
						{
							if (!(blueprint is BlueprintPointOfInterestGroundOperation blueprint7))
							{
								if (!(blueprint is BlueprintPointOfInterestLoot blueprint8))
								{
									if (!(blueprint is BlueprintPointOfInterestResources blueprint9))
									{
										if (blueprint is BlueprintPointOfInterestStatCheckLoot blueprint10)
										{
											return new PointOfInterestStatCheckLoot(blueprint10);
										}
										return new BasePointOfInterest(blueprint);
									}
									return new PointOfInterestResources(blueprint9);
								}
								return new PointOfInterestLoot(blueprint8);
							}
							return new PointOfInterestGroundOperation(blueprint7);
						}
						return new PointOfInterestExpedition(blueprint6);
					}
					return new PointOfInterestColonyTrait(blueprint5);
				}
				return new PointOfInterestCargo(blueprint4);
			}
			return new PointOfInterestBookEvent(blueprint3);
		}
		return new PointOfInterestActions(blueprint2);
	}

	public virtual Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(Blueprint);
		result.Append(ref val);
		ExplorationStatus val2 = Status;
		result.Append(ref val2);
		return result;
	}
}
