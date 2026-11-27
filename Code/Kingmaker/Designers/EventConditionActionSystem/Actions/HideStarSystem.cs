using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.Controllers.GlobalMap;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Persistence.Versioning;
using Kingmaker.Globalmap.Blueprints.SectorMap;
using Kingmaker.Globalmap.SectorMap;
using Owlcat.QA.Validation;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[PlayerUpgraderAllowed(true)]
[TypeId("302f66d37136d2842847c8d08b4db096")]
[KDB("Убирает систему с карты сектора вместе со всеми путями к ней, включая проложенные навигатором. Необратимо: UnhideStarSystem вернёт систему уже без путей. Срабатывает только на карте сектора. Не срабатывает во время скана и во время варп-прыжка из этой системы или в неё. Если корабль стоит в этой системе, он переносится в систему по умолчанию.")]
public class HideStarSystem : GameAction
{
	[SerializeField]
	[ValidateNotNull]
	private BlueprintSectorMapPointStarSystem.Reference _sectorMapPoint;

	private BlueprintSectorMapPointStarSystem SectorMapPoint => _sectorMapPoint?.Get();

	public override string GetCaption()
	{
		return "Hide " + SectorMapPoint?.name;
	}

	protected override void RunAction()
	{
		BlueprintSectorMapPointStarSystem blueprint = SectorMapPoint;
		if (blueprint == null)
		{
			PFLog.Default.Error("HideStarSystem: the star system is not set");
			return;
		}
		SectorMapObjectEntity sectorMapObjectEntity = Game.Instance.State.SectorMapObjects.All.FirstOrDefault((SectorMapObjectEntity obj) => obj.Blueprint == blueprint);
		if (sectorMapObjectEntity == null)
		{
			PFLog.Default.Error("HideStarSystem: " + blueprint.name + " is not on the loaded map, the action works on the sector map only");
			return;
		}
		SectorMapController sectorMapController = Game.Instance.SectorMapController;
		if (sectorMapController.IsScanning)
		{
			PFLog.Default.Error("HideStarSystem: cannot hide " + blueprint.name + " during a scan");
			return;
		}
		WarpTravelState warpTravelState = Game.Instance.Player.WarpTravelState;
		if (warpTravelState.IsInWarpTravel && (warpTravelState.TravelStart == blueprint || warpTravelState.TravelDestination == blueprint))
		{
			PFLog.Default.Error("HideStarSystem: cannot hide " + blueprint.name + " during a warp travel from or to it");
		}
		else
		{
			if (sectorMapController.CurrentStarSystem == sectorMapObjectEntity && !TryMoveShipToDefaultSystem(sectorMapController, sectorMapObjectEntity))
			{
				return;
			}
			CancelArrival(sectorMapObjectEntity);
			sectorMapObjectEntity.IsHidden = true;
			sectorMapObjectEntity.IsInGame = false;
			IEnumerable<SectorMapPassageEntity> second = Game.Instance.EntitySpawner.CreationQueue.Select((EntitySpawnController.SpawnEntry entry) => entry.Entity).OfType<SectorMapPassageEntity>();
			foreach (SectorMapPassageEntity item in Game.Instance.State.Entities.All.OfType<SectorMapPassageEntity>().Concat(second))
			{
				if (LeadsTo(item, sectorMapObjectEntity))
				{
					item.CurrentExploreStatus = SectorMapPassageEntity.ExploreStatus.UnExplored;
					item.SectorMapScanFrom = null;
					item.IsInGame = false;
				}
			}
			sectorMapController.RecalculatePassages();
			sectorMapObjectEntity.View.SetPlanetVisualState();
			foreach (SectorMapObjectEntity sectorMapObject in Game.Instance.State.SectorMapObjects)
			{
				sectorMapObject.View.SetPlanetVisualState();
			}
		}
	}

	private static bool TryMoveShipToDefaultSystem(SectorMapController controller, SectorMapObjectEntity from)
	{
		BlueprintSectorMapPoint defaultBlueprint = BlueprintRoot.Instance.SectorMapArea.DefaultStarSystem?.Get();
		SectorMapObjectEntity sectorMapObjectEntity = Game.Instance.State.SectorMapObjects.FirstOrDefault((SectorMapObjectEntity obj) => obj.Blueprint == defaultBlueprint);
		if (sectorMapObjectEntity == null || sectorMapObjectEntity == from)
		{
			PFLog.Default.Error("HideStarSystem: the ship stands in " + from.Blueprint.name + " and the default system is unavailable to move it to");
			return false;
		}
		sectorMapObjectEntity.Explore();
		controller.UpdateCurrentStarSystem(sectorMapObjectEntity);
		if (controller.VisualParameters != null)
		{
			Transform playerShip = controller.VisualParameters.PlayerShip;
			playerShip.position = new Vector3(sectorMapObjectEntity.Position.x, playerShip.position.y, sectorMapObjectEntity.Position.z);
		}
		return true;
	}

	private static void CancelArrival(SectorMapObjectEntity system)
	{
		Player player = Game.Instance.Player;
		if (player.WarpTravelState.TravelDestination == system.Blueprint)
		{
			player.WarpTravelState.IsArrivalBookEventPending = false;
			player.StarSystemsState.StarSystemsToVisit.Remove(system.StarSystemArea);
		}
	}

	private static bool LeadsTo(SectorMapPassageEntity passage, SectorMapObjectEntity system)
	{
		if (passage.StarSystem1Blueprint == system.Blueprint || passage.StarSystem2Blueprint == system.Blueprint)
		{
			return true;
		}
		SectorMapPassageView view = passage.View;
		if (view != null)
		{
			if (!(view.StarSystem1 == system.View))
			{
				return view.StarSystem2 == system.View;
			}
			return true;
		}
		return false;
	}
}
