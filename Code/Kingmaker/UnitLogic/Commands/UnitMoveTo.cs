using System;
using JetBrains.Annotations;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility.CodeTimer;
using Newtonsoft.Json;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.UnitLogic.Commands;

public sealed class UnitMoveTo : AbstractUnitCommand<UnitMoveToParams>
{
	private const int ChaseRepathDistanceCells = 1;

	private const int MaxChaseRepaths = 20;

	private bool m_IsWaitingForPathRecalc;

	private Vector3 m_ChaseDestination;

	private int m_ChaseRepathCount;

	[JsonProperty]
	public bool PreventInterrupt { get; set; }

	public new Vector3 Target => base.Target?.Point ?? Vector3.zero;

	public override bool IsMoveUnit => true;

	public override bool AwaitMovementFinish => true;

	public override bool IsInterruptible => true;

	public override bool DontWaitForHands => true;

	public float? Orientation => base.Params.Orientation;

	public bool RunAway => base.Params.RunAway;

	public float ApproachRadiusForAgentASP => base.Params.ApproachRadiusForAgentASP;

	public float MaxApproachForAgentASP => base.Params.MaxApproachForAgentASP;

	public bool Roaming => base.Params.Roaming;

	public UnitMoveTo([NotNull] UnitMoveToParams @params)
		: base(@params)
	{
	}

	public override void TurnToTarget()
	{
	}

	protected override Vector3 GetTargetPoint()
	{
		if (!base.IsStarted || base.Params.ChaseTarget.Entity == null)
		{
			return base.GetTargetPoint();
		}
		return m_ChaseDestination;
	}

	protected override void OnStart()
	{
		base.OnStart();
		m_ChaseDestination = base.Params.Target.Point;
		if (!base.Executor.CanMove)
		{
			PFLog.Default.Error("UnitMoveTo failed to start. Executor cannot move.");
			ForceFinish(ResultType.Fail);
			return;
		}
		if (Game.Instance.CurrentlyLoadedArea.IsNavmeshArea && !base.FromCutscene && !WarhammerPathHelper.StartsNear(base.Params.ForcedPath, base.Executor.Position))
		{
			RequestPathFromCurrentPosition();
		}
		else
		{
			base.Executor.View.MoveTo(base.Params.ForcedPath, base.Params.Target.Point, ApproachRadiusForAgentASP);
		}
		using (ProfileScope.New("HandleUnitCommandDidAct"))
		{
			EventBus.RaiseEvent((IMechanicEntity)base.Executor, (Action<IUnitCommandActHandler>)delegate(IUnitCommandActHandler h)
			{
				h.HandleUnitCommandDidAct(this);
			}, isCheckRuntime: true);
		}
	}

	private void RequestPathFromCurrentPosition()
	{
		RequestPathFromCurrentPosition(base.Params.Target.Point);
	}

	private void RequestPathFromCurrentPosition(Vector3 destination)
	{
		m_IsWaitingForPathRecalc = true;
		RealTimePathfindingService.Instance.FindPathRT(base.Executor.MovementAgent, destination, ApproachRadiusForAgentASP, delegate(ForcedPath path)
		{
			if (!base.IsFinished)
			{
				m_IsWaitingForPathRecalc = false;
				if (path.error)
				{
					PFLog.Pathfinding.Warning($"UnitMoveTo: no path for {base.Executor} to {destination} from its current position");
					ForceFinish(ResultType.Fail);
				}
				else
				{
					base.Executor.View.MoveTo(path, destination, ApproachRadiusForAgentASP);
				}
			}
		});
	}

	protected override void OnTick()
	{
		base.OnTick();
		if (!base.Executor.CanMove)
		{
			ForceFinish(ResultType.Fail);
		}
		else if (!TickChase() && !m_IsWaitingForPathRecalc && !base.Executor.View.MovementAgent.WantsToMove)
		{
			ForceFinish(((base.Executor.Position - Target).To2D().magnitude > MaxApproachForAgentASP) ? ResultType.Fail : ResultType.Success);
		}
	}

	private bool TickChase()
	{
		AbstractUnitEntity entity = base.Params.ChaseTarget.Entity;
		if (entity == null || !Game.Instance.CurrentlyLoadedArea.IsNavmeshArea)
		{
			return false;
		}
		if (base.Executor.Commands.IsTraversingLink)
		{
			return true;
		}
		if (base.Executor.InRangeInCells(entity.Position, base.Params.ChaseRangeCells))
		{
			ForceFinish(ResultType.Success);
			return true;
		}
		if (m_IsWaitingForPathRecalc)
		{
			return true;
		}
		float meters = 1.Cells().Meters;
		if (!(GeometryUtils.SqrDistance2D(m_ChaseDestination, entity.Position) > meters * meters) || m_ChaseRepathCount >= 20)
		{
			return false;
		}
		m_ChaseRepathCount++;
		m_ChaseDestination = entity.Position;
		RequestPathFromCurrentPosition(m_ChaseDestination);
		return true;
	}

	protected override ResultType OnAction()
	{
		return ResultType.None;
	}

	protected override void OnEnded()
	{
		base.OnEnded();
		base.Executor.View.StopMoving();
		if (Orientation.HasValue)
		{
			base.Executor.DesiredOrientation = Orientation.Value;
		}
		if (!TurnController.IsInTurnBasedCombat())
		{
			AbstractUnitEntity executor = base.Executor;
			if (executor != null && executor.IsPlayerFaction && executor.IsInCombat)
			{
				base.Executor.HoldState = true;
			}
		}
		base.Executor.View.MovementAgent.Blocker.Unblock();
		base.Executor.View.MovementAgent.UpdateBlocker();
		if (RunAway)
		{
			DoRunAway();
		}
	}

	public void DoRunAway()
	{
		if (base.Executor != null)
		{
			if (base.Executor.IsPlayerFaction)
			{
				base.Executor.IsInGame = false;
				return;
			}
			base.Executor.SetViewHandlingOnDisposePolicy(Entity.ViewHandlingOnDisposePolicyType.FadeOutAndDestroy);
			Game.Instance.EntityDestroyer.Destroy(base.Executor);
		}
	}
}
