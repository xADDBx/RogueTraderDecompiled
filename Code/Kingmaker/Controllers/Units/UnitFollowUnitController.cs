using System;
using System.Linq;
using Code.Visual.Animation;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.Controllers.Units;

public class UnitFollowUnitController : BaseUnitController
{
	protected override void TickOnUnit(AbstractUnitEntity unit)
	{
		UnitPartFollowedByUnits optional = unit.GetOptional<UnitPartFollowedByUnits>();
		if (optional == null)
		{
			return;
		}
		foreach (AbstractUnitEntity activeFollower in optional.GetActiveFollowers())
		{
			if (!activeFollower.IsInGame || !activeFollower.CanMoveWithoutCutsceneAffect)
			{
				continue;
			}
			UnitPartFollowUnit optional2 = activeFollower.GetOptional<UnitPartFollowUnit>();
			if (optional2 != null && (optional2.FollowWhileCutscene || activeFollower.CutsceneControlledUnit?.GetCurrentlyActive() == null) && (!activeFollower.IsInCombat || !optional2.Leader.IsInCombat))
			{
				FollowerAction? followerAction = optional.GetFollowerAction(activeFollower);
				if (followerAction.HasValue)
				{
					Tick(activeFollower, followerAction.Value, optional2);
				}
			}
		}
	}

	private static void Tick(AbstractUnitEntity unit, FollowerAction action, UnitPartFollowUnit followerPart)
	{
		BaseUnitEntity leader = followerPart.Leader;
		Vector3 position = action.Position;
		UnitMoveTo currentMoveTo = unit.Commands.CurrentMoveTo;
		bool alwaysRun = followerPart.AlwaysRun;
		if (currentMoveTo != null)
		{
			HandleMoveCommand(unit, currentMoveTo, leader, alwaysRun);
		}
		if (unit is BaseUnitEntity baseUnitEntity && baseUnitEntity.Faction.AttackFactions.Any())
		{
			if (leader.IsInCombat && !unit.IsInCombat)
			{
				baseUnitEntity.CombatState.JoinCombat();
				if (baseUnitEntity.CombatGroup.Group != leader.CombatGroup.Group)
				{
					baseUnitEntity.CombatGroup.Group.IsFollowingUnitInCombat = true;
				}
			}
			if (!leader.IsInCombat && leader.LifeState.IsConscious && unit.IsInCombat)
			{
				baseUnitEntity.CombatState.LeaveCombat();
				if (baseUnitEntity.CombatGroup.Group != leader.CombatGroup.Group)
				{
					baseUnitEntity.CombatGroup.Group.IsFollowingUnitInCombat = false;
				}
			}
		}
		if (!unit.IsInCombat && !unit.Commands.IsTraversingLink && ShouldAct(unit, position))
		{
			RunAction(unit, action, alwaysRun);
		}
	}

	public static void RunAction(AbstractUnitEntity unit, FollowerAction action, bool alwaysRun, Action<UnitCommandHandle> commandCallback = null)
	{
		float? orientation = action.Orientation;
		if (action.Type == FollowerActionType.Teleport)
		{
			Teleport(unit, action.Position, orientation);
		}
		else
		{
			Move(unit, action.Position, orientation, alwaysRun, commandCallback);
		}
	}

	private static bool ShouldAct(AbstractUnitEntity follower, Vector3 desiredPosition)
	{
		float repathDistance = follower.GetOptional<UnitPartFollowUnit>()?.FollowingSettings?.m_RepathDistance ?? Game.Instance.BlueprintRoot.Formations.FollowersFormation.RepathDistance;
		UnitMoveTo currentMoveTo = follower.Commands.CurrentMoveTo;
		if (currentMoveTo != null)
		{
			if (currentMoveTo.IsStarted && !currentMoveTo.IsFinished && !follower.View.MovementAgent.WantsToMove)
			{
				return true;
			}
			return IsFarOrOnOtherLevel(currentMoveTo.ApproachPoint, desiredPosition, repathDistance);
		}
		return IsFarOrOnOtherLevel(follower.Position, desiredPosition, repathDistance);
	}

	private static bool IsFarOrOnOtherLevel(Vector3 from, Vector3 to, float repathDistance)
	{
		if (!(GeometryUtils.SqrDistance2D(from, to) > repathDistance * repathDistance))
		{
			return Mathf.Abs(from.y - to.y) > Mathf.Max(repathDistance, GraphParamsMechanicsCache.MaxClimb);
		}
		return true;
	}

	private static void HandleMoveCommand(AbstractUnitEntity unit, UnitMoveTo move, BaseUnitEntity leader, bool alwaysRun)
	{
		if (move.Result == AbstractUnitCommand.ResultType.Interrupt || !(unit.Movable.CurrentSpeedMps < leader.Movable.CurrentSpeedMps))
		{
			return;
		}
		UnitPartFollowUnit optional = unit.GetOptional<UnitPartFollowUnit>();
		if (optional == null || !optional.CanBeSlowerThanLeader)
		{
			move.Params.OverrideSpeed = leader.Movable.CurrentSpeedMps;
			if (alwaysRun)
			{
				move.Params.OverrideSpeed *= 1.2f;
			}
		}
	}

	private static void Teleport(AbstractUnitEntity unit, Vector3 targetPoint, float? orientation)
	{
		unit.Position = targetPoint;
		if (orientation.HasValue)
		{
			unit.DesiredOrientation = orientation.Value;
		}
		EntityFader entityFader = unit.View?.Fader;
		if ((bool)entityFader)
		{
			entityFader.Visible = false;
			entityFader.FastForward();
			entityFader.Visible = unit.View.IsVisible;
		}
	}

	private static void Move(AbstractUnitEntity unit, Vector3 targetPoint, float? orientation, bool canRun, Action<UnitCommandHandle> commandCallback = null)
	{
		RealTimePathfindingService.Instance.FindPathRT_Delayed(unit.MovementAgent, targetPoint, 0.1f, 1, delegate(ForcedPath path)
		{
			if (path.error)
			{
				PFLog.Pathfinding.Warning($"An error path was returned. Unit {unit} will teleport to target point {targetPoint}");
				Teleport(unit, targetPoint, orientation);
			}
			else
			{
				UnitMoveToParams unitMoveToParams = new UnitMoveToParams(path, targetPoint, 0.1f)
				{
					Orientation = orientation
				};
				if (canRun)
				{
					unitMoveToParams.MovementType = WalkSpeedType.Run;
				}
				UnitCommandHandle obj = unit.Commands.Run(unitMoveToParams);
				commandCallback?.Invoke(obj);
			}
		});
	}
}
