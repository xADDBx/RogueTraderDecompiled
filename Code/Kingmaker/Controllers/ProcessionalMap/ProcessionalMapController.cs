using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Designers.EventConditionActionSystem.ContextData;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameCommands;
using Kingmaker.GameModes;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.Interaction;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using UnityEngine;

namespace Kingmaker.Controllers.ProcessionalMap;

public class ProcessionalMapController : IControllerEnable, IController, IControllerDisable, IProcessionalMapModel, IAreaHandler, ISubscriber
{
	private readonly List<ProcessionalMapObjectEntity> m_MapObjects = new List<ProcessionalMapObjectEntity>();

	private readonly List<ProcessionalMapRouteEntity> m_Routes = new List<ProcessionalMapRouteEntity>();

	private readonly Dictionary<ProcessionalMapObjectEntity, List<ProcessionalMapRouteEntity>> m_RoutesByMapObject = new Dictionary<ProcessionalMapObjectEntity, List<ProcessionalMapRouteEntity>>();

	private ProcessionalMapShipMover m_Mover;

	private bool m_AlsoRevealRouteNeighbours;

	private ProcessionalMapObjectEntity m_CurrentMapObject;

	private bool m_IsAutosavingBeforeTravel;

	private static ProcessionalMapState State => Game.Instance.Player.ProcessionalMapState;

	public ProcessionalMapObjectEntity CurrentMapObject
	{
		get
		{
			return m_CurrentMapObject;
		}
		private set
		{
			m_CurrentMapObject = value;
			State.CurrentMapObject = value;
		}
	}

	public ProcessionalMapObjectEntity SavedCurrentMapObject => State.CurrentMapObject.Entity;

	public IReadOnlyList<ProcessionalMapObjectEntity> MapObjects => m_MapObjects;

	public ProcessionalMapShipMover Mover => m_Mover;

	public bool IsTravelling
	{
		get
		{
			if (!m_IsAutosavingBeforeTravel)
			{
				return Game.Instance.ProcessionalMapTravelController.IsTravelling;
			}
			return true;
		}
	}

	IProcessionalMapNodeModel IProcessionalMapModel.CurrentNode
	{
		get
		{
			ProcessionalMapObjectEntity processionalMapObjectEntity = m_CurrentMapObject ?? State.CurrentMapObject.Entity;
			if (!(processionalMapObjectEntity?.View != null))
			{
				return null;
			}
			return processionalMapObjectEntity;
		}
	}

	IReadOnlyList<IProcessionalMapNodeModel> IProcessionalMapModel.Neighbours
	{
		get
		{
			ProcessionalMapObjectEntity currentMapObject = CurrentMapObject;
			if (currentMapObject == null)
			{
				return Array.Empty<IProcessionalMapNodeModel>();
			}
			List<IProcessionalMapNodeModel> list = new List<IProcessionalMapNodeModel>();
			foreach (ProcessionalMapRouteEntity item in RoutesFrom(currentMapObject))
			{
				if (!item.IsLocked)
				{
					ProcessionalMapObjectEntity processionalMapObjectEntity = OtherEnd(item, currentMapObject);
					if (processionalMapObjectEntity != null && processionalMapObjectEntity.IsVisibleOnMap)
					{
						list.Add(processionalMapObjectEntity);
					}
				}
			}
			return list;
		}
	}

	Vector3? IProcessionalMapModel.ShipPosition
	{
		get
		{
			ProcessionalMapShipMover mover = m_Mover;
			if (mover != null)
			{
				return mover.Target.position;
			}
			return ((IProcessionalMapModel)this).CurrentNode?.Position;
		}
	}

	public void OnEnable()
	{
		if (!(Game.Instance.CurrentMode != GameModeType.ProcessionalMap))
		{
			CollectGraph();
			ApplyPointsExploredOutsideMap();
			RestoreCurrentMapObject();
			TryApplyPendingMove();
		}
	}

	public void OnDisable()
	{
		m_MapObjects.Clear();
		m_Routes.Clear();
		m_RoutesByMapObject.Clear();
		m_Mover = null;
		m_AlsoRevealRouteNeighbours = false;
		m_CurrentMapObject = null;
		m_IsAutosavingBeforeTravel = false;
	}

	public void OnAreaDidLoad()
	{
		MarkAreaAsPreviousVisited();
	}

	public void OnAreaBeginUnloading()
	{
	}

	private static void MarkAreaAsPreviousVisited()
	{
		if (Game.Instance.CurrentlyLoadedArea is BlueprintProcessionalMap)
		{
			Player player = Game.Instance.Player;
			player.PreviousVisitedArea = Game.Instance.CurrentlyLoadedArea;
			player.LastPositionOnPreviousVisitedArea = null;
		}
	}

	private void CollectGraph()
	{
		m_MapObjects.Clear();
		m_Routes.Clear();
		m_RoutesByMapObject.Clear();
		foreach (ProcessionalMapObjectEntity processionalMapObject in Game.Instance.State.ProcessionalMapObjects)
		{
			m_MapObjects.Add(processionalMapObject);
		}
		m_Routes.AddRange(Game.Instance.State.Entities.OfType<ProcessionalMapRouteEntity>());
		foreach (ProcessionalMapRouteEntity route in m_Routes)
		{
			ProcessionalMapRouteView view = route.View;
			if (view == null || !view.IsValid)
			{
				Debug.LogWarning("[ProcessionalMapController] Route '" + RouteName(route) + "' has no valid endpoints and is ignored.", view);
				continue;
			}
			ProcessionalMapObjectEntity data = view.NodeA.Data;
			ProcessionalMapObjectEntity data2 = view.NodeB.Data;
			if (data == null || data2 == null)
			{
				Debug.LogWarning("[ProcessionalMapController] Route '" + view.name + "' has an endpoint without an entity attached and is ignored.", view);
				continue;
			}
			Register(data, route);
			Register(data2, route);
		}
		foreach (ProcessionalMapObjectEntity mapObject in m_MapObjects)
		{
			ProcessionalMapObject view2 = mapObject.View;
			if (view2 != null)
			{
				view2.RevealedBy.Clear();
			}
		}
		foreach (ProcessionalMapObjectEntity mapObject2 in m_MapObjects)
		{
			ProcessionalMapObject view3 = mapObject2.View;
			if (view3 == null)
			{
				continue;
			}
			foreach (ProcessionalMapObject revealsNode in view3.RevealsNodes)
			{
				if (revealsNode != null && revealsNode != view3)
				{
					revealsNode.RevealedBy.Add(view3);
				}
			}
		}
		m_Mover = UnityEngine.Object.FindFirstObjectByType<ProcessionalMapShipMover>();
		m_AlsoRevealRouteNeighbours = (Game.Instance.CurrentlyLoadedArea as BlueprintProcessionalMap)?.AlsoRevealRouteNeighbours ?? false;
	}

	private void Register(ProcessionalMapObjectEntity mapObject, ProcessionalMapRouteEntity route)
	{
		if (!m_RoutesByMapObject.TryGetValue(mapObject, out var value))
		{
			value = new List<ProcessionalMapRouteEntity>();
			m_RoutesByMapObject[mapObject] = value;
		}
		value.Add(route);
	}

	public IReadOnlyList<ProcessionalMapRouteEntity> RoutesFrom(ProcessionalMapObjectEntity mapObject)
	{
		if (mapObject == null || !m_RoutesByMapObject.TryGetValue(mapObject, out var value))
		{
			return Array.Empty<ProcessionalMapRouteEntity>();
		}
		return value;
	}

	public ProcessionalMapRouteEntity FindRoute(ProcessionalMapObjectEntity from, ProcessionalMapObjectEntity to)
	{
		foreach (ProcessionalMapRouteEntity item in RoutesFrom(from))
		{
			if (!item.IsLocked && OtherEnd(item, from) == to)
			{
				return item;
			}
		}
		return null;
	}

	public bool CanTravelTo(ProcessionalMapObjectEntity mapObject)
	{
		if (!IsTravelling && !ProcessionalMapRouteLine.IsAnyDrawing && mapObject != null && mapObject != CurrentMapObject && mapObject.IsVisibleOnMap)
		{
			return FindRoute(CurrentMapObject, mapObject) != null;
		}
		return false;
	}

	private static ProcessionalMapObjectEntity OtherEnd(ProcessionalMapRouteEntity route, ProcessionalMapObjectEntity from)
	{
		return route?.View?.Other(from?.View)?.Data;
	}

	private static string RouteName(ProcessionalMapRouteEntity route)
	{
		object obj;
		if (!(route?.View != null))
		{
			obj = route?.UniqueId;
			if (obj == null)
			{
				return "<null>";
			}
		}
		else
		{
			obj = route.View.name;
		}
		return (string)obj;
	}

	private static string MapObjectName(ProcessionalMapObjectEntity mapObject)
	{
		object obj;
		if (!(mapObject?.View != null))
		{
			obj = mapObject?.UniqueId;
			if (obj == null)
			{
				return "<null>";
			}
		}
		else
		{
			obj = mapObject.View.name;
		}
		return (string)obj;
	}

	public IEnumerable<ProcessionalMapObjectInteraction> GetAvailableInteractions(ProcessionalMapObjectEntity mapObject)
	{
		if (mapObject == null || mapObject != CurrentMapObject || IsTravelling)
		{
			yield break;
		}
		List<ProcessionalMapObjectInteraction> list = mapObject.Blueprint?.Interactions;
		if (list == null)
		{
			yield break;
		}
		foreach (ProcessionalMapObjectInteraction item in list)
		{
			if (mapObject.IsInteractionAvailable(item))
			{
				yield return item;
			}
		}
	}

	public void RunInteraction(ProcessionalMapObjectEntity mapObject, ProcessionalMapObjectInteraction interaction)
	{
		if (interaction == null || mapObject == null || mapObject != CurrentMapObject || IsTravelling || !mapObject.IsInteractionAvailable(interaction) || !mapObject.IsInteractionInteractable(interaction))
		{
			return;
		}
		ActionsHolder actionsHolder = interaction.Actions?.Get();
		if (actionsHolder == null || !actionsHolder.HasActions)
		{
			return;
		}
		using (ContextData<MechanicEntityData>.Request().Setup(mapObject))
		{
			actionsHolder.Run();
		}
	}

	public void ScanMapObject(ProcessionalMapObjectEntity mapObject)
	{
		if (mapObject != null && mapObject == CurrentMapObject && !IsTravelling && !mapObject.IsScanned && HasAvailableScanInteraction(mapObject))
		{
			mapObject.Scan();
			mapObject.PlayBarkBanter();
			RunScanActions(mapObject);
			EventBus.RaiseEvent(mapObject, delegate(IProcessionalMapScanHandler h)
			{
				h.HandleProcessionalMapObjectScanned();
			});
		}
	}

	private static bool HasAvailableScanInteraction(ProcessionalMapObjectEntity mapObject)
	{
		List<ProcessionalMapObjectInteraction> list = mapObject.Blueprint?.Interactions;
		if (list == null)
		{
			return false;
		}
		foreach (ProcessionalMapObjectInteraction item in list)
		{
			if (item != null && item.Type == ProcessionalMapInteractionType.Scan && mapObject.IsInteractionAvailable(item) && mapObject.IsInteractionInteractable(item))
			{
				return true;
			}
		}
		return false;
	}

	private static void RunScanActions(ProcessionalMapObjectEntity mapObject)
	{
		List<ProcessionalMapObjectInteraction> list = mapObject.Blueprint?.Interactions;
		if (list == null)
		{
			return;
		}
		foreach (ProcessionalMapObjectInteraction item in list)
		{
			if (item == null || item.Type != ProcessionalMapInteractionType.Scan)
			{
				continue;
			}
			ActionsHolder actionsHolder = item.Actions?.Get();
			if (actionsHolder != null && actionsHolder.HasActions)
			{
				using (ContextData<MechanicEntityData>.Request().Setup(mapObject))
				{
					actionsHolder.Run();
				}
			}
		}
	}

	public void InteractWithPointOfInterest(ProcessionalMapObjectEntity mapObject, BlueprintPointOfInterest pointBlueprint)
	{
		if (mapObject == null || mapObject != CurrentMapObject || IsTravelling || !mapObject.IsScanned)
		{
			return;
		}
		BasePointOfInterest basePointOfInterest = mapObject.PointOfInterests.FirstOrDefault((BasePointOfInterest p) => p.Blueprint == pointBlueprint);
		if (basePointOfInterest == null)
		{
			return;
		}
		using (ContextData<MechanicEntityData>.Request().Setup(mapObject))
		{
			basePointOfInterest.Interact(mapObject);
		}
	}

	private void ApplyPointsExploredOutsideMap()
	{
		List<BlueprintPointOfInterest> pointsExploredOutsideSystemMap = Game.Instance.Player.StarSystemsState.PointsExploredOutsideSystemMap;
		if (pointsExploredOutsideSystemMap.Count < 1)
		{
			return;
		}
		foreach (BlueprintPointOfInterest exploredPoint in pointsExploredOutsideSystemMap.ToList())
		{
			foreach (ProcessionalMapObjectEntity mapObject in m_MapObjects)
			{
				BasePointOfInterest basePointOfInterest = mapObject.PointOfInterests.FirstOrDefault((BasePointOfInterest p) => p.Blueprint == exploredPoint);
				if (basePointOfInterest != null)
				{
					basePointOfInterest.SetInteracted();
					pointsExploredOutsideSystemMap.Remove(exploredPoint);
					break;
				}
			}
		}
	}

	bool IProcessionalMapModel.CanTravelTo(IProcessionalMapNodeModel node)
	{
		if (node is ProcessionalMapObjectEntity mapObject)
		{
			return CanTravelTo(mapObject);
		}
		return false;
	}

	void IProcessionalMapModel.TravelTo(IProcessionalMapNodeModel node)
	{
		if (node is ProcessionalMapObjectEntity processionalMapObjectEntity && CanTravelTo(processionalMapObjectEntity))
		{
			Game.Instance.GameCommandQueue.TravelToProcessionalMapObject(processionalMapObjectEntity);
		}
	}

	void IProcessionalMapModel.RunInteraction(IProcessionalMapInteractionModel interaction)
	{
		RunInteraction(CurrentMapObject, interaction as ProcessionalMapObjectInteraction);
	}

	void IProcessionalMapModel.SetConsoleFocus(IProcessionalMapNodeModel node, bool focused)
	{
		if (node is ProcessionalMapObjectEntity processionalMapObjectEntity)
		{
			processionalMapObjectEntity.SetConsoleFocusState(focused);
		}
	}

	private ProcessionalMapObjectEntity FindStartMapObject()
	{
		BlueprintProcessionalMapObject blueprintProcessionalMapObject = (Game.Instance.CurrentlyLoadedArea as BlueprintProcessionalMap)?.StartMapObject;
		if (blueprintProcessionalMapObject == null)
		{
			Debug.LogWarning("[ProcessionalMapController] The map blueprint has no StartMapObject set.");
			return null;
		}
		ProcessionalMapObjectEntity processionalMapObjectEntity = null;
		foreach (ProcessionalMapObjectEntity mapObject in m_MapObjects)
		{
			if (mapObject.Blueprint == blueprintProcessionalMapObject)
			{
				if (processionalMapObjectEntity != null)
				{
					Debug.LogWarning("[ProcessionalMapController] Several map objects share the start blueprint '" + blueprintProcessionalMapObject.name + "' — using '" + MapObjectName(processionalMapObjectEntity) + "'. Give the start map object a personal blueprint.", processionalMapObjectEntity.View);
					break;
				}
				processionalMapObjectEntity = mapObject;
			}
		}
		if (processionalMapObjectEntity == null)
		{
			Debug.LogWarning("[ProcessionalMapController] No loaded map object has the start blueprint '" + blueprintProcessionalMapObject.name + "'.");
		}
		return processionalMapObjectEntity;
	}

	public void ResetToStartMapObject()
	{
		foreach (ProcessionalMapObjectEntity mapObject in m_MapObjects)
		{
			mapObject.ResetToInitialState();
		}
		ProcessionalMapObjectEntity processionalMapObjectEntity = FindStartMapObject();
		if (processionalMapObjectEntity == null && m_MapObjects.Count > 0)
		{
			processionalMapObjectEntity = m_MapObjects[0];
			Debug.LogWarning("[ProcessionalMapController] No start map object resolved, falling back to '" + MapObjectName(processionalMapObjectEntity) + "'.", processionalMapObjectEntity.View);
		}
		if (processionalMapObjectEntity == null)
		{
			Debug.LogWarning("[ProcessionalMapController] No ProcessionalMapObjectEntity found in the loaded scenes.");
			return;
		}
		Game.Instance.ProcessionalMapTravelController.StopTravel();
		CurrentMapObject = processionalMapObjectEntity;
		SnapShipTo(processionalMapObjectEntity);
		Arrive(processionalMapObjectEntity);
		RaiseCurrentNodeChanged();
	}

	public void TravelTo(ProcessionalMapObjectEntity mapObject)
	{
		if (IsTravelling)
		{
			return;
		}
		ProcessionalMapObjectEntity from = CurrentMapObject;
		ProcessionalMapRouteEntity route = FindRoute(from, mapObject);
		if (route == null)
		{
			return;
		}
		if (!NeedsAutosaveBeforeTravel(from, mapObject))
		{
			StartTravel(from, route, mapObject);
			return;
		}
		ProcessionalMapState state = State;
		state.TravelAutosaveRealTimes[mapObject.Blueprint] = Game.Instance.Player.RealTime;
		state.LastTravelAutosaveFrom = from.Blueprint;
		state.LastTravelAutosaveTo = mapObject.Blueprint;
		m_IsAutosavingBeforeTravel = true;
		LoadingProcess.Instance.StartLoadingProcess(AutosaveBeforeTravelRoutine(), delegate
		{
			StartTravel(from, route, mapObject);
		}, LoadingProcessTag.Save);
	}

	private static IEnumerator<object> AutosaveBeforeTravelRoutine()
	{
		SaveManager saveManager = Game.Instance.SaveManager;
		if (saveManager.IsSaveAllowed(SaveInfo.SaveType.Auto))
		{
			IEnumerator<object> save = saveManager.SaveRoutine(saveManager.GetNextAutoslot(), forceAuto: false, showNotification: true);
			while (save.MoveNext())
			{
				yield return save.Current;
			}
		}
	}

	private static bool NeedsAutosaveBeforeTravel(ProcessionalMapObjectEntity from, ProcessionalMapObjectEntity to)
	{
		BlueprintProcessionalMapObject blueprint = to.Blueprint;
		if (blueprint == null || !blueprint.AutosaveBeforeTravel || to.DangerLevel == ProcessionalMapDangerLevel.Safe)
		{
			return false;
		}
		ProcessionalMapState state = State;
		if (state.LastTravelAutosaveTo == to.Blueprint && state.LastTravelAutosaveFrom == from.Blueprint)
		{
			return false;
		}
		TimeSpan timeSpan = (Game.Instance.CurrentlyLoadedArea as BlueprintProcessionalMap)?.TravelAutosaveCooldown ?? TimeSpan.Zero;
		if (state.TravelAutosaveRealTimes.TryGetValue(to.Blueprint, out var value))
		{
			return Game.Instance.Player.RealTime - value >= timeSpan;
		}
		return true;
	}

	private void StartTravel(ProcessionalMapObjectEntity from, ProcessionalMapRouteEntity route, ProcessionalMapObjectEntity to)
	{
		m_IsAutosavingBeforeTravel = false;
		if (!IsTravelling && CurrentMapObject == from && !(route.View == null))
		{
			State.LastTravelAutosaveFrom = null;
			State.LastTravelAutosaveTo = null;
			Game.Instance.ProcessionalMapTravelController.StartTravel(route, route.View.IsReverseFrom(from.View), to);
		}
	}

	public void Arrive(ProcessionalMapObjectEntity mapObject)
	{
		if (mapObject == null)
		{
			return;
		}
		mapObject.Visit();
		ProcessionalMapObject view = mapObject.View;
		if (view != null)
		{
			foreach (ProcessionalMapObject revealsNode in view.RevealsNodes)
			{
				if (revealsNode != null)
				{
					revealsNode.Data?.Reveal();
				}
			}
		}
		if (m_AlsoRevealRouteNeighbours)
		{
			foreach (ProcessionalMapRouteEntity item in RoutesFrom(mapObject))
			{
				if (!item.IsLocked)
				{
					OtherEnd(item, mapObject)?.Reveal();
				}
			}
		}
		RunVisitTriggers(mapObject);
	}

	private static void RunVisitTriggers(ProcessionalMapObjectEntity mapObject)
	{
		List<ProcessionalMapObjectVisitTrigger> list = mapObject.Blueprint?.VisitTriggers;
		if (list == null)
		{
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			ProcessionalMapObjectVisitTrigger processionalMapObjectVisitTrigger = list[i];
			if (processionalMapObjectVisitTrigger == null || (processionalMapObjectVisitTrigger.Once && mapObject.OnceTriggersRun.Contains(i)))
			{
				continue;
			}
			ActionsHolder actionsHolder = processionalMapObjectVisitTrigger.Actions?.Get();
			if (actionsHolder == null || !actionsHolder.HasActions)
			{
				continue;
			}
			using (ContextData<MechanicEntityData>.Request().Setup(mapObject))
			{
				ConditionsHolder conditionsHolder = processionalMapObjectVisitTrigger.Conditions?.Get();
				if (conditionsHolder == null || conditionsHolder.Check())
				{
					if (processionalMapObjectVisitTrigger.Once)
					{
						mapObject.OnceTriggersRun.Add(i);
					}
					actionsHolder.Run();
				}
			}
		}
	}

	internal void CompleteTravel(ProcessionalMapObjectEntity mapObject)
	{
		if (mapObject != null)
		{
			CurrentMapObject = mapObject;
			Arrive(mapObject);
			RaiseCurrentNodeChanged();
		}
	}

	private void RestoreCurrentMapObject()
	{
		ProcessionalMapObjectEntity entity = State.CurrentMapObject.Entity;
		if (entity == null || !m_MapObjects.Contains(entity))
		{
			ResetToStartMapObject();
			return;
		}
		CurrentMapObject = entity;
		if (!Game.Instance.ProcessionalMapTravelController.IsFlightInProgress)
		{
			SnapShipTo(entity);
		}
	}

	public void TryApplyPendingMove()
	{
		BlueprintProcessionalMapObject pendingMoveTarget = State.PendingMoveTarget;
		if (pendingMoveTarget == null || m_MapObjects.Count == 0)
		{
			return;
		}
		ProcessionalMapObjectEntity processionalMapObjectEntity = null;
		foreach (ProcessionalMapObjectEntity mapObject in m_MapObjects)
		{
			if (mapObject.Blueprint == pendingMoveTarget)
			{
				if (processionalMapObjectEntity != null)
				{
					Debug.LogWarning("[ProcessionalMapController] Several map objects share the move target blueprint '" + pendingMoveTarget.name + "' — using '" + MapObjectName(processionalMapObjectEntity) + "'. Give the target map object a personal blueprint.", processionalMapObjectEntity.View);
					break;
				}
				processionalMapObjectEntity = mapObject;
			}
		}
		State.PendingMoveTarget = null;
		if (processionalMapObjectEntity == null)
		{
			Debug.LogWarning("[ProcessionalMapController] No loaded map object has the move target blueprint '" + pendingMoveTarget.name + "' — the ship stays on '" + MapObjectName(CurrentMapObject) + "'.");
		}
		else if (processionalMapObjectEntity.IsHidden)
		{
			Debug.LogWarning("[ProcessionalMapController] Refusing to move the ship onto '" + MapObjectName(processionalMapObjectEntity) + "' — it is hidden. Unhide it first (SetProcessionalMapObjectState).", processionalMapObjectEntity.View);
		}
		else if (processionalMapObjectEntity != CurrentMapObject)
		{
			Game.Instance.ProcessionalMapTravelController.StopTravel();
			CurrentMapObject = processionalMapObjectEntity;
			SnapShipTo(processionalMapObjectEntity);
			Arrive(processionalMapObjectEntity);
			RaiseCurrentNodeChanged();
		}
	}

	private void SnapShipTo(ProcessionalMapObjectEntity mapObject)
	{
		ProcessionalMapObject processionalMapObject = mapObject?.View;
		if (m_Mover != null && processionalMapObject != null)
		{
			m_Mover.SnapTo(processionalMapObject.Position);
		}
		RaiseCurrentNodeChanged();
	}

	private static void RaiseCurrentNodeChanged()
	{
		EventBus.RaiseEvent(delegate(IProcessionalMapCurrentNodeHandler h)
		{
			h.HandleProcessionalMapCurrentNodeChanged();
		});
	}

	public void RefreshRoutes()
	{
		foreach (ProcessionalMapRouteEntity item in Game.Instance.State.Entities.OfType<ProcessionalMapRouteEntity>())
		{
			ProcessionalMapRouteView view = item.View;
			if (view != null)
			{
				view.RefreshVisibility();
			}
		}
		ProcessionalMapObjectEntity processionalMapObjectEntity = m_CurrentMapObject ?? State.CurrentMapObject.Entity;
		if (processionalMapObjectEntity != null)
		{
			EventBus.RaiseEvent(processionalMapObjectEntity, delegate(IProcessionalMapNodeVisibilityHandler h)
			{
				h.HandleProcessionalMapNodeVisibilityChanged();
			});
		}
	}
}
