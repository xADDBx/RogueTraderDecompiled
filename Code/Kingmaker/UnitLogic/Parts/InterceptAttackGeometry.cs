using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.Covers;
using Pathfinding;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Parts;

public static class InterceptAttackGeometry
{
	public const int MaxDisplacementInCells = 16;

	private const int MaxApproachRadiusInCells = 2;

	private const int MaxRunInPathfindsPerPass = 3;

	private const int MaxInterceptRadiusAroundAttackerInCells = 3;

	private const float UnlimitedPathLength = -1f;

	[CanBeNull]
	public static CustomGridNodeBase FindDisplacementInterceptNode([NotNull] BaseUnitEntity owner, [NotNull] AbilityData ability, [NotNull] BaseUnitEntity attacker, [NotNull] BaseUnitEntity ally)
	{
		CustomGridNodeBase customGridNodeBase = FindAllyCellInterceptNode(owner, ability, attacker, ally, aimMovesToOwner: true);
		if (customGridNodeBase != null && FindDisplacementNode(ally, customGridNodeBase) != null)
		{
			return customGridNodeBase;
		}
		return null;
	}

	[CanBeNull]
	public static CustomGridNodeBase FindInterceptNodeAroundAttacker([NotNull] BaseUnitEntity owner, [NotNull] AbilityData ability, [NotNull] BaseUnitEntity attacker, [NotNull] BaseUnitEntity ally)
	{
		CustomGridNode currentUnwalkableNode = ally.CurrentUnwalkableNode;
		if (currentUnwalkableNode.Walkable && CanAttackerHitOwnerAt(owner, ability, currentUnwalkableNode) && owner.CanStandHere(currentUnwalkableNode))
		{
			return currentUnwalkableNode;
		}
		int radius = Mathf.Clamp(ability.RangeCells, 1, 3);
		CustomGridNodeBase result = null;
		int num = int.MaxValue;
		foreach (CustomGridNodeBase item in GridAreaHelper.GetNodesSpiralAround(attacker.CurrentUnwalkableNode, owner.SizeRect, radius))
		{
			int num2 = item.CellDistanceTo(currentUnwalkableNode);
			if (num2 < num && item.Walkable && CanAttackerHitOwnerAt(owner, ability, item) && owner.CanStandHere(item))
			{
				result = item;
				num = num2;
			}
		}
		return result;
	}

	[CanBeNull]
	public static CustomGridNodeBase FindDisplacementNode([NotNull] BaseUnitEntity unit, [NotNull] CustomGridNodeBase reservedNode, [CanBeNull] HashSet<CustomGridNodeBase> forbiddenNodes = null)
	{
		return FindDisplacementNode(unit, reservedNode, forbiddenNodes, cellInsideForbiddenIsAcceptable: true);
	}

	[CanBeNull]
	public static CustomGridNodeBase FindDisplacementNodeOutside([NotNull] BaseUnitEntity unit, [NotNull] CustomGridNodeBase reservedNode, [CanBeNull] HashSet<CustomGridNodeBase> forbiddenNodes)
	{
		return FindDisplacementNode(unit, reservedNode, forbiddenNodes, cellInsideForbiddenIsAcceptable: false);
	}

	[CanBeNull]
	private static CustomGridNodeBase FindDisplacementNode([NotNull] BaseUnitEntity unit, [NotNull] CustomGridNodeBase reservedNode, [CanBeNull] HashSet<CustomGridNodeBase> forbiddenNodes, bool cellInsideForbiddenIsAcceptable)
	{
		Vector3 position = unit.Position;
		IntRect sizeRect = unit.SizeRect;
		Vector3 forward = unit.Forward;
		CustomGridNodeBase nearestNodeXZ = position.GetNearestNodeXZ();
		if (nearestNodeXZ == null)
		{
			return null;
		}
		int direction = CustomGraphHelper.GuessDirection(forward);
		UnitPartRestrictedToArea optional = unit.GetOptional<UnitPartRestrictedToArea>();
		UnitPartRestrictedToArea unitPartRestrictedToArea = ((optional != null && optional.IsRestricting && optional.IsFootprintInside()) ? optional : null);
		IEnumerable<CustomGridNodeBase> nodesSpiralAround = GridAreaHelper.GetNodesSpiralAround(unit.CurrentUnwalkableNode, sizeRect, 16);
		CustomGridNodeBase customGridNodeBase = null;
		foreach (CustomGridNodeBase item in nodesSpiralAround)
		{
			if ((!cellInsideForbiddenIsAcceptable && forbiddenNodes != null && forbiddenNodes.Contains(item)) || !item.Walkable || !IsPushInRange(position, item) || (unitPartRestrictedToArea != null && !unitPartRestrictedToArea.IsCellAllowed(item, sizeRect, direction)) || !unit.CanStandHere(item))
			{
				continue;
			}
			NodeList footprint = GridAreaHelper.GetNodes(item, sizeRect, forward);
			if (!footprint.Contains(reservedNode) && IsPushLineClear(position, nearestNodeXZ, item))
			{
				if (cellInsideForbiddenIsAcceptable && customGridNodeBase == null)
				{
					customGridNodeBase = item;
				}
				if (!IsInsideForbiddenCells(in footprint, forbiddenNodes))
				{
					return item;
				}
			}
		}
		return customGridNodeBase;
	}

	public static void CollectScatterFan([NotNull] AbilityData ability, [CanBeNull] TargetWrapper target, [NotNull] HashSet<CustomGridNodeBase> nodesToFill)
	{
		if (!ability.IsScatter || target == null)
		{
			return;
		}
		CustomGridNodeBase casterNode = ability.GetBestShootingPositionForDesiredPosition(target);
		if (casterNode == null)
		{
			return;
		}
		CustomGridNodeBase customGridNodeBase = ((!target.HasEntity) ? target.Point.GetNearestNodeXZUnwalkable() : (target.Entity.GetOccupiedNodes().FirstOrDefault((CustomGridNodeBase node) => LosCalculations.GetDirectLos(casterNode.Vector3Position, node.Vector3Position)) ?? target.Point.GetNearestNodeXZUnwalkable()));
		if (customGridNodeBase == null)
		{
			return;
		}
		CustomGridNodeBase customGridNodeBase2 = (ability.UseBestShootingPosition ? LosCalculations.GetBestShootingNode(casterNode, default(IntRect), customGridNodeBase, default(IntRect)) : casterNode);
		if (customGridNodeBase2 == null || customGridNodeBase2 == customGridNodeBase)
		{
			return;
		}
		List<CustomGridNodeBase>[] array = GridPatterns.CalcScatterShot(customGridNodeBase2, customGridNodeBase, ability.RangeCells);
		for (int i = 0; i < array.Length; i++)
		{
			foreach (CustomGridNodeBase item in array[i])
			{
				nodesToFill.Add(item);
			}
		}
	}

	[CanBeNull]
	public static CustomGridNodeBase FindAllyCellInterceptNode([NotNull] BaseUnitEntity owner, [NotNull] AbilityData ability, [NotNull] BaseUnitEntity attacker, [NotNull] BaseUnitEntity ally, bool aimMovesToOwner)
	{
		CustomGridNodeBase innerNodeNearestToTarget = ally.GetInnerNodeNearestToTarget(attacker.CurrentUnwalkableNode.Vector3Position);
		if (innerNodeNearestToTarget == null || !innerNodeNearestToTarget.Walkable || (aimMovesToOwner && !CanAttackerHitOwnerAt(owner, ability, innerNodeNearestToTarget)))
		{
			return null;
		}
		return innerNodeNearestToTarget;
	}

	public static OrientedPatternData GetPatternAimedAtOwner([NotNull] BaseUnitEntity owner, [NotNull] AbilityData ability, [NotNull] BaseUnitEntity attacker, [NotNull] CustomGridNodeBase interceptNode)
	{
		return ability.GetPattern(new TargetWrapper(interceptNode.Vector3Position, owner.Orientation, owner), attacker.Position);
	}

	public static bool TryFindPatternEscape([NotNull] BaseUnitEntity ally, [NotNull] CustomGridNodeBase interceptNode, [NotNull] HashSet<CustomGridNodeBase> patternNodes, out float pushSeconds)
	{
		CustomGridNodeBase customGridNodeBase = FindDisplacementNodeOutside(ally, interceptNode, patternNodes);
		if (customGridNodeBase == null)
		{
			pushSeconds = 0f;
			return false;
		}
		pushSeconds = UnitPartForceMove.SlideSeconds(Vector3.Distance(ally.Position, customGridNodeBase.Vector3Position));
		return true;
	}

	public static void CollectAlliesUnderPattern([NotNull] BaseUnitEntity owner, OrientedPatternData pattern, [NotNull] List<BaseUnitEntity> allies)
	{
		foreach (MechanicEntity allUnit in Game.Instance.TurnController.AllUnits)
		{
			if (allUnit is BaseUnitEntity baseUnitEntity && baseUnitEntity != owner && !baseUnitEntity.IsDeadOrUnconscious && owner.IsAlly(baseUnitEntity) && AoEPatternHelper.WouldTargetEntity(pattern, baseUnitEntity))
			{
				allies.Add(baseUnitEntity);
			}
		}
		allies.Sort((BaseUnitEntity a, BaseUnitEntity b) => CompareByDistanceToOwner(owner, a, b));
	}

	private static int CompareByDistanceToOwner([NotNull] BaseUnitEntity owner, [NotNull] BaseUnitEntity a, [NotNull] BaseUnitEntity b)
	{
		int num = owner.DistanceToInCells(a).CompareTo(owner.DistanceToInCells(b));
		if (num != 0)
		{
			return num;
		}
		CustomGridNode currentUnwalkableNode = a.CurrentUnwalkableNode;
		CustomGridNode currentUnwalkableNode2 = b.CurrentUnwalkableNode;
		int num2 = currentUnwalkableNode.XCoordinateInGrid.CompareTo(currentUnwalkableNode2.XCoordinateInGrid);
		if (num2 != 0)
		{
			return num2;
		}
		int num3 = currentUnwalkableNode.ZCoordinateInGrid.CompareTo(currentUnwalkableNode2.ZCoordinateInGrid);
		if (num3 == 0)
		{
			return string.CompareOrdinal(a.UniqueId, b.UniqueId);
		}
		return num3;
	}

	[CanBeNull]
	public static ForcedPath BuildRunInPath([NotNull] BaseUnitEntity owner, [NotNull] CustomGridNodeBase interceptNode)
	{
		UnitMovementAgentBase maybeMovementAgent = owner.MaybeMovementAgent;
		if (maybeMovementAgent == null)
		{
			return null;
		}
		return FindRunInPath(owner, maybeMovementAgent, interceptNode, tailReachesAlly: true) ?? FindRunInPath(owner, maybeMovementAgent, interceptNode, tailReachesAlly: false);
	}

	[CanBeNull]
	private static ForcedPath FindRunInPath([NotNull] BaseUnitEntity owner, [NotNull] UnitMovementAgentBase agent, [NotNull] CustomGridNodeBase interceptNode, bool tailReachesAlly)
	{
		Vector3 position = owner.Position;
		CustomGridNode currentUnwalkableNode = owner.CurrentUnwalkableNode;
		List<CustomGridNodeBase> value;
		using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			List<GraphNode> value2;
			using (CollectionPool<List<GraphNode>, GraphNode>.Get(out value2))
			{
				foreach (CustomGridNodeBase item in GridAreaHelper.GetNodesSpiralAround(interceptNode, owner.SizeRect, 2))
				{
					if (item.Walkable)
					{
						value2.Clear();
						if (TryAppendApproachTail(value2, item, interceptNode) == tailReachesAlly)
						{
							value.Add(item);
						}
					}
				}
				SortByDistanceTo(value, currentUnwalkableNode);
				int num = 0;
				foreach (CustomGridNodeBase item2 in value)
				{
					if (num >= 3)
					{
						break;
					}
					value2.Clear();
					if (tailReachesAlly)
					{
						TryAppendApproachTail(value2, item2, interceptNode);
					}
					if (!owner.CanStandHere(item2))
					{
						continue;
					}
					num++;
					WarhammerPathPlayer warhammerPathPlayer = TurnBasedPathfindingService.Instance.FindPathTB_Blocking(agent, position, item2.Vector3Position, -1f, ignoreThreateningAreaCost: true, ignoreBlockers: true);
					using (PathDisposable<WarhammerPathPlayer>.Get(warhammerPathPlayer, owner))
					{
						if (!warhammerPathPlayer.error && warhammerPathPlayer.CompleteState == PathCompleteState.Complete && warhammerPathPlayer.path.Count != 0)
						{
							List<GraphNode> path = warhammerPathPlayer.path;
							if (path[path.Count - 1] == item2)
							{
								value2.InsertRange(0, warhammerPathPlayer.path);
								goto IL_0155;
							}
						}
					}
					continue;
					IL_0155:
					int num2 = value2.IndexOf(interceptNode);
					if (num2 >= 0)
					{
						value2.RemoveRange(num2 + 1, value2.Count - num2 - 1);
						return ForcedPath.Construct(value2);
					}
				}
			}
		}
		return null;
	}

	private static void SortByDistanceTo([NotNull] List<CustomGridNodeBase> approachNodes, [NotNull] CustomGridNodeBase originNode)
	{
		for (int i = 1; i < approachNodes.Count; i++)
		{
			CustomGridNodeBase customGridNodeBase = approachNodes[i];
			int num = customGridNodeBase.CellDistanceTo(originNode);
			int num2 = i - 1;
			while (num2 >= 0 && approachNodes[num2].CellDistanceTo(originNode) > num)
			{
				approachNodes[num2 + 1] = approachNodes[num2];
				num2--;
			}
			approachNodes[num2 + 1] = customGridNodeBase;
		}
	}

	private static bool TryAppendApproachTail([NotNull] List<GraphNode> nodes, [NotNull] CustomGridNodeBase approachNode, [NotNull] CustomGridNodeBase interceptNode)
	{
		if (!(approachNode.Graph is CustomGridGraph customGridGraph) || interceptNode.Graph != approachNode.Graph)
		{
			return false;
		}
		int num = approachNode.XCoordinateInGrid;
		int num2 = approachNode.ZCoordinateInGrid;
		CustomGridNodeBase customGridNodeBase = approachNode;
		while (num != interceptNode.XCoordinateInGrid || num2 != interceptNode.ZCoordinateInGrid)
		{
			num += Mathf.Clamp(interceptNode.XCoordinateInGrid - num, -1, 1);
			num2 += Mathf.Clamp(interceptNode.ZCoordinateInGrid - num2, -1, 1);
			CustomGridNodeBase node = customGridGraph.GetNode(num, num2);
			if (node == null || !node.Walkable || !customGridNodeBase.ContainsConnection(node))
			{
				return false;
			}
			nodes.Add(node);
			customGridNodeBase = node;
		}
		return true;
	}

	private static bool CanAttackerHitOwnerAt([NotNull] BaseUnitEntity owner, [NotNull] AbilityData ability, [NotNull] CustomGridNodeBase node)
	{
		return ability.CanTarget(new TargetWrapper(node.Vector3Position, owner.Orientation, owner));
	}

	private static bool IsInsideForbiddenCells(in NodeList footprint, [CanBeNull] HashSet<CustomGridNodeBase> forbiddenNodes)
	{
		if (forbiddenNodes == null || forbiddenNodes.Count == 0)
		{
			return false;
		}
		foreach (CustomGridNodeBase item in footprint)
		{
			if (forbiddenNodes.Contains(item))
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsPushLineClear(Vector3 unitPosition, [NotNull] CustomGridNodeBase lineOrigin, [NotNull] CustomGridNodeBase candidate)
	{
		Linecast.LinecastGrid(lineOrigin.Graph, unitPosition, candidate.Vector3Position, lineOrigin, out var hit, ref Linecast.HasConnectionTransition.Instance);
		return hit.node == candidate;
	}

	private static bool IsPushInRange(Vector3 unitPosition, [NotNull] CustomGridNodeBase candidate)
	{
		return Mathf.RoundToInt((candidate.Vector3Position - unitPosition).magnitude / GraphParamsMechanicsCache.GridCellSize) <= 16;
	}
}
