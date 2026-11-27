using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;
using Pathfinding.Util;
using UnityEngine;

namespace Kingmaker.Pathfinding;

public static class WarhammerPathHelper
{
	private const float PathStartMaxDeltaY = 1f;

	private static readonly float PathStartMaxDeltaXZ = 2.Cells().Meters;

	public static bool StartsNear(ForcedPath path, Vector3 position)
	{
		if (path.vectorPath.Count == 0)
		{
			return true;
		}
		Vector3 a = path.vectorPath[0];
		if (Mathf.Abs(a.y - position.y) <= 1f)
		{
			return GeometryUtils.SqrDistance2D(a, position) <= PathStartMaxDeltaXZ * PathStartMaxDeltaXZ;
		}
		return false;
	}

	public static ForcedPath ConstructPathTo(Vector3 to, Dictionary<GraphNode, WarhammerPathPlayerCell> pathData)
	{
		return ConstructPathTo(ObstacleAnalyzer.GetNearestNode(to).node, pathData);
	}

	public static ForcedPath ConstructPathTo(GraphNode node, Dictionary<GraphNode, WarhammerPathPlayerCell> pathData)
	{
		List<GraphNode> list = global::Pathfinding.Util.ListPool<GraphNode>.Claim();
		List<Vector3> list2 = global::Pathfinding.Util.ListPool<Vector3>.Claim();
		GraphNode graphNode = node;
		while (graphNode != null && pathData.ContainsKey(graphNode))
		{
			list.Add(graphNode);
			list2.Add((Vector3)graphNode.position);
			graphNode = pathData[graphNode].ParentNode;
		}
		list.Reverse();
		list2.Reverse();
		DestructibleCoverPassabilityUtils.GroundPassableCoverCellsHeight(list, list2);
		ForcedPath result = ForcedPath.Construct(list2, list);
		global::Pathfinding.Util.ListPool<GraphNode>.Release(list);
		global::Pathfinding.Util.ListPool<Vector3>.Release(list2);
		return result;
	}

	public static ForcedPath ConstructTrimmedTraversablePath(WarhammerPathPlayer path, UnitMovementAgentBase agent)
	{
		path.OverrideBlockMode(agent.Unit ? agent.Unit.BlockMode : path.PathBlockMode);
		int i;
		for (i = 0; i < path.path.Count && path.CanTraverse(path.path[i]); i++)
		{
		}
		return ForcedPath.Construct(path.path.GetRange(0, i));
	}

	[CanBeNull]
	public static ForcedPath ConstructPathTrimmedByLength(WarhammerPathPlayer path, BaseUnitEntity unit, float maxLength)
	{
		if (path.CompleteState != PathCompleteState.Complete)
		{
			return null;
		}
		WarhammerPathPlayerCell[] calculatedPath = path.CalculatedPath;
		if (calculatedPath == null)
		{
			return null;
		}
		int num = 0;
		int num2 = Mathf.Min(path.path.Count, calculatedPath.Length);
		for (int i = 0; i < num2 && !(calculatedPath[i].Length > maxLength); i++)
		{
			if (calculatedPath[i].IsCanStand && unit.CanStandHere(path.path[i]))
			{
				num = i + 1;
			}
		}
		if (num <= 1)
		{
			return null;
		}
		return ForcedPath.Construct(path.path.GetRange(0, num));
	}

	public static ForcedPath ConstructPathTo(Vector3 to, Dictionary<GraphNode, WarhammerPathAiCell> pathData)
	{
		return ConstructPathTo(ObstacleAnalyzer.GetNearestNode(to).node, pathData);
	}

	public static ForcedPath ConstructPathTo(GraphNode node, Dictionary<GraphNode, WarhammerPathAiCell> pathData)
	{
		List<GraphNode> list = global::Pathfinding.Util.ListPool<GraphNode>.Claim();
		List<Vector3> list2 = global::Pathfinding.Util.ListPool<Vector3>.Claim();
		GraphNode graphNode = node;
		while (graphNode != null && pathData.ContainsKey(graphNode))
		{
			list.Add(graphNode);
			list2.Add((Vector3)graphNode.position);
			graphNode = pathData[graphNode].ParentNode;
		}
		list.Reverse();
		list2.Reverse();
		DestructibleCoverPassabilityUtils.GroundPassableCoverCellsHeight(list, list2);
		ForcedPath result = ForcedPath.Construct(list2, list);
		global::Pathfinding.Util.ListPool<GraphNode>.Release(list);
		global::Pathfinding.Util.ListPool<Vector3>.Release(list2);
		return result;
	}
}
