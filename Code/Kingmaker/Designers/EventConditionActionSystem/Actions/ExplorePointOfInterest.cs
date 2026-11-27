using System.Collections.Generic;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Persistence.Versioning;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.Globalmap.Interaction;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[PlayerUpgraderAllowed(false)]
[TypeId("6e6e1011c5853b14f821d03cd8ee565d")]
public class ExplorePointOfInterest : GameAction
{
	public BlueprintPointOfInterestReference PointOfInterest;

	public override string GetCaption()
	{
		return "Set unique point of interest status to explored";
	}

	protected override void RunAction()
	{
		BasePointOfInterest basePointOfInterest = BasePointOfInterest.FindInLoadedState(PointOfInterest?.Get());
		if (basePointOfInterest != null)
		{
			basePointOfInterest.SetInteracted();
			return;
		}
		List<BlueprintPointOfInterest> pointsExploredOutsideSystemMap = Game.Instance.Player.StarSystemsState.PointsExploredOutsideSystemMap;
		if (PointOfInterest != null && !pointsExploredOutsideSystemMap.Contains(PointOfInterest.Get()))
		{
			pointsExploredOutsideSystemMap.Add(PointOfInterest.Get());
		}
	}
}
