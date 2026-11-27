using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility.CodeTimer;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.Pathfinding;

public static class GridAreaHelper
{
	private readonly struct OffsetsKey : IEquatable<OffsetsKey>
	{
		public readonly IntRect Rect;

		public readonly int Direction;

		public OffsetsKey(IntRect rect, int direction)
		{
			Rect = rect;
			Direction = direction;
		}

		public bool Equals(OffsetsKey other)
		{
			if (Rect == other.Rect)
			{
				return Direction == other.Direction;
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (obj is OffsetsKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(Rect, Direction);
		}
	}

	private static readonly StaticCache<OffsetsKey, PatternGridData> NodeOffsets = new StaticCache<OffsetsKey, PatternGridData>(CalcOffsets);

	private static readonly StaticCache<OffsetsKey, PatternGridData> NodeBorderOffsets = new StaticCache<OffsetsKey, PatternGridData>(CalcBorderOffsets);

	private const int DiagonalDirectionsOffset = 4;

	private static readonly ThreadLocal<HashSet<Vector2Int>> RectCache = new ThreadLocal<HashSet<Vector2Int>>(() => new HashSet<Vector2Int>());

	public static Int2 GetNearestNodeCoords(this Vector3 position)
	{
		return ObstacleAnalyzer.GetNearestNodeCoords(position);
	}

	[CanBeNull]
	public static CustomGridNodeBase GetNearestNodeXZ(this Vector3 position)
	{
		return (CustomGridNodeBase)ObstacleAnalyzer.GetNearestNode(position, null, ObstacleAnalyzer.DefaultXZConstraint).node;
	}

	[CanBeNull]
	public static CustomGridNodeBase GetNearestNodeXZUnwalkable(this Vector3 position)
	{
		return ObstacleAnalyzer.GetNearestNodeXZUnwalkable(position);
	}

	[CanBeNull]
	public static CustomGridNodeBase GetNearestNodeXZ(this Vector3 position, [CanBeNull] MechanicEntity entity)
	{
		if (!DestructibleCoverPassabilityUtils.TryGetWalkableCoverNodeFor(entity, position, out var coverNode))
		{
			return position.GetNearestNodeXZ();
		}
		return coverNode;
	}

	public static Int2 GetNearestNodeCoords(this MechanicEntity entity)
	{
		return entity.Position.GetNearestNodeCoords();
	}

	[CanBeNull]
	public static CustomGridNodeBase GetNearestNodeXZ(this MechanicEntity entity)
	{
		return entity.Position.GetNearestNodeXZ(entity);
	}

	public static CustomGridNodeBase GetInnerNodeNearestToTarget(this MechanicEntity unit, Vector3 targetPosition)
	{
		return GetInnerNodeNearestToTarget(unit.GetOccupiedNodes(), targetPosition);
	}

	public static CustomGridNodeBase GetInnerNodeNearestToTarget(this MechanicEntity unit, CustomGridNodeBase origin, Vector3 targetPosition)
	{
		return GetInnerNodeNearestToTarget(GetNodes(origin, unit.SizeRect), targetPosition);
	}

	public static CustomGridNodeBase GetOuterNodeNearestToTarget(this MechanicEntity unit, Vector3 targetPosition)
	{
		return unit.GetOuterNodeNearestToTarget(unit.CurrentUnwalkableNode, targetPosition);
	}

	public static CustomGridNodeBase GetOuterNodeNearestToTarget(this MechanicEntity unit, CustomGridNodeBase origin, Vector3 targetPosition)
	{
		CustomGridNodeBase innerNodeNearestToTarget = GetInnerNodeNearestToTarget(GetNodes(origin, unit.SizeRect), targetPosition);
		Vector3 normalized = (targetPosition - innerNodeNearestToTarget.Vector3Position).normalized;
		return (innerNodeNearestToTarget.Vector3Position + normalized * 1.Cells().Meters).GetNearestNodeXZUnwalkable();
	}

	public static IEnumerable<CustomGridNodeBase> GetSortedNodesByDistanceToTarget(this MechanicEntity unit, CustomGridNodeBase origin, Vector3 targetPosition)
	{
		return from node in GetNodes(origin, unit.SizeRect)
			orderby (targetPosition - node.Vector3Position).magnitude
			select node;
	}

	private static CustomGridNodeBase GetInnerNodeNearestToTarget(NodeList nodes, Vector3 target)
	{
		float num = float.MaxValue;
		CustomGridNodeBase result = null;
		foreach (CustomGridNodeBase item in nodes)
		{
			float sqrMagnitude = (item.Vector3Position - target).sqrMagnitude;
			if (sqrMagnitude < num)
			{
				num = sqrMagnitude;
				result = item;
			}
		}
		return result;
	}

	public static bool IsUnitPositionContainsNode(this MechanicEntity unit, Vector3 desiredPosition, CustomGridNodeBase targetMode)
	{
		return GetNodes(desiredPosition, unit.SizeRect).Contains(targetMode);
	}

	public static NodeList GetNodes(Vector3 position, IntRect rect)
	{
		CustomGridNodeBase nearestNodeXZUnwalkable = position.GetNearestNodeXZUnwalkable();
		if (nearestNodeXZUnwalkable != null)
		{
			return GetNodes(nearestNodeXZUnwalkable, rect);
		}
		return NodeList.Empty;
	}

	public static NodeList GetNodes(Vector3 position, IntRect rect, Vector3 forward)
	{
		CustomGridNodeBase nearestNodeXZUnwalkable = position.GetNearestNodeXZUnwalkable();
		if (nearestNodeXZUnwalkable == null || !nearestNodeXZUnwalkable.ContainsPoint(position))
		{
			return NodeList.Empty;
		}
		return GetNodes(nearestNodeXZUnwalkable, rect, forward);
	}

	public static NodeList GetNodes(GraphNode node, IntRect rect)
	{
		return GetNodes(node, rect, 0);
	}

	public static NodeList GetNodes(GraphNode node, IntRect rect, Vector3 forward)
	{
		return GetNodes(node, rect, CustomGraphHelper.GuessDirection(forward));
	}

	private static HashSet<Vector2Int> CalculateArea(IntRect rect, int direction)
	{
		HashSet<Vector2Int> value = RectCache.Value;
		IntRect intRect = rect;
		intRect.ymax = intRect.ymin + intRect.Width - 1;
		Vector2Int vector2Int = new Vector2Int(0, 0);
		int num = rect.Height - rect.Width;
		int num2;
		switch (direction)
		{
		case 1:
		case 4:
		case 5:
			num2 = -1;
			break;
		case 0:
		case 2:
			num2 = 0;
			break;
		default:
			num2 = 1;
			break;
		}
		int num3 = num2;
		switch (direction)
		{
		case 2:
		case 5:
		case 6:
			num2 = -1;
			break;
		case 1:
		case 3:
			num2 = 0;
			break;
		default:
			num2 = 1;
			break;
		}
		int num4 = num2;
		for (int i = 0; i <= num; i++)
		{
			for (int j = intRect.xmin; j <= intRect.xmax; j++)
			{
				for (int k = intRect.ymin; k <= intRect.ymax; k++)
				{
					value.Add(vector2Int + new Vector2Int(j, k));
				}
			}
			vector2Int.x += num3;
			vector2Int.y += num4;
		}
		return value;
	}

	private static HashSet<Vector2Int> CalculateBorderArea(IntRect rect, int sideDirection)
	{
		HashSet<Vector2Int> value = RectCache.Value;
		IntRect intRect = rect;
		intRect.ymax = intRect.ymin + intRect.Width - 1;
		Vector2Int vector2Int = new Vector2Int(0, 0);
		int num = rect.Height - rect.Width;
		int num2 = 0;
		int num3 = 1;
		for (int i = 0; i <= num; i++)
		{
			value.Add(vector2Int + new Vector2Int(intRect.xmin, intRect.ymin));
			value.Add(vector2Int + new Vector2Int(intRect.xmin, intRect.ymax));
			value.Add(vector2Int + new Vector2Int(intRect.xmax, intRect.ymin));
			value.Add(vector2Int + new Vector2Int(intRect.xmax, intRect.ymax));
			if (sideDirection == 7 || sideDirection == 3 || sideDirection == 6 || sideDirection == -1)
			{
				int xmin = intRect.xmin;
				for (int j = intRect.ymin + 1; j < intRect.ymax; j++)
				{
					value.Add(vector2Int + new Vector2Int(xmin, j));
				}
			}
			if (sideDirection == 5 || sideDirection == 1 || sideDirection == 4 || sideDirection == -1)
			{
				int xmin = intRect.xmax;
				for (int j = intRect.ymin + 1; j < intRect.ymax; j++)
				{
					value.Add(vector2Int + new Vector2Int(xmin, j));
				}
			}
			for (int xmin = intRect.xmin + 1; xmin <= intRect.xmax - 1; xmin++)
			{
				switch (sideDirection)
				{
				case -1:
				case 0:
				case 4:
				case 7:
					value.Add(vector2Int + new Vector2Int(xmin, intRect.ymin));
					break;
				case 2:
				case 5:
				case 6:
					value.Add(vector2Int + new Vector2Int(xmin, intRect.ymax));
					break;
				}
			}
			vector2Int.x += num2;
			vector2Int.y += num3;
		}
		return value;
	}

	public static IntRect ShiftRectByDirection(this IntRect originRect, int direction)
	{
		int num;
		switch (direction)
		{
		case 1:
		case 4:
		case 5:
			num = -1;
			break;
		case 0:
		case 2:
			num = 0;
			break;
		default:
			num = 1;
			break;
		}
		int x = num;
		switch (direction)
		{
		case 2:
		case 5:
		case 6:
			num = -1;
			break;
		case 1:
		case 3:
			num = 0;
			break;
		default:
			num = 1;
			break;
		}
		int y = num;
		return originRect.Move(new Vector2Int(x, y));
	}

	public static IntRect Move(this IntRect rect, Vector2Int shift)
	{
		return new IntRect(rect.xmin + shift.x, rect.ymin + shift.y, rect.xmax + shift.x, rect.ymax + shift.y);
	}

	private static PatternGridData CalcOffsets(OffsetsKey key)
	{
		try
		{
			IntRect rect = key.Rect;
			int direction = key.Direction;
			HashSet<Vector2Int> hashSet = ((rect.Width != rect.Height) ? ((direction > 3) ? GetNodesDiagonalAngles(rect, direction) : GetNodesOrthogonalAngles(rect, direction)) : CalculateArea(rect, direction));
			return (hashSet.Count == 0) ? PatternGridData.Empty : PatternGridData.Create(hashSet, disposable: false);
		}
		finally
		{
			RectCache.Value.Clear();
		}
	}

	private static PatternGridData CalcBorderOffsets(OffsetsKey key)
	{
		try
		{
			IntRect rect = key.Rect;
			int direction = key.Direction;
			HashSet<Vector2Int> hashSet = ((rect.Width != rect.Height) ? ((direction > 3) ? GetNodesDiagonalAngles(rect, 0) : GetNodesOrthogonalAngles(rect, 0)) : CalculateBorderArea(rect, direction));
			return (hashSet.Count == 0) ? PatternGridData.Empty : PatternGridData.Create(hashSet, disposable: false);
		}
		finally
		{
			RectCache.Value.Clear();
		}
	}

	public static NodeList GetNodesCentered(Vector3 worldCenter, float extentX, float extentZ)
	{
		CustomGridNodeBase nearestNodeXZUnwalkable = worldCenter.GetNearestNodeXZUnwalkable();
		if (!(nearestNodeXZUnwalkable?.Graph is CustomGridGraph graph))
		{
			return NodeList.Empty;
		}
		float gridCellSize = GraphParamsMechanicsCache.GridCellSize;
		int num = Mathf.FloorToInt(extentX / gridCellSize);
		int num2 = Mathf.FloorToInt(extentZ / gridCellSize);
		try
		{
			HashSet<Vector2Int> value = RectCache.Value;
			for (int i = -num; i <= num; i++)
			{
				for (int j = -num2; j <= num2; j++)
				{
					value.Add(new Vector2Int(i, j));
				}
			}
			PatternGridData patternGridData = PatternGridData.Create(value, disposable: false);
			PatternGridData pattern = patternGridData.Move(nearestNodeXZUnwalkable.CoordinatesInGrid);
			return new NodeList(graph, in pattern);
		}
		finally
		{
			RectCache.Value.Clear();
		}
	}

	public static NodeList GetNodes(GraphNode node, IntRect rect, int direction)
	{
		if (!(node?.Graph is CustomGridGraph graph) || !(node is CustomGridNodeBase customGridNodeBase))
		{
			return NodeList.Empty;
		}
		PatternGridData patternGridData = NodeOffsets.Get(new OffsetsKey(rect, direction));
		PatternGridData pattern = patternGridData.Move(customGridNodeBase.CoordinatesInGrid);
		return new NodeList(graph, in pattern);
	}

	public static PatternGridData GetOffsets(IntRect rect, int direction)
	{
		return NodeOffsets.Get(new OffsetsKey(rect, direction));
	}

	public static IntRect GetCellsUnderBounds(CustomGridGraph graph, Rect bounds)
	{
		Vector3 vector = graph.transform.InverseTransform(bounds.min.To3D());
		Vector3 vector2 = graph.transform.InverseTransform(bounds.max.To3D());
		GraphCollision collision = graph.collision;
		float radius = ((collision.collisionCheck && collision.type != ColliderType.Ray) ? (collision.diameter / 2f) : 0f);
		var (xmin, xmax) = GetCellRange(Mathf.Min(vector.x, vector2.x), Mathf.Max(vector.x, vector2.x), radius);
		var (ymin, ymax) = GetCellRange(Mathf.Min(vector.z, vector2.z), Mathf.Max(vector.z, vector2.z), radius);
		return new IntRect(xmin, ymin, xmax, ymax);
	}

	private static (int First, int Last) GetCellRange(float min, float max, float radius)
	{
		int num = Mathf.CeilToInt(min - radius - 0.5f);
		int num2 = Mathf.FloorToInt(max + radius - 0.5f);
		if (num <= num2)
		{
			return (First: num, Last: num2);
		}
		int num3 = Mathf.FloorToInt((min + max) / 2f);
		return (First: num3, Last: num3);
	}

	public static bool IsFootprintWalkable(GraphNode node, IntRect rect, int direction)
	{
		int num = 0;
		foreach (CustomGridNodeBase node2 in GetNodes(node, rect, direction))
		{
			if (!node2.Walkable)
			{
				return false;
			}
			num++;
		}
		return num == GetOffsets(rect, direction).Count;
	}

	public static NodeList GetBorderNodes(GraphNode node, IntRect rect)
	{
		if (!(node?.Graph is CustomGridGraph graph) || !(node is CustomGridNodeBase customGridNodeBase))
		{
			return NodeList.Empty;
		}
		PatternGridData patternGridData = NodeBorderOffsets.Get(new OffsetsKey(rect, -1));
		PatternGridData pattern = patternGridData.Move(customGridNodeBase.CoordinatesInGrid);
		return new NodeList(graph, in pattern);
	}

	public static NodeList GetBorderNodes(GraphNode node, IntRect rect, int sideDirection)
	{
		if (!(node?.Graph is CustomGridGraph graph) || !(node is CustomGridNodeBase customGridNodeBase))
		{
			return NodeList.Empty;
		}
		PatternGridData patternGridData = NodeBorderOffsets.Get(new OffsetsKey(rect, sideDirection));
		PatternGridData pattern = patternGridData.Move(customGridNodeBase.CoordinatesInGrid);
		return new NodeList(graph, in pattern);
	}

	private static Vector2Int GetRectOffset(IntRect rect)
	{
		return new Vector2Int(rect.xmin, rect.ymin);
	}

	private static HashSet<Vector2Int> GetNodesOrthogonalAngles(IntRect rect, int direction)
	{
		HashSet<Vector2Int> value = RectCache.Value;
		int num = rect.Height / 2 - 1;
		Vector2Int rectOffset = GetRectOffset(rect);
		int num2 = 0;
		int num3 = -1;
		for (int i = 0; i < rect.Width; i++)
		{
			for (int j = 0; j < rect.Height; j++)
			{
				Vector2Int vector2Int = RotateNode(direction, num2 * num3, num - j);
				value.Add(vector2Int + rectOffset);
			}
			if (num3 < 0)
			{
				num2++;
			}
			num3 *= -1;
		}
		return value;
	}

	private static HashSet<Vector2Int> GetNodesDiagonalAngles(IntRect rect, int direction)
	{
		HashSet<Vector2Int> value = RectCache.Value;
		int num = rect.Height / 2 - 1;
		int num2 = num;
		Vector2Int rectOffset = GetRectOffset(rect);
		for (int i = 0; i < rect.Width; i++)
		{
			for (int j = 0; j < rect.Height - i; j++)
			{
				Vector2Int vector2Int = RotateNode(direction, num2 - j, num - j);
				value.Add(vector2Int + rectOffset);
				if (i != 0)
				{
					value.Add(rectOffset + ((direction == 5 || direction == 7) ? new Vector2Int(vector2Int.y, vector2Int.x) : new Vector2Int(-vector2Int.y, -vector2Int.x)));
				}
			}
			num--;
		}
		return value;
	}

	private static Vector2Int RotateNode(int direction, int xIndex, int yIndex)
	{
		return direction switch
		{
			0 => new Vector2Int(-xIndex, -yIndex), 
			1 => new Vector2Int(yIndex, -xIndex), 
			2 => new Vector2Int(xIndex, yIndex), 
			3 => new Vector2Int(-yIndex, xIndex), 
			4 => new Vector2Int(xIndex, -yIndex), 
			5 => new Vector2Int(xIndex, yIndex), 
			6 => new Vector2Int(-xIndex, yIndex), 
			7 => new Vector2Int(-xIndex, -yIndex), 
			_ => throw new Exception($"Unknown angle met with direction {direction}"), 
		};
	}

	[ItemNotNull]
	public static NodeList GetOccupiedNodes(this MechanicEntity unit, GraphNode node)
	{
		IntRect rect = ((!unit.IsInCombat && unit.IsInPlayerParty) ? new IntRect(0, 0, 0, 0) : unit.SizeRect);
		return GetNodes(node, rect);
	}

	[ItemNotNull]
	public static NodeList GetOccupiedNodes(this MechanicEntity unit)
	{
		IntRect rect = ((!unit.IsInCombat && unit.IsInPlayerParty) ? new IntRect(0, 0, 0, 0) : unit.SizeRect);
		return GetNodes(unit.Position, rect, unit.Forward);
	}

	[ItemNotNull]
	public static NodeList GetOccupiedNodes(this MechanicEntity unit, Vector3 position)
	{
		return GetNodes(position, unit.SizeRect, unit.Forward);
	}

	[ItemNotNull]
	public static NodeList GetOccupiedNodes(CustomGridNodeBase node, IntRect size)
	{
		return GetNodes(node, size, Vector3.forward);
	}

	public static IEnumerable<CustomGridNodeBase> GetNodesSpiralAround(CustomGridNodeBase node, IntRect rect, int radius, bool ignoreHeightDiff = true)
	{
		if (radius < 1)
		{
			yield break;
		}
		CustomGridGraph graph = (CustomGridGraph)node.Graph;
		int currentRadius = 1;
		int x = rect.xmin - currentRadius;
		int y = rect.ymax + currentRadius;
		Int2 dir = new Int2(1, 0);
		while (currentRadius <= radius)
		{
			int x2 = node.XCoordinateInGrid + x;
			int z = node.ZCoordinateInGrid + y;
			CustomGridNodeBase node2 = graph.GetNode(x2, z);
			if (node2 != null && (ignoreHeightDiff || Mathf.Abs(node2.Vector3Position.y - node.Vector3Position.y) < (float)currentRadius))
			{
				yield return node2;
			}
			if (dir.x != 0)
			{
				if (x + dir.x > rect.xmax + currentRadius)
				{
					dir = new Int2(0, -1);
				}
				if (x + dir.x < rect.xmin - currentRadius)
				{
					dir = new Int2(0, 1);
				}
			}
			if (dir.y != 0)
			{
				if (y + dir.y < rect.ymin - currentRadius)
				{
					dir = new Int2(-1, 0);
				}
				if (y + dir.y >= rect.ymax + currentRadius && x == rect.xmin - currentRadius)
				{
					currentRadius++;
					x--;
					y += dir.y + 1;
					dir = new Int2(1, 0);
					continue;
				}
			}
			x += dir.x;
			y += dir.y;
		}
	}

	[CanBeNull]
	public static CustomGridNodeBase ToNode(this Vector3 nodePosition, CustomGridGraph graph)
	{
		Vector3 nodePositionProcessed = (Vector3)new Int3(nodePosition.ToXZ());
		return graph.nodes.FirstOrDefault((CustomGridNode x) => x.Vector3Position.ToXZ() == nodePositionProcessed);
	}

	public static Vector3 DirectionTo(this CustomGridNodeBase from, CustomGridNodeBase to)
	{
		return from.Vector3Position.DirectionTo(to.Vector3Position);
	}

	public static Vector3 DirectionTo(this CustomGridNodeBase from, Vector3 to)
	{
		return from.Vector3Position.DirectionTo(to);
	}

	public static Vector3 DirectionTo(this Vector3 from, Vector3 to)
	{
		return (to - from).normalized;
	}

	public static int Direction(this Vector2Int from, Vector2Int to)
	{
		if (to.x == from.x)
		{
			if (to.y == from.y)
			{
				return -1;
			}
			if (to.y > from.y)
			{
				return 2;
			}
			return 0;
		}
		if (to.x > from.x)
		{
			if (to.y == from.y)
			{
				return 1;
			}
			if (to.y > from.y)
			{
				return 5;
			}
			return 4;
		}
		if (to.y == from.y)
		{
			return 3;
		}
		if (to.y > from.y)
		{
			return 6;
		}
		return 7;
	}

	public static int SimplifiedDirection(this Vector2Int from, Vector2Int to)
	{
		if (to.x >= from.x)
		{
			if (to.y >= from.y)
			{
				return 5;
			}
			return 4;
		}
		if (to.y >= from.y)
		{
			return 6;
		}
		return 7;
	}

	public static bool AllNodesConnectedToNeighbours(IntRect rect, GraphNode node, [CanBeNull] MechanicEntity requesterEntity = null, ILinkTraversalProvider linkTraversalProvider = null)
	{
		if (rect.Width == 1 && rect.Height == 1)
		{
			return true;
		}
		CustomGridGraph customGridGraph = (CustomGridGraph)node.Graph;
		Vector2Int coordinatesInGrid = ((CustomGridNodeBase)node).CoordinatesInGrid;
		for (int i = rect.xmin; i <= rect.xmax; i++)
		{
			for (int j = rect.ymin; j <= rect.ymax; j++)
			{
				CustomGridNodeBase node2 = customGridGraph.GetNode(coordinatesInGrid.x + i, coordinatesInGrid.y + j);
				if (i != rect.xmax && !HasConnectionInDirection(node2, 1, requesterEntity, linkTraversalProvider))
				{
					return false;
				}
				if (j != rect.ymax && !HasConnectionInDirection(node2, 2, requesterEntity, linkTraversalProvider))
				{
					return false;
				}
			}
		}
		return true;
	}

	public static bool HasConnectionInDirection(CustomGridNodeBase node, int direction, [CanBeNull] MechanicEntity requesterEntity = null, ILinkTraversalProvider linkTraversalProvider = null)
	{
		if (!node.HasConnectionInDirection(direction) && !HasCustomConnectionInDirection(node, direction, linkTraversalProvider))
		{
			return HasPassableCoverConnectionInDirection(node, direction, requesterEntity, linkTraversalProvider);
		}
		return true;
	}

	private static bool HasPassableCoverConnectionInDirection(CustomGridNodeBase node, int direction, [CanBeNull] MechanicEntity requesterEntity, [CanBeNull] ILinkTraversalProvider linkTraversalProvider)
	{
		if (!requesterEntity.CanPassCovers())
		{
			return false;
		}
		CustomGridNodeBase neighbourAlongDirection = node.GetNeighbourAlongDirection(direction, checkConnectivity: false);
		if (!node.IsConnectionPassableOnDestructibleCover(neighbourAlongDirection, requesterEntity))
		{
			return false;
		}
		if (direction < 4)
		{
			return true;
		}
		int num = direction - 4;
		int direction2 = (num + 1) % 4;
		if (HasConnectionInDirection(node, num, requesterEntity, linkTraversalProvider))
		{
			return HasConnectionInDirection(node, direction2, requesterEntity, linkTraversalProvider);
		}
		return false;
	}

	private static bool HasCustomConnectionInDirection(CustomGridNodeBase node, int direction, ILinkTraversalProvider linkTraversalProvider)
	{
		if (linkTraversalProvider == null)
		{
			return false;
		}
		CustomGridNodeBase neighbourAlongDirection = node.GetNeighbourAlongDirection(direction, checkConnectivity: false);
		return HasCustomConnection(node, neighbourAlongDirection, linkTraversalProvider);
	}

	private static bool HasCustomConnection(CustomGridNodeBase from, CustomGridNodeBase to, ILinkTraversalProvider linkTraversalProvider)
	{
		if (linkTraversalProvider != null && NodeLinksExtensions.AreConnected(from, to, out var currentLink))
		{
			return linkTraversalProvider.CanBuildPathThroughLink(from, to, currentLink);
		}
		return false;
	}

	public static bool TryGetStandableNode(UnitEntity targetEntity, CustomGridNodeBase endPoint, int maxDistance, out CustomGridNodeBase targetNode)
	{
		using (ProfileScope.NewScope("TryGetStandableNode"))
		{
			targetNode = null;
			if (WarhammerBlockManager.Instance.CanUnitStandOnNode(targetEntity, endPoint) && (endPoint.Walkable || targetEntity.CanEnterUnwalkableNode(endPoint)))
			{
				targetNode = endPoint;
			}
			else
			{
				IEnumerable<CustomGridNodeBase> nodesSpiralAround = GetNodesSpiralAround(targetEntity.CurrentUnwalkableNode, targetEntity.SizeRect, maxDistance);
				int num = targetEntity.CurrentUnwalkableNode.CellDistanceTo(endPoint);
				CustomGridNodeBase nearestNodeXZ = targetEntity.GetNearestNodeXZ();
				foreach (CustomGridNodeBase item in nodesSpiralAround)
				{
					if (item.Walkable || targetEntity.CanEnterUnwalkableNode(item))
					{
						int num2 = item.CellDistanceTo(endPoint);
						if (num2 < num && item.CellDistanceTo(nearestNodeXZ) <= maxDistance && WarhammerBlockManager.Instance.CanUnitStandOnNode(targetEntity, item))
						{
							targetNode = item;
							num = num2;
						}
					}
				}
			}
			return targetNode != null;
		}
	}
}
