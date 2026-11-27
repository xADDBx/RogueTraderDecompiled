using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.GameModes;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.PathRenderer;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View.MapObjects.SriptZones;
using Pathfinding;
using UniRx;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.Controllers.Units;

public class UnitMovableAreaController : IControllerEnable, IController, IControllerDisable, IControllerTick, ITurnBasedModeHandler, ISubscriber, ITurnBasedModeResumeHandler, ITurnStartHandler, ISubscriber<IMechanicEntity>, IContinueTurnHandler, IInterruptTurnStartHandler, IUnitCommandStartHandler, IUnitCommandEndHandler, IUnitCommandActHandler, IUnitActionPointsHandler, IUnitSpentMovementPoints, IUnitGainMovementPoints, IPreparationTurnBeginHandler, IPreparationTurnEndHandler, INetRoleSetHandler, IDirectMovementHandler, IUnitGetAbilityJump, ISubscriber<IBaseUnitEntity>, IUnitGetAbilityPush, IUnitMoveToProperHandler, IAbilityExecutionProcessHandler, IAbilityExecutionProcessClearedHandler, IInterruptTurnContinueHandler, ITurnEndHandler, IInterruptTurnEndHandler, IPlayerInputLockHandler
{
	private const int DEFAULT_PET_BLUE_AP = 2;

	private BaseUnitEntity m_CurrentUnit;

	private bool m_DeploymentPhase;

	private IDisposable m_CurrentUnitSubscription;

	private Dictionary<string, Vector3> m_InitialPositions = new Dictionary<string, Vector3>();

	private int m_MovableAreaRequestId;

	private bool m_CurrentUnitHasMovableCells;

	private bool m_GraphChanged;

	public BaseUnitEntity CurrentUnit => m_CurrentUnit;

	public bool DeploymentPhase => m_DeploymentPhase;

	public Dictionary<GraphNode, WarhammerPathPlayerCell> CurrentUnitMovableArea { get; private set; }

	public List<GraphNode> CurrentUnitMovableNodes { get; private set; }

	public List<GraphNode> DeploymentForbiddenArea { get; private set; }

	public bool HasMovableReachableCells(BaseUnitEntity unit)
	{
		if (unit != null && unit == m_CurrentUnit)
		{
			return m_CurrentUnitHasMovableCells;
		}
		return false;
	}

	public void OnEnable()
	{
		AstarPath.OnGraphsUpdated = (OnScanDelegate)Delegate.Combine(AstarPath.OnGraphsUpdated, new OnScanDelegate(OnGraphsUpdated));
	}

	public void OnDisable()
	{
		AstarPath.OnGraphsUpdated = (OnScanDelegate)Delegate.Remove(AstarPath.OnGraphsUpdated, new OnScanDelegate(OnGraphsUpdated));
		m_GraphChanged = false;
		Clear();
	}

	public TickType GetTickType()
	{
		return TickType.BeginOfFrame;
	}

	public void Tick()
	{
		if (m_GraphChanged)
		{
			m_GraphChanged = false;
			if (m_CurrentUnit != null)
			{
				UpdateMovableAreaIfNeeded(m_CurrentUnit);
			}
		}
	}

	private void OnGraphsUpdated(AstarPath script)
	{
		m_GraphChanged = true;
	}

	public void HandleUnitCommandDidStart(AbstractUnitCommand command)
	{
		if (ShouldHandle(command.Executor) && (command is UnitMoveToProper || command is UnitUseAbility || command.Executor.IsBusy))
		{
			HideMovableArea();
		}
	}

	public void HandleUnitCommandDidAct(AbstractUnitCommand command)
	{
		if (!(command is UnitUseAbility) && !command.Executor.IsBusy)
		{
			UpdateMovableAreaIfNeeded(command.Executor);
		}
	}

	public void HandleExecutionProcessStart(AbilityExecutionContext context)
	{
		if (ShouldHandle(context.MaybeCaster as AbstractUnitEntity))
		{
			HideMovableArea();
		}
	}

	public void HandleExecutionProcessEnd(AbilityExecutionContext context)
	{
	}

	public void HandleExecutionProcessCleared(AbilityExecutionContext context)
	{
		if (ShouldHandle(context.MaybeCaster as AbstractUnitEntity))
		{
			MechanicEntity maybeCaster = context.MaybeCaster;
			if (maybeCaster == null || !maybeCaster.IsBusy)
			{
				UpdateMovableAreaIfNeeded(context.MaybeCaster as AbstractUnitEntity);
			}
		}
	}

	void IUnitMoveToProperHandler.HandleUnitMoveToProper(UnitMoveToProper cmd)
	{
		if (cmd != null && !cmd.FromCutscene && Game.Instance.TurnController.TurnBasedModeActive && cmd.Executor != m_CurrentUnit && m_CurrentUnit != null)
		{
			UpdateMovableArea();
		}
	}

	public void HandleUnitCommandDidEnd(AbstractUnitCommand command)
	{
		UpdateMovableAreaIfNeeded(command.Executor);
	}

	public void HandleRestoreActionPoints()
	{
		UpdateMovableAreaIfNeeded(EventInvokerExtensions.BaseUnitEntity);
	}

	public void HandleDirectMovementStarted(ForcedPath path, bool disableAttacksOfOpportunity)
	{
	}

	public void HandleDirectMovementEnded()
	{
		UpdateMovableAreaIfNeeded(EventInvokerExtensions.BaseUnitEntity);
	}

	public void HandleActionPointsSpent(BaseUnitEntity unit)
	{
	}

	public void HandleUnitSpentMovementPoints(float movementPointsSpent)
	{
		UpdateMovableAreaIfNeeded(EventInvokerExtensions.BaseUnitEntity);
	}

	public void HandleUnitGainMovementPoints(float movementPoints, MechanicsContext context)
	{
		UpdateMovableAreaIfNeeded(EventInvokerExtensions.BaseUnitEntity);
	}

	private void UpdateMovableAreaIfNeeded(AbstractUnitEntity unit)
	{
		if (unit != null && ShouldHandle(unit) && !unit.IsBusy)
		{
			UpdateMovableArea();
		}
	}

	private bool ShouldHandle(AbstractUnitEntity unitEntity)
	{
		if (Game.Instance.TurnController.TurnBasedModeActive && !Game.Instance.PlayerInputInCombatController.IsLocked)
		{
			return unitEntity == m_CurrentUnit;
		}
		return false;
	}

	public void HandleUnitStartTurn(bool isTurnBased)
	{
		HandleNewUnitStartTurn(EventInvokerExtensions.MechanicEntity);
	}

	public void HandleUnitContinueTurn(bool isTurnBased)
	{
		HandleNewUnitStartTurn(EventInvokerExtensions.MechanicEntity);
	}

	public void HandleUnitStartInterruptTurn(InterruptionData interruptionData)
	{
		if (!interruptionData.InterruptionWithoutInitiativeAndPanelUpdate)
		{
			HandleNewUnitStartTurn(EventInvokerExtensions.MechanicEntity);
		}
	}

	void IInterruptTurnContinueHandler.HandleUnitContinueInterruptTurn()
	{
		HandleNewUnitStartTurn(EventInvokerExtensions.MechanicEntity);
	}

	private void HandleNewUnitStartTurn(MechanicEntity entity)
	{
		if (Game.Instance.TurnController.TurnBasedModeActive)
		{
			Clear();
			UpdateMovableAreaForParty();
			MechanicEntity mechanicEntity = (Game.Instance.TurnController.IsPreparationTurn ? (entity ?? Game.Instance.TurnController.CurrentUnit) : (Game.Instance.TurnController.CurrentUnit ?? entity));
			if (mechanicEntity is BaseUnitEntity baseUnitEntity && (baseUnitEntity.IsPet || mechanicEntity.IsDirectlyControllable))
			{
				m_CurrentUnit = baseUnitEntity;
				UpdateMovableArea();
			}
		}
	}

	public void HandleTurnBasedModeSwitched(bool isTurnBased)
	{
		if (!isTurnBased)
		{
			Clear();
			ClearInitialPositions();
		}
	}

	private void UpdateMovableAreaForParty()
	{
		foreach (BaseUnitEntity partyAndPet in Game.Instance.Player.PartyAndPets)
		{
			if (partyAndPet != null && !m_InitialPositions.ContainsKey(partyAndPet.UniqueId))
			{
				m_InitialPositions.Add(partyAndPet.UniqueId, partyAndPet.Position);
			}
		}
	}

	private void UpdateMovableArea()
	{
		if (m_CurrentUnit != null)
		{
			Vector3 currentStartPosition = GetCurrentStartPosition();
			float num = CalculateBlueAp(m_CurrentUnit);
			if (num <= 0f && !CanUseFreeMovement(m_CurrentUnit))
			{
				SetMovableAreaEmpty(m_CurrentUnit);
			}
			else
			{
				RequestMovableArea(m_CurrentUnit, currentStartPosition, num);
			}
		}
	}

	private Vector3 GetCurrentStartPosition()
	{
		Vector3 vector;
		if (m_DeploymentPhase)
		{
			if (m_InitialPositions.TryGetValue(m_CurrentUnit.UniqueId, out var value))
			{
				vector = value;
			}
			else
			{
				vector = m_CurrentUnit.Position;
				m_InitialPositions[m_CurrentUnit.UniqueId] = vector;
			}
		}
		else
		{
			vector = m_CurrentUnit.Position;
		}
		return vector;
	}

	private static float CalculateBlueAp(BaseUnitEntity unit)
	{
		if (unit.IsPet)
		{
			return 2f;
		}
		if (unit.HasMechanicFeature(MechanicsFeatureType.CantMove))
		{
			return 0f;
		}
		return unit.CombatState.ActionPointsBlue;
	}

	private static bool CanUseFreeMovement(BaseUnitEntity unit)
	{
		if (!unit.HasMechanicFeature(MechanicsFeatureType.CantMove))
		{
			return NodeTraverseCostHelper.HasZeroCostNodes(unit);
		}
		return false;
	}

	private void RequestMovableArea(BaseUnitEntity unit, Vector3 startPosition, float blueAP)
	{
		int currentRequestId = ++m_MovableAreaRequestId;
		Vector3 start = (unit.IsPet ? unit.Master.Position : startPosition);
		TurnBasedPathfindingService.Instance.FindAllReachableTiles_Delayed(unit.View.MovementAgent, start, blueAP, delegate(Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
		{
			OnMovableAreaReceived(unit, currentRequestId, reachable);
		});
	}

	private void OnMovableAreaReceived(BaseUnitEntity unit, int requestId, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
	{
		if (requestId == m_MovableAreaRequestId && reachable != null && unit == m_CurrentUnit)
		{
			CurrentUnitMovableArea = reachable;
			CurrentUnitMovableNodes = reachable.Keys.ToList();
			m_CurrentUnitHasMovableCells = HasAnyCellToStandOn(unit, reachable);
			UpdateDeploymentForbiddenArea(unit);
			NotifyMovableAreaUpdated(unit);
		}
	}

	private static bool HasAnyCellToStandOn(BaseUnitEntity unit, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
	{
		CustomGridNode currentUnwalkableNode = unit.CurrentUnwalkableNode;
		foreach (KeyValuePair<GraphNode, WarhammerPathPlayerCell> item in reachable)
		{
			if (item.Value.IsCanStand && item.Key != currentUnwalkableNode)
			{
				return true;
			}
		}
		return false;
	}

	private void SetMovableAreaEmpty(BaseUnitEntity unit)
	{
		CurrentUnitMovableArea = null;
		CurrentUnitMovableNodes = null;
		m_CurrentUnitHasMovableCells = false;
		UpdateDeploymentForbiddenArea(unit);
		NotifyMovableAreaUpdated(unit);
	}

	private void UpdateDeploymentForbiddenArea(BaseUnitEntity unit)
	{
		if (!m_DeploymentPhase)
		{
			DeploymentForbiddenArea = null;
		}
		else
		{
			DeploymentForbiddenArea = GetDeploymentForbiddenArea(unit, CurrentUnitMovableNodes).ToList();
		}
	}

	private void NotifyMovableAreaUpdated(BaseUnitEntity unit)
	{
		EventBus.RaiseEvent((IMechanicEntity)unit, (Action<IUnitMovableAreaHandler>)delegate(IUnitMovableAreaHandler h)
		{
			h.HandleSetUnitMovableArea(CurrentUnitMovableNodes);
		}, isCheckRuntime: true);
	}

	private static IEnumerable<GraphNode> GetDeploymentForbiddenArea(BaseUnitEntity unit, List<GraphNode> movableNodes)
	{
		if (Game.Instance.CurrentMode == GameModeType.SpaceCombat)
		{
			return Enumerable.Empty<GraphNode>();
		}
		HashSet<GraphNode> hashSet = TempHashSet.Get<GraphNode>();
		AddNoDeploymentZoneNodes(hashSet, unit, movableNodes);
		if (unit.HasMechanicFeature(MechanicsFeatureType.CanDeployNearEnemy))
		{
			return hashSet.ToArray();
		}
		foreach (BaseUnitEntity item in Game.Instance.State.AllBaseAwakeUnits.Where((BaseUnitEntity i) => i.IsInCombat && i.IsPlayerEnemy && !i.HasMechanicFeature(MechanicsFeatureType.CanDeployNearThisUnit)))
		{
			foreach (CustomGridNodeBase item2 in GridAreaHelper.GetNodesSpiralAround(item.Position.GetNearestNodeXZUnwalkable(), item.SizeRect, 1))
			{
				if (item.DistanceToInCells(item2.Vector3Position) <= 1)
				{
					hashSet.Add(item2);
				}
			}
		}
		return hashSet.ToArray();
	}

	private static void AddNoDeploymentZoneNodes(HashSet<GraphNode> result, BaseUnitEntity unit, List<GraphNode> movableNodes)
	{
		if (movableNodes == null)
		{
			return;
		}
		List<ScriptZoneEntity> value;
		using (CollectionPool<List<ScriptZoneEntity>, ScriptZoneEntity>.Get(out value))
		{
			foreach (ScriptZoneEntity scriptZone in Game.Instance.State.ScriptZones)
			{
				if (scriptZone.IsActive && scriptZone.IsInGame && scriptZone.View != null && scriptZone.Facts.HasComponent<ScriptZoneNoDeployment>())
				{
					value.Add(scriptZone);
				}
			}
			if (value.Count == 0)
			{
				return;
			}
			BaseUnitEntity baseUnitEntity = unit.GetOptional<UnitPartPetOwner>()?.PetUnit;
			foreach (GraphNode movableNode in movableNodes)
			{
				AddFootprintNodesInsideZones(result, value, movableNode, unit.SizeRect);
				if (baseUnitEntity != null)
				{
					AddFootprintNodesInsideZones(result, value, movableNode, baseUnitEntity.SizeRect);
				}
			}
		}
	}

	private static void AddFootprintNodesInsideZones(HashSet<GraphNode> result, List<ScriptZoneEntity> zones, GraphNode origin, IntRect sizeRect)
	{
		foreach (CustomGridNodeBase node in GridAreaHelper.GetNodes(origin, sizeRect))
		{
			if (!result.Contains(node) && IsInsideAnyZone(zones, node.Vector3Position))
			{
				result.Add(node);
			}
		}
	}

	private static bool IsInsideAnyZone(List<ScriptZoneEntity> zones, Vector3 position)
	{
		foreach (ScriptZoneEntity zone in zones)
		{
			foreach (IScriptZoneShape shape in zone.View.Shapes)
			{
				if (shape.Contains(position))
				{
					return true;
				}
			}
		}
		return false;
	}

	private void HideMovableArea()
	{
		EventBus.RaiseEvent(delegate(IUnitMovableAreaHandler h)
		{
			h.HandleRemoveUnitMovableArea();
		});
	}

	public void HandleTurnBasedModeResumed()
	{
		TurnController turnController = Game.Instance.TurnController;
		if (turnController.IsPreparationTurn)
		{
			HandleBeginPreparationTurn(turnController.IsDeploymentAllowed);
			return;
		}
		Clear();
		MechanicEntity currentUnit = turnController.CurrentUnit;
		if (turnController.TurnBasedModeActive && currentUnit is BaseUnitEntity currentUnit2 && currentUnit.IsDirectlyControllable)
		{
			m_CurrentUnit = currentUnit2;
			UpdateMovableArea();
		}
	}

	public void HandleBeginPreparationTurn(bool canDeploy)
	{
		m_DeploymentPhase = canDeploy;
		if (canDeploy)
		{
			m_CurrentUnitSubscription?.Dispose();
			m_CurrentUnitSubscription = Game.Instance.SelectionCharacter.SelectedUnit.Subscribe(HandleNewUnitStartTurn);
		}
	}

	public void HandleEndPreparationTurn()
	{
		m_CurrentUnitSubscription?.Dispose();
		m_DeploymentPhase = false;
		ClearInitialPositions();
	}

	public void ClearInitialPositions()
	{
		m_InitialPositions.Clear();
	}

	public void Clear()
	{
		HideMovableArea();
		UnitPathManager.Instance.RemoveAllPaths();
		UnitCommandsRunner.CancelMoveCommand();
		m_CurrentUnit = null;
		m_CurrentUnitHasMovableCells = false;
	}

	public bool TryGetInitialPosition(BaseUnitEntity unit, out Vector3 initialPosition)
	{
		initialPosition = Vector3.zero;
		if (m_InitialPositions == null || unit == null)
		{
			return false;
		}
		return m_InitialPositions.TryGetValue(unit.UniqueId, out initialPosition);
	}

	public void ApplyInitialPosition(BaseUnitEntity unit, Vector3 initialPosition)
	{
		if (m_InitialPositions != null && unit != null)
		{
			m_InitialPositions.TryAdd(unit.UniqueId, initialPosition);
			UpdateMovableAreaIfNeeded(unit);
		}
	}

	void INetRoleSetHandler.HandleRoleSet(string entityId)
	{
		UnitCommandsRunner.HandleRoleSet(entityId);
	}

	public void HandleUnitJumpFinished()
	{
		if (ShouldHandle(EventInvokerExtensions.BaseUnitEntity))
		{
			UpdateMovableArea();
		}
	}

	public void HandleUnitJumpRequested(int distanceInCells, Vector3 targetPoint, bool directJump, MechanicEntity unit, bool skipAnimation, float speed)
	{
	}

	public void HandleUnitResultPush(int distanceInCells, MechanicEntity caster, MechanicEntity target, Vector3 fromPoint)
	{
	}

	public void HandleUnitResultPush(int distanceInCells, Vector3 targetPoint, MechanicEntity target, MechanicEntity caster)
	{
	}

	public void HandleUnitAbilityPushDidActed(int distanceInCells)
	{
		UpdateMovableAreaIfNeeded(m_CurrentUnit);
	}

	public void HandleUnitEndTurn(bool isTurnBased)
	{
		Clear();
	}

	public void HandleUnitEndInterruptTurn()
	{
		Clear();
	}

	public void HandlePlayerInputLocked()
	{
		HideMovableArea();
	}

	public void HandlePlayerInputUnlocked()
	{
		if (m_CurrentUnit != null)
		{
			UpdateMovableArea();
		}
	}
}
