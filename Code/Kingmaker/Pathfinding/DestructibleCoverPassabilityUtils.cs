using System.Collections.Concurrent;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Pathfinding;
using Pathfinding.Util;
using UnityEngine;

namespace Kingmaker.Pathfinding;

public static class DestructibleCoverPassabilityUtils
{
	public readonly struct DestructibleCoverTransition : Linecast.ICanTransitionBetweenCells
	{
		private readonly MechanicEntity _entity;

		public DestructibleCoverTransition([CanBeNull] MechanicEntity entity)
		{
			_entity = entity;
		}

		public bool CanTransitionBetweenCells(CustomGridNodeBase nodeFrom, CustomGridNodeBase nodeTo, Vector3 transitionPosition, float distanceFactor)
		{
			if (!nodeFrom.ContainsConnection(nodeTo))
			{
				return nodeFrom.IsConnectionPassableOnDestructibleCover(nodeTo, _entity);
			}
			return true;
		}
	}

	private static readonly ConcurrentDictionary<CustomGridNodeBase, float> _CoverGroundY = new ConcurrentDictionary<CustomGridNodeBase, float>();

	public static bool CanPassCovers(this MechanicEntity entity)
	{
		if (entity != null && !entity.IsDisposed)
		{
			return entity.Features.CanPassThroughDestructibleCovers;
		}
		return false;
	}

	public static bool IsDestructibleCoverCell(this CustomGridNodeBase node)
	{
		if (node != null && !node.Walkable)
		{
			return node.Tag == 30;
		}
		return false;
	}

	public static float GetHeightGap(this CustomGridNodeBase node, CustomGridNodeBase other)
	{
		var (otherBottom, otherTop) = other.GetHeightSpan();
		return node.GetHeightGap(otherBottom, otherTop);
	}

	public static float GetHeightGap(this CustomGridNodeBase node, float height)
	{
		return node.GetHeightGap(height, height);
	}

	private static float GetHeightGap(this CustomGridNodeBase node, float otherBottom, float otherTop)
	{
		var (num, num2) = node.GetHeightSpan();
		return Mathf.Max(0f, Mathf.Max(num - otherTop, otherBottom - num2));
	}

	private static (float Bottom, float Top) GetHeightSpan(this CustomGridNodeBase node)
	{
		float y = node.Vector3Position.y;
		float groundY = node.GetGroundY();
		return (Bottom: Mathf.Min(y, groundY), Top: Mathf.Max(y, groundY));
	}

	private static float GetGroundY(this CustomGridNodeBase node)
	{
		if (!node.TryGetCoverGroundY(out var groundY))
		{
			return node.Vector3Position.y;
		}
		return groundY;
	}

	private static bool TryGetCoverGroundY(this CustomGridNodeBase node, out float groundY)
	{
		groundY = 0f;
		if (node.IsDestructibleCoverCell())
		{
			return _CoverGroundY.TryGetValue(node, out groundY);
		}
		return false;
	}

	public static void RecordCoverGroundY(Bounds bounds, float groundY)
	{
		if (!AstarPath.active)
		{
			return;
		}
		NavGraph[] graphs = AstarPath.active.data.graphs;
		for (int i = 0; i < graphs.Length; i++)
		{
			if (!(graphs[i] is CustomGridGraph customGridGraph))
			{
				continue;
			}
			List<GraphNode> nodesInRegion = customGridGraph.GetNodesInRegion(bounds);
			foreach (GraphNode item in nodesInRegion)
			{
				_CoverGroundY[(CustomGridNodeBase)item] = groundY;
			}
			ListPool<GraphNode>.Release(nodesInRegion);
		}
	}

	public static void ClearCoverGroundY()
	{
		_CoverGroundY.Clear();
	}

	[CanBeNull]
	public static DestructibleEntity GetDestructibleCover(this CustomGridNodeBase node)
	{
		if (!node.IsDestructibleCoverCell())
		{
			return null;
		}
		return DestructibleEntity.FindByNode(node);
	}

	public static bool CanEnterUnwalkableNode(this MechanicEntity entity, [CanBeNull] CustomGridNodeBase node)
	{
		if (entity.CanPassCovers())
		{
			return node.IsDestructibleCoverCell();
		}
		return false;
	}

	public static bool TryGetWalkableCoverNodeFor(MechanicEntity entity, Vector3 position, out CustomGridNodeBase coverNode)
	{
		coverNode = null;
		if (!entity.CanPassCovers())
		{
			return false;
		}
		CustomGridNodeBase nearestNodeXZUnwalkable = position.GetNearestNodeXZUnwalkable();
		if (nearestNodeXZUnwalkable == null || !entity.CanEnterUnwalkableNode(nearestNodeXZUnwalkable) || !nearestNodeXZUnwalkable.ContainsPoint(position))
		{
			return false;
		}
		coverNode = nearestNodeXZUnwalkable;
		return true;
	}

	public static Vector3 GetStandPosition(this CustomGridNodeBase node, MechanicEntity entity)
	{
		Vector3 vector3Position = node.Vector3Position;
		if (!node.IsDestructibleCoverCell())
		{
			return vector3Position;
		}
		vector3Position.y = GetCoverGroundY(node, entity) ?? entity.Position.y;
		return vector3Position;
	}

	private static float? GetCoverGroundY(CustomGridNodeBase node, MechanicEntity entity)
	{
		float? result = null;
		foreach (CustomGridNodeBase node2 in GridAreaHelper.GetNodes(node, entity.SizeRect, entity.Forward))
		{
			if (node2.TryGetCoverGroundY(out var groundY) && (!result.HasValue || groundY < result.Value))
			{
				result = groundY;
			}
		}
		return result;
	}

	public static bool IsConnectionPassableOnDestructibleCover(this CustomGridNodeBase from, [CanBeNull] CustomGridNodeBase to, [CanBeNull] MechanicEntity entity)
	{
		if (from == null || to == null || !entity.CanPassCovers())
		{
			return false;
		}
		if (from.Walkable && to.Walkable)
		{
			return false;
		}
		if (from.IsConnectionCut(to, out var _))
		{
			return false;
		}
		if (from.Walkable || from.IsDestructibleCoverCell())
		{
			if (!to.Walkable)
			{
				return to.IsDestructibleCoverCell();
			}
			return true;
		}
		return false;
	}

	public static void GroundPassableCoverCellsHeight(List<GraphNode> pathNodes, List<Vector3> pathPositions, float? fallbackGroundY = null)
	{
		float num = fallbackGroundY ?? float.NaN;
		for (int i = 0; i < pathNodes.Count; i++)
		{
			if (pathNodes[i].Walkable)
			{
				num = pathPositions[i].y;
				break;
			}
		}
		if (float.IsNaN(num))
		{
			return;
		}
		for (int j = 0; j < pathNodes.Count; j++)
		{
			if (pathNodes[j].Walkable)
			{
				num = pathPositions[j].y;
				continue;
			}
			Vector3 value = pathPositions[j];
			value.y = num;
			pathPositions[j] = value;
		}
	}
}
