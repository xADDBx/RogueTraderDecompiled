using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Persistence.Versioning;
using Kingmaker.Globalmap.Blueprints.SectorMap;
using Kingmaker.Globalmap.SectorMap;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[PlayerUpgraderAllowed(false)]
[TypeId("57b8fde234a9bc148b87c384af2a8d1e")]
[KDB("Закрывает текущий варп-прыжок. Положение корабля на карте сектора не меняется. Букивент системы назначения и события конца прыжка после этого не сработают. Если указана система, закрывает только прыжок в неё.")]
public class FinishWarpTravel : GameAction
{
	[SerializeField]
	private BlueprintSectorMapPointStarSystem.Reference _destination;

	private BlueprintSectorMapPointStarSystem Destination => _destination?.Get();

	public override string GetCaption()
	{
		if (Destination == null)
		{
			return "Finish warp travel";
		}
		return "Finish warp travel to " + Destination.name;
	}

	protected override void RunAction()
	{
		WarpTravelState warpTravelState = Game.Instance.Player.WarpTravelState;
		if (warpTravelState.IsInWarpTravel)
		{
			BlueprintSectorMapPointStarSystem destination = Destination;
			if (destination == null || warpTravelState.TravelDestination == destination)
			{
				warpTravelState.IsInWarpTravel = false;
				warpTravelState.IsArrivalPending = false;
				warpTravelState.IsArrivalBookEventPending = false;
				warpTravelState.TriggeredEtude = null;
				warpTravelState.TriggeredEtudeInMiddleOfJump.Clear();
			}
		}
	}
}
