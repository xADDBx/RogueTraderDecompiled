using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.Animation.Kingmaker;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components;

[AllowedOn(typeof(BlueprintAbility))]
[TypeId("c025c21f456147f79c8b48b24c5e1da3")]
public class AbilityCustomBattleDance : AbilityCustomLogic, IAbilityCustomAnimation
{
	private class Approach
	{
		public int Direction = -1;

		public ForcedPath Path;

		public bool IsFound => Direction >= 0;
	}

	private const int DirectionsCount = 4;

	public override bool IsEngageUnit => true;

	public override bool IsMoveUnit => true;

	public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper targetWrapper)
	{
		MechanicEntity target = targetWrapper.Entity;
		if (target == null)
		{
			PFLog.Default.Error("Target unit is missing");
			yield break;
		}
		MechanicEntity caster2 = context.Caster;
		if (!(caster2 is UnitEntity caster))
		{
			PFLog.Default.Error("Caster unit is missing");
			yield break;
		}
		if (caster.GetThreatHandMelee() == null)
		{
			PFLog.Default.Error("Invalid caster's weapon");
			yield break;
		}
		PrepareCaster(caster);
		List<(GraphNode node, int direction)> possibleApproachNodes = CollectPossibleApproachNodes(target);
		while (possibleApproachNodes.Count > 0 && target.IsConscious && caster.IsConscious)
		{
			Approach approach = new Approach();
			IEnumerator<AbilityDeliveryTarget> search = FindNearestApproach(caster, possibleApproachNodes, approach);
			while (search.MoveNext())
			{
				yield return search.Current;
			}
			if (!approach.IsFound)
			{
				break;
			}
			if (approach.Path != null)
			{
				IEnumerator<AbilityDeliveryTarget> move = MoveAlong(caster, approach.Path);
				while (move.MoveNext())
				{
					yield return move.Current;
				}
				if (!caster.CanMove)
				{
					break;
				}
				yield return null;
			}
			IEnumerator<AbilityDeliveryTarget> attack = new AbilityDeliverAttackWithWeapon().Deliver(context, target);
			while (attack.MoveNext())
			{
				yield return attack.Current;
			}
			possibleApproachNodes.RemoveAll(((GraphNode node, int direction) e) => e.direction == approach.Direction);
		}
	}

	public override void Cleanup(AbilityExecutionContext context)
	{
		if (context.Caster is UnitEntity { MaybeMovementAgent: { IsCharging: not false } maybeMovementAgent })
		{
			maybeMovementAgent.IsCharging = false;
		}
	}

	public UnitAnimationActionLink GetAbilityAction(BaseUnitEntity caster)
	{
		return null;
	}

	private static void PrepareCaster(UnitEntity caster)
	{
		if (caster.View.AnimationManager?.CurrentAction is UnitAnimationActionHandle unitAnimationActionHandle)
		{
			unitAnimationActionHandle.DoesNotPreventMovement = true;
		}
		else
		{
			PFLog.Default.Error("No animation handle found");
		}
		caster.View.StopMoving();
		caster.MovementAgent.IsCharging = true;
	}

	private static List<(GraphNode node, int direction)> CollectPossibleApproachNodes(MechanicEntity target)
	{
		List<(GraphNode, int)> list = new List<(GraphNode, int)>();
		foreach (CustomGridNodeBase item in target.GetOccupiedNodes().ToList())
		{
			for (int i = 0; i < 4; i++)
			{
				CustomGridNodeBase neighbourAlongDirection = item.GetNeighbourAlongDirection(i);
				if (neighbourAlongDirection != null && neighbourAlongDirection.Walkable && !neighbourAlongDirection.ContainsUnit())
				{
					list.Add((neighbourAlongDirection, i));
				}
			}
		}
		return list;
	}

	private IEnumerator<AbilityDeliveryTarget> FindNearestApproach(UnitEntity caster, List<(GraphNode node, int direction)> possibleApproachNodes, Approach approach)
	{
		PathDisposable<WarhammerPathPlayer> shortestPath = null;
		int shortestPathLen = int.MaxValue;
		foreach (var possibleApproachNode in possibleApproachNodes)
		{
			GraphNode item = possibleApproachNode.node;
			int direction = possibleApproachNode.direction;
			PathDisposable<WarhammerPathPlayer> pathDisposable = TurnBasedPathfindingService.Instance.FindPathTB_Delayed(caster.MovementAgent, item.Vector3Position, limitRangeByActionPoints: true, 1, this);
			WarhammerPathPlayer path = pathDisposable.Path;
			while (!path.IsDoneAndPostProcessed())
			{
				yield return null;
			}
			int num = (path.error ? int.MaxValue : path.LengthInCells());
			if (num < shortestPathLen)
			{
				shortestPathLen = num;
				shortestPath?.Dispose();
				shortestPath = pathDisposable;
				approach.Direction = direction;
			}
			else
			{
				pathDisposable.Dispose();
			}
			yield return null;
		}
		if (shortestPath != null)
		{
			approach.Path = ((shortestPathLen > 0) ? ForcedPath.Construct(shortestPath.Path) : null);
			shortestPath.Dispose();
		}
	}

	private static IEnumerator<AbilityDeliveryTarget> MoveAlong(UnitEntity caster, ForcedPath path)
	{
		UnitMovementAgentBase agent = caster.MovementAgent;
		List<Vector3> vectorPath = path.vectorPath;
		Vector3 destination = vectorPath[vectorPath.Count - 1];
		agent.ForcePath(path, disableApproachRadius: true);
		while (agent.IsReallyMoving)
		{
			if (!caster.CanMove)
			{
				agent.Stop();
				caster.SnapToGrid();
				yield break;
			}
			yield return null;
		}
		Vector3 position = ((caster.IsConscious && !caster.State.IsProne) ? destination : caster.Position);
		CustomGridNodeBase nearestNodeXZ = position.GetNearestNodeXZ();
		if (!WarhammerBlockManager.Instance.NodeContainsInvisibleAnyExcept(nearestNodeXZ, agent.Blocker))
		{
			caster.Position = position;
		}
		agent.Blocker.Unblock();
		agent.Blocker.BlockAtCurrentPosition();
	}
}
