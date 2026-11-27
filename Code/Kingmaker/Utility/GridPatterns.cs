using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Kingmaker.Blueprints;
using Kingmaker.Code.Enums.Helper;
using Kingmaker.Enums;
using Kingmaker.Pathfinding;
using Kingmaker.Utility.DotNetExtensions;
using Pathfinding;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.Utility;

public static class GridPatterns
{
	private readonly struct CanTransitionBetweenCellsImpl : Linecast.ICanTransitionBetweenCells
	{
		private readonly List<CustomGridNodeBase>[] m_Rays;

		private readonly int m_Left1Idx;

		private readonly int m_Left2Idx;

		private readonly int m_Right1Idx;

		private readonly int m_Right2Idx;

		private readonly CustomGridNodeBase m_FromNode;

		private readonly int m_Range;

		public CanTransitionBetweenCellsImpl(List<CustomGridNodeBase>[] rays, int left1Idx, int left2Idx, int right1Idx, int right2Idx, CustomGridNodeBase fromNode, int range)
		{
			m_Rays = rays;
			m_Left1Idx = left1Idx;
			m_Left2Idx = left2Idx;
			m_Right1Idx = right1Idx;
			m_Right2Idx = right2Idx;
			m_FromNode = fromNode;
			m_Range = range;
		}

		public bool CanTransitionBetweenCells(CustomGridNodeBase nodeFrom, CustomGridNodeBase nodeTo, Vector3 transitionPosition, float distanceFactor)
		{
			CustomGridNodeBase customGridNodeBase;
			CustomGridNodeBase customGridNodeBase2;
			if (distanceFactor < 0.5f)
			{
				customGridNodeBase = nodeTo;
				customGridNodeBase2 = nodeTo;
			}
			else
			{
				customGridNodeBase = nodeTo.GetNeighbourAlongDirection(m_Left1Idx, checkConnectivity: false) ?? nodeTo.GetNeighbourAlongDirection(m_Left2Idx, checkConnectivity: false);
				customGridNodeBase2 = nodeTo.GetNeighbourAlongDirection(m_Right1Idx, checkConnectivity: false) ?? nodeTo.GetNeighbourAlongDirection(m_Right2Idx, checkConnectivity: false);
			}
			CustomGridNodeBase customGridNodeBase3 = customGridNodeBase?.GetNeighbourAlongDirection(m_Left1Idx, checkConnectivity: false) ?? customGridNodeBase?.GetNeighbourAlongDirection(m_Left2Idx, checkConnectivity: false);
			CustomGridNodeBase customGridNodeBase4 = customGridNodeBase2?.GetNeighbourAlongDirection(m_Right1Idx, checkConnectivity: false) ?? customGridNodeBase2?.GetNeighbourAlongDirection(m_Right2Idx, checkConnectivity: false);
			if (customGridNodeBase3 != null && m_FromNode.CellDistanceTo(customGridNodeBase3) <= m_Range)
			{
				m_Rays[0].Add(customGridNodeBase3);
			}
			if (customGridNodeBase != null && m_FromNode.CellDistanceTo(customGridNodeBase) <= m_Range)
			{
				m_Rays[1].Add(customGridNodeBase);
			}
			if (m_FromNode.CellDistanceTo(nodeTo) <= m_Range)
			{
				m_Rays[2].Add(nodeTo);
			}
			if (customGridNodeBase2 != null && m_FromNode.CellDistanceTo(customGridNodeBase2) <= m_Range)
			{
				m_Rays[3].Add(customGridNodeBase2);
			}
			if (customGridNodeBase4 != null && m_FromNode.CellDistanceTo(customGridNodeBase4) <= m_Range)
			{
				m_Rays[4].Add(customGridNodeBase4);
			}
			return true;
		}
	}

	private readonly struct CircleKey
	{
		public readonly int Radius;

		public readonly Size Size;

		public readonly int Direction;

		public CircleKey(int radius, Size size, int direction)
		{
			Radius = radius;
			Size = size;
			Direction = direction;
		}
	}

	public interface ILineWriter<T> where T : struct
	{
		void Write(ref T context, int xBegin, int xEnd, int y);
	}

	private static readonly StaticCache<CircleKey, PatternGridData> CircleCache = new StaticCache<CircleKey, PatternGridData>((CircleKey key) => ConstructCircle(key.Radius, key.Size, key.Direction));

	private static readonly ThreadLocal<BitPattern2D> s_BitPattern = new ThreadLocal<BitPattern2D>(() => new BitPattern2D());

	private static readonly ThreadLocal<List<Vector2Int>> s_WideRayLine = new ThreadLocal<List<Vector2Int>>(() => new List<Vector2Int>());

	private static readonly ThreadLocal<BitPattern2D> s_WideConeSource = new ThreadLocal<BitPattern2D>(() => new BitPattern2D());

	private static (int left1, int left2, int right1, int right2) GetNeighboursIdx(Int3 origin, Int3 end)
	{
		Int3 @int = end - origin;
		if (Mathf.Abs(@int.x) > Mathf.Abs(@int.z))
		{
			if (@int.x > 0)
			{
				if (@int.z <= 0)
				{
					return (left1: 2, left2: 1, right1: 0, right2: 3);
				}
				return (left1: 2, left2: 3, right1: 0, right2: 1);
			}
			if (@int.z <= 0)
			{
				return (left1: 0, left2: 1, right1: 2, right2: 3);
			}
			return (left1: 0, left2: 3, right1: 2, right2: 1);
		}
		if (@int.z > 0)
		{
			if (@int.x <= 0)
			{
				return (left1: 3, left2: 0, right1: 1, right2: 2);
			}
			return (left1: 3, left2: 2, right1: 1, right2: 0);
		}
		if (@int.x <= 0)
		{
			return (left1: 1, left2: 0, right1: 3, right2: 2);
		}
		return (left1: 1, left2: 2, right1: 3, right2: 0);
	}

	public static List<CustomGridNodeBase> CalcScatterShotMainLine(CustomGridNodeBase fromNode, CustomGridNodeBase toNode, int range)
	{
		return CalcScatterShot(fromNode, toNode, range)[2];
	}

	public static List<CustomGridNodeBase>[] CalcScatterShot(CustomGridNodeBase fromNode, CustomGridNodeBase toNode, int range)
	{
		List<CustomGridNodeBase>[] array = new List<CustomGridNodeBase>[5]
		{
			new List<CustomGridNodeBase>(),
			new List<CustomGridNodeBase>(),
			new List<CustomGridNodeBase>(),
			new List<CustomGridNodeBase>(),
			new List<CustomGridNodeBase>()
		};
		Vector3 vector3Position = fromNode.Vector3Position;
		Vector3 vector3Position2 = toNode.Vector3Position;
		vector3Position2 = vector3Position + (vector3Position2 - vector3Position).normalized * range.Cells().Meters;
		(int left1, int left2, int right1, int right2) neighboursIdx = GetNeighboursIdx((Int3)vector3Position, (Int3)vector3Position2);
		int item = neighboursIdx.left1;
		int item2 = neighboursIdx.left2;
		int item3 = neighboursIdx.right1;
		int item4 = neighboursIdx.right2;
		CanTransitionBetweenCellsImpl condition = new CanTransitionBetweenCellsImpl(array, item, item2, item3, item4, fromNode, range);
		Linecast.LinecastGrid2(fromNode.Graph, vector3Position, vector3Position2, fromNode, out var _, NNConstraint.None, ref condition);
		return array;
	}

	public static void BuildContour(HashSet<CustomGridNodeBase> coreNodes, int range, bool includeDiagonal, bool excludeCore, HashSet<CustomGridNodeBase> contourNodes)
	{
		int num = (includeDiagonal ? 8 : 4);
		HashSet<CustomGridNodeBase> value;
		using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			HashSet<CustomGridNodeBase> value2;
			using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value2))
			{
				HashSet<CustomGridNodeBase> value3;
				using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value3))
				{
					foreach (CustomGridNodeBase coreNode in coreNodes)
					{
						value.Add(coreNode);
						value2.Add(coreNode);
					}
					for (int i = 0; i < range; i++)
					{
						value3.Clear();
						foreach (CustomGridNodeBase item in value2)
						{
							for (int j = 0; j < num; j++)
							{
								CustomGridNodeBase neighbourAlongDirection = item.GetNeighbourAlongDirection(j, checkConnectivity: false);
								if (neighbourAlongDirection != null && value.Add(neighbourAlongDirection))
								{
									value3.Add(neighbourAlongDirection);
								}
							}
						}
						if (value3.Count == 0)
						{
							break;
						}
						HashSet<CustomGridNodeBase> hashSet = value3;
						HashSet<CustomGridNodeBase> hashSet2 = value2;
						value2 = hashSet;
						value3 = hashSet2;
					}
					foreach (CustomGridNodeBase item2 in value)
					{
						if (!excludeCore || !coreNodes.Contains(item2))
						{
							contourNodes.Add(item2);
						}
					}
				}
			}
		}
	}

	public static void AddCircleNodes(BitPattern2D nodes, int radius, Size entitySizeRect = Size.Medium, int entityOrientation = 0)
	{
		AccumulateNodesInRadius(radius, nodes);
		ExtendAreaByEntitySize(nodes, entitySizeRect, entityOrientation);
	}

	public static void AddCircleNodes(HashSet<Vector2Int> nodes, int radius, Size entitySizeRect = Size.Medium, int entityOrientation = 0)
	{
		AccumulateNodesInRadius(radius, nodes);
		ExtendAreaByEntitySize(nodes, entitySizeRect, entityOrientation);
	}

	private static PatternGridData ConstructCircle(int radius, Size entitySizeRect, int entityOrientation)
	{
		BitPattern2D value = s_BitPattern.Value;
		value.Clear();
		AddCircleNodes(value, radius, entitySizeRect, entityOrientation);
		return PatternGridData.Create(value, disposable: true);
	}

	public static PatternGridData GetCircle(int radius, Size size = Size.Medium, int orientation = 0)
	{
		return CircleCache.Get(new CircleKey(radius, size, orientation));
	}

	public static PatternGridData ConstructPattern(PatternType pattern, int radius, int angle, Vector2 direction, Size entitySizeRect)
	{
		BitPattern2D value = s_BitPattern.Value;
		value.Clear();
		GetOrientedNodes(value, pattern, radius, angle, direction, entitySizeRect);
		return PatternGridData.Create(value, disposable: true);
	}

	public static PatternGridData ConstructWideRayPattern(int length, Vector2 direction, int width)
	{
		BitPattern2D value = s_BitPattern.Value;
		value.Clear();
		AddWideRayNodes(value, length, direction, width);
		return PatternGridData.Create(value, disposable: true);
	}

	public static PatternGridData ConstructWideConePattern(PatternType pattern, int radius, int angle, Vector2 direction, List<Vector2Int> baseOffsets)
	{
		BitPattern2D value = s_WideConeSource.Value;
		value.Clear();
		GetOrientedNodes(value, pattern, radius, angle, direction, Size.Medium);
		BitPattern2D value2 = s_BitPattern.Value;
		value2.Clear();
		foreach (Vector2Int baseOffset in baseOffsets)
		{
			foreach (Vector2Int item in value)
			{
				value2.Add(item + baseOffset);
			}
		}
		return PatternGridData.Create(value2, disposable: true);
	}

	private static void GetOrientedNodes(BitPattern2D result, PatternType pattern, int radius, int angle, Vector2 direction, Size entitySizeRect)
	{
		float sqrMagnitude = direction.sqrMagnitude;
		if (sqrMagnitude > 1.1f || sqrMagnitude < 0.9f)
		{
			throw new ArgumentException("Need nonzero vector", "direction");
		}
		switch (pattern)
		{
		case PatternType.Circle:
			AddCircleNodes(result, radius, entitySizeRect);
			break;
		case PatternType.Cone:
			AddConeNodes(result, radius, angle, direction);
			break;
		case PatternType.Sector:
			AddSectorNodes(result, radius, angle, direction);
			break;
		case PatternType.Ray:
			AddRayNodes(result, radius, direction);
			break;
		default:
			throw new ArgumentOutOfRangeException("pattern", pattern, null);
		}
	}

	private static void ExtendAreaByEntitySize(BitPattern2D nodes, Size entitySizeRect, int entityOrientation = 0)
	{
		if (entitySizeRect.Is1x1())
		{
			return;
		}
		PatternGridData offsets = GridAreaHelper.GetOffsets(SizePathfindingHelper.GetRectForSize(entitySizeRect), entityOrientation);
		foreach (Vector2Int item in nodes.ToList())
		{
			foreach (Vector2Int item2 in offsets)
			{
				if (!nodes.Contains(item + item2))
				{
					nodes.Add(item + item2);
				}
			}
		}
	}

	private static void ExtendAreaByEntitySize(HashSet<Vector2Int> nodes, Size entitySizeRect, int entityOrientation)
	{
		if (entitySizeRect.Is1x1())
		{
			return;
		}
		PatternGridData offsets = GridAreaHelper.GetOffsets(SizePathfindingHelper.GetRectForSize(entitySizeRect), entityOrientation);
		foreach (Vector2Int item in nodes.ToList())
		{
			foreach (Vector2Int item2 in offsets)
			{
				nodes.Add(item + item2);
			}
		}
	}

	private static void AccumulateNodesInRadius(int radius, BitPattern2D nodes)
	{
		for (int i = -radius; i < radius + 1; i++)
		{
			for (int j = -radius; j < radius + 1; j++)
			{
				Vector2Int vector2Int = new Vector2Int(i, j);
				if (!nodes.Has(vector2Int) && CustomGraphHelper.GetWarhammerLength(vector2Int) <= radius)
				{
					nodes.Add(vector2Int);
				}
			}
		}
	}

	private static void AccumulateNodesInRadius(int radius, HashSet<Vector2Int> nodes)
	{
		for (int i = -radius; i < radius + 1; i++)
		{
			for (int j = -radius; j < radius + 1; j++)
			{
				Vector2Int vector2Int = new Vector2Int(i, j);
				if (!nodes.Contains(vector2Int) && CustomGraphHelper.GetWarhammerLength(vector2Int) <= radius)
				{
					nodes.Add(vector2Int);
				}
			}
		}
	}

	public static void AddConeNodes(BitPattern2D nodes, int radius, float degrees, Vector2 dir)
	{
		float sqrMagnitude = dir.sqrMagnitude;
		if (sqrMagnitude > 1.1f || sqrMagnitude < 0.9f)
		{
			throw new ArgumentException("Need nonzero vector", "dir");
		}
		if (degrees >= 180f)
		{
			throw new ArgumentException("Angle must be less then 180", "degrees");
		}
		AddRayNodes(nodes, radius, dir);
		float num = 0f;
		Vector2Int vector2Int = default(Vector2Int);
		foreach (Vector2Int node in nodes)
		{
			int sqrMagnitude2 = node.sqrMagnitude;
			if ((float)sqrMagnitude2 > num)
			{
				num = sqrMagnitude2;
				vector2Int = node;
			}
		}
		float realRadius = vector2Int.magnitude;
		Vector2 vector = Quaternion.Euler(0f, 0f, degrees / 2f) * dir;
		Vector2 vector2 = Quaternion.Euler(0f, 0f, (0f - degrees) / 2f) * dir;
		AddRayNodes(nodes, (Vector2Int n) => Vector2.Dot(dir, n) <= realRadius, vector);
		Vector2Int leftSideVertex = nodes.MaxBy((Vector2Int v) => CustomGraphHelper.GetWarhammerLength(v));
		AddRayNodes(nodes, (Vector2Int n) => Vector2.Dot(dir, n) <= realRadius, vector2);
		nodes.Except((Vector2Int v) => v == leftSideVertex).MaxBy((Vector2Int v) => CustomGraphHelper.GetWarhammerLength(v));
		float num2 = Math.Min(Vector2.Dot(dir, vector), Vector3.Dot(dir, vector2));
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		foreach (Vector2Int node2 in nodes)
		{
			if (node2.x < num3)
			{
				num3 = node2.x;
			}
			if (node2.x > num4)
			{
				num4 = node2.x;
			}
			if (node2.y < num6)
			{
				num6 = node2.y;
			}
			if (node2.y > num5)
			{
				num5 = node2.y;
			}
		}
		for (int i = num3; i < num4 + 1; i++)
		{
			for (int j = num6; j < num5 + 1; j++)
			{
				Vector2Int vector2Int2 = new Vector2Int(i, j);
				float num7 = Vector2.Dot(dir, vector2Int2);
				if (num7 / vector2Int2.magnitude >= num2 && num7 <= realRadius)
				{
					nodes.Add(vector2Int2);
				}
			}
		}
	}

	private static void AddRayNodes(HashSet<Vector2Int> nodes, Func<Vector2Int, bool> pred, Vector2 dir)
	{
		float sqrMagnitude = dir.sqrMagnitude;
		if (sqrMagnitude > 1.1f || sqrMagnitude < 0.9f)
		{
			throw new ArgumentException("Need nonzero vector", "dir");
		}
		foreach (Vector2Int item in new Linecast.Ray2NodeOffsets(Vector2Int.zero, dir))
		{
			if (!pred(item))
			{
				break;
			}
			nodes.Add(item);
		}
	}

	private static void AddRayNodes(BitPattern2D nodes, Func<Vector2Int, bool> pred, Vector2 dir)
	{
		float sqrMagnitude = dir.sqrMagnitude;
		if (sqrMagnitude > 1.1f || sqrMagnitude < 0.9f)
		{
			throw new ArgumentException("Need nonzero vector", "dir");
		}
		foreach (Vector2Int item in new Linecast.Ray2NodeOffsets(Vector2Int.zero, dir))
		{
			if (!pred(item))
			{
				break;
			}
			nodes.Add(item);
		}
	}

	public static void AddRayNodes(HashSet<Vector2Int> nodes, int length, Vector2 dir)
	{
		float sqrMagnitude = dir.sqrMagnitude;
		if (sqrMagnitude > 1.1f || sqrMagnitude < 0.9f)
		{
			throw new ArgumentException("Need nonzero vector", "dir");
		}
		foreach (Vector2Int item in new Linecast.Ray2NodeOffsets(Vector2Int.zero, dir))
		{
			if (CustomGraphHelper.GetWarhammerLength(item) >= length)
			{
				break;
			}
			nodes.Add(item);
		}
	}

	public static void AddRayNodes(BitPattern2D nodes, int length, Vector2 dir)
	{
		float sqrMagnitude = dir.sqrMagnitude;
		if (sqrMagnitude > 1.1f || sqrMagnitude < 0.9f)
		{
			throw new ArgumentException("Need nonzero vector", "dir");
		}
		foreach (Vector2Int item in new Linecast.Ray2NodeOffsets(Vector2Int.zero, dir))
		{
			if (CustomGraphHelper.GetWarhammerLength(item) >= length)
			{
				break;
			}
			nodes.Add(item);
		}
	}

	public static void AddWideRayNodes(BitPattern2D nodes, int length, Vector2 dir, int width)
	{
		if (width <= 1)
		{
			AddRayNodes(nodes, length, dir);
			return;
		}
		float sqrMagnitude = dir.sqrMagnitude;
		if (!(sqrMagnitude >= 0.9f) || !(sqrMagnitude <= 1.1f))
		{
			throw new ArgumentException("Need nonzero vector", "dir");
		}
		List<Vector2Int> value = s_WideRayLine.Value;
		(int First, int Last) wideRayLineOffsets = GetWideRayLineOffsets(width);
		int item = wideRayLineOffsets.First;
		int item2 = wideRayLineOffsets.Last;
		for (int i = item; i <= item2; i++)
		{
			value.Clear();
			GetWideRayLine(value, length, dir, i);
			foreach (Vector2Int item3 in value)
			{
				nodes.Add(item3);
			}
		}
	}

	public static Vector2Int GetWideRayWidthDirection(Vector2 dir)
	{
		if (!(Mathf.Abs(dir.x) > Mathf.Abs(dir.y)))
		{
			return new Vector2Int(1, 0);
		}
		return new Vector2Int(0, 1);
	}

	public static (int First, int Last) GetWideRayLineOffsets(int width)
	{
		return (First: -((width - 1) / 2), Last: width / 2);
	}

	public static void GetWideRayLine(List<Vector2Int> result, int length, Vector2 dir, int lineOffset)
	{
		Vector2Int vector2Int = GetWideRayWidthDirection(dir) * lineOffset;
		foreach (Vector2Int item in new Linecast.Ray2NodeOffsets(Vector2Int.zero, dir))
		{
			if (CustomGraphHelper.GetWarhammerLength(item) >= length)
			{
				break;
			}
			result.Add(item + vector2Int);
		}
	}

	public static void AddSectorNodes(BitPattern2D nodes, int radius, int degrees, Vector2 dir)
	{
		float sqrMagnitude = dir.sqrMagnitude;
		if (sqrMagnitude > 1.1f || sqrMagnitude < 0.9f)
		{
			throw new ArgumentException("Need nonzero vector", "dir");
		}
		Vector2 vector = Quaternion.Euler(0f, 0f, (float)degrees / 2f) * dir;
		Vector2 vector2 = Quaternion.Euler(0f, 0f, (float)(-degrees) / 2f) * dir;
		AddRayNodes(nodes, radius, vector);
		AddRayNodes(nodes, radius, vector2);
		float num = Math.Min(Vector2.Dot(dir, vector), Vector3.Dot(dir, vector2));
		for (int i = -radius; i < radius + 1; i++)
		{
			for (int j = -radius; j < radius + 1; j++)
			{
				Vector2Int vector2Int = new Vector2Int(i, j);
				if (!nodes.Has(vector2Int) && Vector2.Dot(dir, new Vector2(vector2Int.x, vector2Int.y).normalized) >= num && CustomGraphHelper.GetWarhammerLength(vector2Int) <= radius)
				{
					nodes.Add(vector2Int);
				}
			}
		}
	}

	public static bool TryGetEnclosingRect(in NodeList nodes, out IntRect result)
	{
		result = new IntRect(int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
		foreach (CustomGridNodeBase node in nodes)
		{
			int xCoordinateInGrid = node.XCoordinateInGrid;
			int zCoordinateInGrid = node.ZCoordinateInGrid;
			if (result.xmin > xCoordinateInGrid)
			{
				result.xmin = xCoordinateInGrid;
			}
			if (result.xmax < xCoordinateInGrid)
			{
				result.xmax = xCoordinateInGrid;
			}
			if (result.ymin > zCoordinateInGrid)
			{
				result.ymin = zCoordinateInGrid;
			}
			if (result.ymax < zCoordinateInGrid)
			{
				result.ymax = zCoordinateInGrid;
			}
		}
		if (result.xmin <= result.xmax)
		{
			return result.ymin <= result.ymax;
		}
		return false;
	}

	public static void GenerateCircle<TContext, TWriter>(int radius, int unitPosX, int unitPosY, ref TContext context, ref TWriter writer) where TContext : struct where TWriter : struct, ILineWriter<TContext>
	{
		GenerateRoundedRectangle(-1, radius, unitPosX, unitPosY, 1, 1, ref context, ref writer);
	}

	public static void GenerateCircle<TContext, TWriter>(int innerRadius, int outerRadius, int unitPosX, int unitPosY, ref TContext context, ref TWriter writer) where TContext : struct where TWriter : struct, ILineWriter<TContext>
	{
		GenerateRoundedRectangle(innerRadius, outerRadius, unitPosX, unitPosY, 1, 1, ref context, ref writer);
	}

	public static void GenerateRoundedRectangle<TContext, TWriter>(int radius, int unitPosX, int unitPosY, int unitWidth, int unitHeight, ref TContext context, ref TWriter writer) where TContext : struct where TWriter : struct, ILineWriter<TContext>
	{
		GenerateRoundedRectangle(-1, radius, unitPosX, unitPosY, unitWidth, unitHeight, ref context, ref writer);
	}

	public static void GenerateRoundedRectangle<TContext, TWriter>(int innerRadius, int outerRadius, int unitPosX, int unitPosY, int unitWidth, int unitHeight, ref TContext context, ref TWriter writer) where TContext : struct where TWriter : struct, ILineWriter<TContext>
	{
		if (outerRadius >= 0 && unitWidth >= 1 && unitHeight >= 1)
		{
			if (innerRadius >= outerRadius)
			{
				innerRadius = outerRadius - 1;
			}
			if (innerRadius >= 0)
			{
				GenerateRingRoundedRectangleInternal(innerRadius, outerRadius, unitPosX, unitPosY, unitWidth, unitHeight, ref context, ref writer);
			}
			else
			{
				GenerateSolidRoundedRectangleInternal(outerRadius, unitPosX, unitPosY, unitWidth, unitHeight, ref context, ref writer);
			}
		}
	}

	private static void GenerateSolidRoundedRectangleInternal<TContext, TWriter>(int radius, int unitPosX, int unitPosY, int unitWidth, int unitHeight, ref TContext context, ref TWriter writer) where TContext : struct where TWriter : struct, ILineWriter<TContext>
	{
		int num = Mathf.CeilToInt((float)(radius + 1) * 2f / 3f) - 1;
		int num2 = radius - num;
		int num3 = unitPosX + unitWidth;
		int num4 = -radius;
		int num5 = unitPosY - radius;
		int num6 = 0;
		while (num6 < num2)
		{
			int num7 = (radius + num4) * 2 + 1;
			writer.Write(ref context, unitPosX - num7, num3 + num7, num5++);
			num6++;
			num4++;
		}
		int num8 = 0;
		while (num8 < num)
		{
			int num9 = radius + num4 / 2;
			writer.Write(ref context, unitPosX - num9, num3 + num9, num5++);
			num8++;
			num4++;
		}
		int xBegin = unitPosX - radius;
		int xEnd = num3 + radius;
		for (int i = 0; i < unitHeight; i++)
		{
			writer.Write(ref context, xBegin, xEnd, num5++);
		}
		num4++;
		int num10 = 0;
		while (num10 < num)
		{
			int num11 = radius - num4 / 2;
			writer.Write(ref context, unitPosX - num11, num3 + num11, num5++);
			num10++;
			num4++;
		}
		int num12 = 0;
		while (num12 < num2)
		{
			int num13 = (radius - num4) * 2 + 1;
			writer.Write(ref context, unitPosX - num13, num3 + num13, num5++);
			num12++;
			num4++;
		}
	}

	private static void GenerateRingRoundedRectangleInternal<TContext, TWriter>(int innerRadius, int outerRadius, int unitPosX, int unitPosY, int unitWidth, int unitHeight, ref TContext context, ref TWriter writer) where TContext : struct where TWriter : struct, ILineWriter<TContext>
	{
		int num = unitPosX + unitWidth;
		int num2 = outerRadius - innerRadius;
		int num3 = -outerRadius;
		int y = unitPosY - outerRadius;
		int num4 = 0;
		while (num4 < num2)
		{
			int num5 = Mathf.Min(outerRadius + num3 / 2, (outerRadius + num3) * 2 + 1);
			writer.Write(ref context, unitPosX - num5, num + num5, y++);
			num4++;
			num3++;
		}
		int num6 = 0;
		while (num6 < innerRadius)
		{
			int num7 = num3 / 2;
			int num8 = Mathf.Min(innerRadius + num7, (innerRadius + num3) * 2 + 1);
			int num9 = Mathf.Min(outerRadius + num7, (outerRadius + num3) * 2 + 1);
			writer.Write(ref context, unitPosX - num9, unitPosX - num8, y);
			writer.Write(ref context, num + num8, num + num9, y++);
			num6++;
			num3++;
		}
		num3++;
		for (int i = 0; i < unitHeight; i++)
		{
			writer.Write(ref context, unitPosX - outerRadius, unitPosX - innerRadius, y);
			writer.Write(ref context, num + innerRadius, num + outerRadius, y++);
		}
		int num10 = 0;
		while (num10 < innerRadius)
		{
			int num11 = num3 / 2;
			int num12 = Mathf.Min(innerRadius - num11, (innerRadius - num3) * 2 + 1);
			int num13 = Mathf.Min(outerRadius - num11, (outerRadius - num3) * 2 + 1);
			writer.Write(ref context, unitPosX - num13, unitPosX - num12, y);
			writer.Write(ref context, num + num12, num + num13, y++);
			num10++;
			num3++;
		}
		int num14 = 0;
		while (num14 < num2)
		{
			int num15 = Mathf.Min(outerRadius - num3 / 2, (outerRadius - num3) * 2 + 1);
			writer.Write(ref context, unitPosX - num15, num + num15, y++);
			num14++;
			num3++;
		}
	}
}
