using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility.Locator;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.Controllers.Units;

public class UnitForcedMoveService : IService, IDisposable, IUnitCommandEndHandler, ISubscriber<IMechanicEntity>, ISubscriber
{
	public enum ForcedMoveStartStatus
	{
		Failed,
		Started,
		Cancelled
	}

	private readonly struct ActiveUnitMove
	{
		public readonly BaseUnitEntity Unit;

		public readonly NodeBlockReservation Reservation;

		public readonly UnitCommandHandle Command;

		public ActiveUnitMove(BaseUnitEntity unit, NodeBlockReservation reservation, UnitCommandHandle command)
		{
			Unit = unit;
			Reservation = reservation;
			Command = command;
		}
	}

	private readonly struct PendingMoveToEntity
	{
		public readonly BaseUnitEntity Unit;

		public readonly MechanicEntity Target;

		public readonly ForcedMoveParams Parameters;

		public readonly Func<WarhammerPathPlayer, ForcedPath> BuildPathCallback;

		public readonly Action<ForcedMoveResult> OnMoveStarted;

		public PendingMoveToEntity(BaseUnitEntity unit, MechanicEntity target, ForcedMoveParams parameters, Func<WarhammerPathPlayer, ForcedPath> buildPathCallback, Action<ForcedMoveResult> onMoveStarted)
		{
			Unit = unit;
			Target = target;
			Parameters = parameters;
			BuildPathCallback = buildPathCallback;
			OnMoveStarted = onMoveStarted;
		}
	}

	private static ServiceProxy<UnitForcedMoveService> InstanceProxy;

	private readonly List<ActiveUnitMove> _activeUnitMoves = new List<ActiveUnitMove>();

	private readonly Queue<PendingMoveToEntity> _moveToEntityQueue = new Queue<PendingMoveToEntity>();

	private bool _isMoveToEntityInProgress;

	private bool _isMoveToEntityCancelled;

	public ServiceLifetimeType Lifetime => ServiceLifetimeType.GameSession;

	public static UnitForcedMoveService Instance
	{
		get
		{
			if (InstanceProxy?.Instance == null)
			{
				Services.RegisterServiceInstance(new UnitForcedMoveService());
				InstanceProxy = Services.GetProxy<UnitForcedMoveService>();
			}
			return InstanceProxy.Instance;
		}
	}

	private UnitForcedMoveService()
	{
		EventBus.Subscribe(this);
		AstarPath.OnGraphPreScan = (OnGraphDelegate)Delegate.Combine(AstarPath.OnGraphPreScan, new OnGraphDelegate(OnGraphPreScan));
	}

	public void Dispose()
	{
		EventBus.Unsubscribe(this);
		AstarPath.OnGraphPreScan = (OnGraphDelegate)Delegate.Remove(AstarPath.OnGraphPreScan, new OnGraphDelegate(OnGraphPreScan));
		ReleaseAll();
	}

	public bool TryMoveToNode([NotNull] BaseUnitEntity unit, [NotNull] CustomGridNodeBase destination, ForcedMoveParams parameters, [NotNull] Func<WarhammerPathPlayer, ForcedPath> buildPathCallback, [CanBeNull] Action<ForcedMoveResult> onMoveStarted)
	{
		UnitMovementAgentBase maybeMovementAgent = unit.MaybeMovementAgent;
		if (maybeMovementAgent == null)
		{
			return false;
		}
		if (!NodeBlockReservationService.Instance.TryReserve(unit, destination, out var reservation))
		{
			PFLog.Pathfinding.Log($"{unit} can't reserve {destination.CoordinatesInGrid}, forced move to node skipped");
			return false;
		}
		try
		{
			if (parameters.PassThroughUnits)
			{
				unit.Features.CanPassThroughUnits.Retain();
			}
			TurnBasedPathfindingService.Instance.FindPathTB_Delayed(maybeMovementAgent, destination.Vector3Position, limitRangeByActionPoints: false, delegate(WarhammerPathPlayer path)
			{
				OnMoveToNodePathCalculated(unit, path, in parameters, buildPathCallback, reservation, onMoveStarted);
			}, parameters.IgnoreThreateningArea);
		}
		catch (Exception)
		{
			NodeBlockReservationService.Instance.Release(reservation);
			if (parameters.PassThroughUnits)
			{
				unit.Features.CanPassThroughUnits.Release();
			}
			throw;
		}
		return true;
	}

	public ForcedMoveStartStatus TryMoveByPath([NotNull] BaseUnitEntity unit, [NotNull] ForcedPath path, in ForcedMoveParams parameters, [CanBeNull] Action<ForcedMoveResult> onMoveStarted)
	{
		if (path.vectorPath == null || path.vectorPath.Count == 0)
		{
			return ForcedMoveStartStatus.Failed;
		}
		List<Vector3> vectorPath = path.vectorPath;
		CustomGridNodeBase nearestNodeXZ = vectorPath[vectorPath.Count - 1].GetNearestNodeXZ();
		if (nearestNodeXZ == null)
		{
			return ForcedMoveStartStatus.Failed;
		}
		if (!NodeBlockReservationService.Instance.TryReserve(unit, nearestNodeXZ, out var reservation))
		{
			PFLog.Pathfinding.Log($"{unit} can't reserve {nearestNodeXZ.CoordinatesInGrid}, forced move by path skipped");
			return ForcedMoveStartStatus.Failed;
		}
		if (TryRunMoveCommand(unit, path, in parameters, reservation, nearestNodeXZ, onMoveStarted))
		{
			return ForcedMoveStartStatus.Started;
		}
		NodeBlockReservationService.Instance.Release(reservation);
		return ForcedMoveStartStatus.Cancelled;
	}

	public void MoveToEntity([NotNull] BaseUnitEntity unit, [NotNull] MechanicEntity target, ForcedMoveParams parameters, [NotNull] Func<WarhammerPathPlayer, ForcedPath> buildPathCallback, [CanBeNull] Action<ForcedMoveResult> onMoveStarted)
	{
		_moveToEntityQueue.Enqueue(new PendingMoveToEntity(unit, target, parameters, buildPathCallback, onMoveStarted));
		HandleMoveToEntityQueue();
	}

	public void CancelPendingMoves()
	{
		_moveToEntityQueue.Clear();
		_isMoveToEntityCancelled = _isMoveToEntityInProgress;
	}

	private void OnGraphPreScan(NavGraph graph)
	{
		ReleaseAll();
	}

	public void HandleUnitCommandDidEnd(AbstractUnitCommand command)
	{
		if (!(command is UnitMoveToProper))
		{
			return;
		}
		for (int num = _activeUnitMoves.Count - 1; num >= 0; num--)
		{
			if (_activeUnitMoves[num].Command.Cmd == command)
			{
				NodeBlockReservationService.Instance.Release(_activeUnitMoves[num].Reservation);
				_activeUnitMoves.RemoveAt(num);
			}
		}
	}

	public void Tick()
	{
		for (int num = _activeUnitMoves.Count - 1; num >= 0; num--)
		{
			ActiveUnitMove activeMove = _activeUnitMoves[num];
			bool flag = WasUnitCommandDropped(in activeMove);
			if (activeMove.Command.IsFinished || flag)
			{
				if (flag)
				{
					activeMove.Command.Params.ForcedPath?.Release(activeMove.Command.Params);
				}
				NodeBlockReservationService.Instance.Release(activeMove.Reservation);
				_activeUnitMoves.RemoveAt(num);
			}
		}
		HandleMoveToEntityQueue();
	}

	private static bool WasUnitCommandDropped(in ActiveUnitMove activeMove)
	{
		if (activeMove.Command.Cmd != null)
		{
			return false;
		}
		if (!activeMove.Unit.IsDisposed)
		{
			return !activeMove.Unit.Commands.Queue.Contains(activeMove.Command.Params);
		}
		return true;
	}

	private void HandleMoveToEntityQueue()
	{
		while (!_isMoveToEntityInProgress && _moveToEntityQueue.Count > 0 && !TryStartMoveToEntity(_moveToEntityQueue.Dequeue()))
		{
		}
	}

	private bool TryStartMoveToEntity(PendingMoveToEntity pendingMove)
	{
		UnitMovementAgentBase maybeMovementAgent = pendingMove.Unit.MaybeMovementAgent;
		if (maybeMovementAgent == null || !pendingMove.Unit.CanMove)
		{
			return false;
		}
		_isMoveToEntityInProgress = true;
		try
		{
			if (pendingMove.Parameters.PassThroughUnits)
			{
				pendingMove.Unit.Features.CanPassThroughUnits.Retain();
			}
			TurnBasedPathfindingService.Instance.FindPathTB_Delayed(maybeMovementAgent, pendingMove.Target, limitRangeByActionPoints: false, delegate(WarhammerPathPlayer path)
			{
				OnMoveToEntityPathCalculated(pendingMove, path);
			}, pendingMove.Parameters.IgnoreThreateningArea);
		}
		catch (Exception)
		{
			_isMoveToEntityInProgress = false;
			if (pendingMove.Parameters.PassThroughUnits)
			{
				pendingMove.Unit.Features.CanPassThroughUnits.Release();
			}
			throw;
		}
		return true;
	}

	private void OnMoveToEntityPathCalculated(PendingMoveToEntity pendingMoveTo, [CanBeNull] WarhammerPathPlayer path)
	{
		try
		{
			if (pendingMoveTo.Parameters.PassThroughUnits)
			{
				pendingMoveTo.Unit.Features.CanPassThroughUnits.Release();
			}
			if (_isMoveToEntityCancelled)
			{
				_isMoveToEntityCancelled = false;
			}
			else
			{
				if (path == null)
				{
					return;
				}
				using (PathDisposable<WarhammerPathPlayer>.Get(path, this))
				{
					ForcedPath forcedPath = pendingMoveTo.BuildPathCallback(path);
					if (forcedPath != null && TryMoveByPath(pendingMoveTo.Unit, forcedPath, in pendingMoveTo.Parameters, pendingMoveTo.OnMoveStarted) == ForcedMoveStartStatus.Failed)
					{
						PoolUnusedPath(forcedPath);
					}
					return;
				}
			}
		}
		finally
		{
			_isMoveToEntityInProgress = false;
		}
	}

	private void OnMoveToNodePathCalculated([NotNull] BaseUnitEntity unit, [CanBeNull] WarhammerPathPlayer path, in ForcedMoveParams parameters, [NotNull] Func<WarhammerPathPlayer, ForcedPath> buildPathCallback, [NotNull] NodeBlockReservation reservation, [CanBeNull] Action<ForcedMoveResult> onMoveStarted)
	{
		bool flag = false;
		try
		{
			if (parameters.PassThroughUnits)
			{
				unit.Features.CanPassThroughUnits.Release();
			}
			flag = path != null && TryStartMoveToNode(unit, path, in parameters, buildPathCallback, reservation, onMoveStarted);
		}
		finally
		{
			if (!flag)
			{
				NodeBlockReservationService.Instance.Release(reservation);
			}
		}
	}

	private bool TryStartMoveToNode([NotNull] BaseUnitEntity unit, [NotNull] WarhammerPathPlayer path, in ForcedMoveParams parameters, [NotNull] Func<WarhammerPathPlayer, ForcedPath> buildPathCallback, [NotNull] NodeBlockReservation reservation, [CanBeNull] Action<ForcedMoveResult> onMoveStarted)
	{
		using (PathDisposable<WarhammerPathPlayer>.Get(path, this))
		{
			ForcedPath forcedPath = buildPathCallback(path);
			if (forcedPath?.vectorPath == null || forcedPath.vectorPath.Count == 0)
			{
				PoolUnusedPath(forcedPath);
				return false;
			}
			List<Vector3> vectorPath = forcedPath.vectorPath;
			CustomGridNodeBase nearestNodeXZ = vectorPath[vectorPath.Count - 1].GetNearestNodeXZ();
			if (nearestNodeXZ == null || !NodeBlockReservationService.Instance.TryRetarget(reservation, nearestNodeXZ))
			{
				PoolUnusedPath(forcedPath);
				return false;
			}
			return TryRunMoveCommand(unit, forcedPath, in parameters, reservation, nearestNodeXZ, onMoveStarted);
		}
	}

	private bool TryRunMoveCommand([NotNull] BaseUnitEntity unit, [NotNull] ForcedPath forcedPath, in ForcedMoveParams parameters, [NotNull] NodeBlockReservation reservation, [NotNull] CustomGridNodeBase destination, [CanBeNull] Action<ForcedMoveResult> onMoveStarted)
	{
		UnitMoveToProperParams unitMoveToProperParams = new UnitMoveToProperParams(forcedPath, 0f);
		if (!parameters.ProvokeAttackOfOpportunity)
		{
			unitMoveToProperParams.DisableAttackOfOpportunity.Retain();
		}
		UnitCommandHandle unitCommandHandle = unit.Commands.Run(unitMoveToProperParams);
		if (unitCommandHandle == null)
		{
			return false;
		}
		if (unitCommandHandle.IsFinished)
		{
			NodeBlockReservationService.Instance.Release(reservation);
		}
		else
		{
			_activeUnitMoves.Add(new ActiveUnitMove(unit, reservation, unitCommandHandle));
		}
		onMoveStarted?.Invoke(new ForcedMoveResult(unit, destination, unitCommandHandle));
		return true;
	}

	private void ReleaseAll()
	{
		NodeBlockReservationService instance = Services.GetInstance<NodeBlockReservationService>();
		if (instance != null)
		{
			foreach (ActiveUnitMove activeUnitMove in _activeUnitMoves)
			{
				instance.Release(activeUnitMove.Reservation);
			}
		}
		_activeUnitMoves.Clear();
		CancelPendingMoves();
	}

	private static void PoolUnusedPath([CanBeNull] ForcedPath path)
	{
		if (path != null && path != ForcedPath.ErrorPath)
		{
			PathPool.Pool(path);
		}
	}
}
