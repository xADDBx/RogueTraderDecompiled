using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public sealed class InterceptAttackRunIn
{
	private const float NextWaypointMatchSqrTolerance = 0.0001f;

	public readonly InterceptAttackRecord Record;

	public readonly UnitMoveToProperParams MoveParams;

	public readonly InterceptAttackDeadline Deadline = new InterceptAttackDeadline();

	[CanBeNull]
	public UnitCommandHandle MoveHandle;

	private readonly BaseUnitEntity _owner;

	[CanBeNull]
	private readonly UnitMovementAgentBase _agent;

	private readonly float _pathLength;

	private bool _speedMatchedToWindup;

	private float _remainingDistance;

	private float _measuredSpeed;

	private bool _progressSampled;

	private bool _attackerHoldTaken;

	public CustomGridNodeBase TargetNode => Record.InterceptNode;

	public BaseUnitEntity Attacker => Record.Attacker;

	private InterceptAttackRunIn([NotNull] BaseUnitEntity owner, [NotNull] InterceptAttackRecord record, [NotNull] UnitMoveToProperParams moveParams)
	{
		_owner = owner;
		_agent = owner.MaybeMovementAgent;
		Record = record;
		MoveParams = moveParams;
		_pathLength = MeasurePath(moveParams.ForcedPath);
		_remainingDistance = _pathLength;
		_measuredSpeed = float.PositiveInfinity;
	}

	private static float MeasurePath([CanBeNull] ForcedPath path)
	{
		List<Vector3> list = path?.vectorPath;
		if (list == null)
		{
			return 0f;
		}
		float num = 0f;
		for (int i = 1; i < list.Count; i++)
		{
			num += Vector3.Distance(list[i - 1], list[i]);
		}
		return num;
	}

	private static float SpeedCeiling([NotNull] BaseUnitEntity owner)
	{
		return owner.Movable.Speed.Mps * Root.WH.CombatRoot.InterceptRunInSpeedCoeff;
	}

	private static float SpeedFloor([NotNull] BaseUnitEntity owner)
	{
		return Mathf.Max(SpeedCeiling(owner) * 0.5f, owner.Movable.Speed.Mps * 1.2f);
	}

	public static bool TryIssue([NotNull] BaseUnitEntity owner, [NotNull] InterceptAttackRecord record, ref InterceptAttackRunIn slot)
	{
		if (record.DisplacesAlly)
		{
			Release(ref slot);
		}
		else
		{
			Cancel(ref slot);
		}
		ForcedPath forcedPath = InterceptAttackGeometry.BuildRunInPath(owner, record.InterceptNode);
		if (forcedPath == null)
		{
			return false;
		}
		UnitMoveToProperParams unitMoveToProperParams = new UnitMoveToProperParams(forcedPath, 0f)
		{
			SlowMotionRequired = true,
			OverrideSpeed = SpeedCeiling(owner),
			FollowPathExactly = true
		};
		unitMoveToProperParams.DisableAttackOfOpportunity.Retain();
		InterceptAttackRunIn interceptAttackRunIn = (slot = new InterceptAttackRunIn(owner, record, unitMoveToProperParams));
		interceptAttackRunIn.RetainHolds();
		try
		{
			interceptAttackRunIn.MoveHandle = owner.Commands.Run(unitMoveToProperParams);
		}
		catch
		{
			Release(ref slot);
			throw;
		}
		if (interceptAttackRunIn.MoveHandle?.Cmd != null)
		{
			return true;
		}
		if (!record.DisplacesAlly)
		{
			owner.Commands.InterruptAll((AbstractUnitCommand _) => false);
		}
		Release(ref slot);
		return false;
	}

	public static void Cancel(ref InterceptAttackRunIn slot)
	{
		InterceptAttackRunIn runIn = slot;
		if (runIn != null)
		{
			Release(ref slot);
			UnitCommandHandle moveHandle = runIn.MoveHandle;
			if (moveHandle != null && !moveHandle.IsFinished)
			{
				runIn._owner.SnapToGrid();
				runIn.MoveHandle.ForceFinishForTurnBased(AbstractUnitCommand.ResultType.Fail);
			}
			runIn._owner.Commands.InterruptAll((AbstractUnitCommand cmd) => cmd.Params == runIn.MoveParams);
		}
	}

	public static void Release(ref InterceptAttackRunIn slot)
	{
		InterceptAttackRunIn interceptAttackRunIn = slot;
		if (interceptAttackRunIn != null)
		{
			slot = null;
			interceptAttackRunIn.ReleaseHolds();
		}
	}

	public void SampleProgress()
	{
		float num = RemainingPathDistance();
		_measuredSpeed = (_progressSampled ? ((_remainingDistance - num) / RealTimeController.SystemStepDurationSeconds) : float.PositiveInfinity);
		_remainingDistance = num;
		_progressSampled = true;
	}

	private float RemainingPathDistance()
	{
		ForcedPath forcedPath = _agent?.Path;
		if (_agent == null || forcedPath != MoveParams.ForcedPath)
		{
			return _pathLength;
		}
		List<Vector3> vectorPath = forcedPath.vectorPath;
		Vector2 nextWaypoint = _agent.NextWaypoint;
		int num = -1;
		for (int i = 0; i < vectorPath.Count; i++)
		{
			if ((vectorPath[i].To2D() - nextWaypoint).sqrMagnitude < 0.0001f)
			{
				num = i;
				break;
			}
		}
		if (num < 0)
		{
			return _pathLength;
		}
		float num2 = Vector3.Distance(_owner.Position, vectorPath[num]);
		for (int j = num + 1; j < vectorPath.Count; j++)
		{
			num2 += Vector3.Distance(vectorPath[j - 1], vectorPath[j]);
		}
		return Mathf.Min(num2, _pathLength);
	}

	public float SecondsToArrive()
	{
		if (!(_agent == null))
		{
			float? overrideSpeed = MoveParams.OverrideSpeed;
			if (overrideSpeed.HasValue)
			{
				float valueOrDefault = overrideSpeed.GetValueOrDefault();
				if (!(valueOrDefault <= 0f))
				{
					float num = Mathf.Min(valueOrDefault, _measuredSpeed);
					if (num <= 0f)
					{
						return float.PositiveInfinity;
					}
					return _remainingDistance / num;
				}
			}
		}
		return 0f;
	}

	public void MatchSpeedToAttackerWindup()
	{
		if (_speedMatchedToWindup || _agent == null)
		{
			return;
		}
		float num = InterceptAttackPresentation.AttackerClipRatePerRealSecond(Attacker, Record.EnemyCmd.Animation);
		if (!(num <= 0f) && !(Game.Instance.TimeController.SlowMoTimeScale >= 1f) && !(_remainingDistance <= 0f))
		{
			bool actEventFound;
			float num2 = InterceptAttackPresentation.ClipSecondsToAct(Record.EnemyCmd.Animation, out actEventFound) / num - Record.AllyPushSeconds;
			if (actEventFound && !(num2 <= 0f))
			{
				_speedMatchedToWindup = true;
				MoveParams.OverrideSpeed = Mathf.Clamp(_remainingDistance / num2, SpeedFloor(_owner), SpeedCeiling(_owner));
				_agent.NodeLinkTraverser.OverrideSpeedMps = MoveParams.OverrideSpeed.Value;
			}
		}
	}

	private void RetainHolds()
	{
		Game.Instance.GetController<SlowMoController>()?.RequestNormalTimeFlow(_owner);
		if (!Record.EnemyCmd.SlowMotionRequired)
		{
			_attackerHoldTaken = true;
			Game.Instance.GetController<SlowMoController>()?.RequestNormalTimeFlow(Attacker);
		}
		_owner.Features.DoNotTriggerOverwatch.Retain();
		if (_agent != null)
		{
			_agent.IsCharging = true;
			_agent.NodeLinkTraverser.OverrideSpeedMps = SpeedCeiling(_owner);
		}
	}

	private void ReleaseHolds()
	{
		if (_agent != null)
		{
			_agent.IsCharging = false;
			_agent.NodeLinkTraverser.OverrideSpeedMps = 0f;
		}
		_owner.Features.DoNotTriggerOverwatch.Release();
		Game.Instance.GetController<SlowMoController>()?.ReleaseNormalTimeFlow(_owner);
		if (_attackerHoldTaken)
		{
			_attackerHoldTaken = false;
			Game.Instance.GetController<SlowMoController>()?.ReleaseNormalTimeFlow(Attacker);
		}
		else
		{
			InterceptAttackPresentation.ResetAttackerWindupSpeed(Attacker);
		}
	}
}
