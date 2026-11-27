using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Pathfinding;
using Kingmaker.Utility;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View.Covers;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.Core.Utility.EditorAttributes;
using Pathfinding;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Abilities.Components.Patterns;

[Serializable]
public class AoEPattern
{
	public readonly struct RangeClip
	{
		private readonly bool m_HasAnchor;

		private readonly Vector2Int m_AnchorCoordinates;

		private readonly IntRect m_AnchorSize;

		private readonly int m_MaxCells;

		public RangeClip(CustomGridNodeBase anchor, IntRect anchorSize, int maxCells)
		{
			m_HasAnchor = anchor != null;
			m_AnchorCoordinates = (m_HasAnchor ? anchor.CoordinatesInGrid : default(Vector2Int));
			m_AnchorSize = anchorSize;
			m_MaxCells = maxCells;
		}

		public bool Excludes(CustomGridNodeBase node)
		{
			if (m_HasAnchor)
			{
				return WarhammerGeometryUtils.DistanceToInCells(m_AnchorCoordinates, m_AnchorSize, node.CoordinatesInGrid, default(IntRect)) > m_MaxCells;
			}
			return false;
		}
	}

	public readonly struct CasterClip
	{
		private readonly bool m_HasCaster;

		private readonly NodeList m_CasterNodes;

		public CasterClip(CustomGridNodeBase casterNode, IntRect casterSizeRect)
		{
			m_HasCaster = casterNode != null;
			m_CasterNodes = (m_HasCaster ? GridAreaHelper.GetNodes(casterNode, casterSizeRect) : NodeList.Empty);
		}

		public bool Excludes(CustomGridNodeBase node)
		{
			if (m_HasCaster)
			{
				return m_CasterNodes.Contains(node);
			}
			return false;
		}
	}

	public readonly struct ConeBase
	{
		private const float SideMaxTangent = 0.57735f;

		private readonly IntRect m_CasterRect;

		private readonly int m_CenterRingIndex;

		private readonly int m_Width;

		public bool IsWide => m_Width > 1;

		private int RingLength => 2 * (m_CasterRect.Width + m_CasterRect.Height) + 4;

		public ConeBase(NodeList casterNodes, Vector2Int targetCoordinates, int width)
		{
			IntRect casterRect = new IntRect(int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
			foreach (CustomGridNodeBase item in casterNodes)
			{
				casterRect = casterRect.ExpandToContain(item.XCoordinateInGrid, item.ZCoordinateInGrid);
			}
			m_CasterRect = casterRect;
			m_Width = ((casterRect.xmin <= casterRect.xmax) ? width : 0);
			m_CenterRingIndex = 0;
			if (m_Width > 1)
			{
				m_Width = Math.Min(m_Width, RingLength);
				m_CenterRingIndex = GetCenterRingIndex(toTarget: new Vector2((float)targetCoordinates.x - 0.5f * (float)(casterRect.xmin + casterRect.xmax), (float)targetCoordinates.y - 0.5f * (float)(casterRect.ymin + casterRect.ymax)), width: casterRect.Width, height: casterRect.Height);
			}
		}

		public void CollectOffsets(Vector2Int origin, List<Vector2Int> offsetsOut)
		{
			offsetsOut.Add(Vector2Int.zero);
			if (!IsWide)
			{
				return;
			}
			int ringLength = RingLength;
			(int First, int Last) wideRayLineOffsets = GridPatterns.GetWideRayLineOffsets(m_Width);
			int item = wideRayLineOffsets.First;
			int item2 = wideRayLineOffsets.Last;
			for (int i = item; i <= item2; i++)
			{
				int ringIndex = ((m_CenterRingIndex + i) % ringLength + ringLength) % ringLength;
				Vector2Int item3 = GetRingCell(ringIndex) - origin;
				if (!offsetsOut.Contains(item3))
				{
					offsetsOut.Add(item3);
				}
			}
		}

		private static int GetCenterRingIndex(int width, int height, Vector2 toTarget)
		{
			float num = Mathf.Abs(toTarget.x);
			float num2 = Mathf.Abs(toTarget.y);
			bool num3 = Mathf.Min(num, num2) > Mathf.Max(num, num2) * 0.57735f;
			int num4 = width + 2;
			int num5 = num4 + height;
			int num6 = num5 + width + 2;
			if (num3)
			{
				if (toTarget.y > 0f)
				{
					if (!(toTarget.x > 0f))
					{
						return 0;
					}
					return num4 - 1;
				}
				if (!(toTarget.x > 0f))
				{
					return num6 - 1;
				}
				return num5;
			}
			if (num2 >= num)
			{
				if (!(toTarget.y > 0f))
				{
					return num5 + 1 + (width - 1) / 2;
				}
				return 1 + (width - 1) / 2;
			}
			if (!(toTarget.x > 0f))
			{
				return num6 + (height - 1) / 2;
			}
			return num4 + (height - 1) / 2;
		}

		private Vector2Int GetRingCell(int ringIndex)
		{
			IntRect casterRect = m_CasterRect;
			int num = casterRect.Width + 2;
			int num2 = num + casterRect.Height;
			int num3 = num2 + casterRect.Width + 2;
			if (ringIndex < num)
			{
				return new Vector2Int(casterRect.xmin - 1 + ringIndex, casterRect.ymax + 1);
			}
			if (ringIndex < num2)
			{
				return new Vector2Int(casterRect.xmax + 1, casterRect.ymax - (ringIndex - num));
			}
			if (ringIndex < num3)
			{
				return new Vector2Int(casterRect.xmax + 1 - (ringIndex - num2), casterRect.ymin - 1);
			}
			return new Vector2Int(casterRect.xmin - 1, casterRect.ymin + (ringIndex - num3));
		}
	}

	public const float SameLevelDiff = 1.6f;

	public const float RayConeThickness = 0.3f;

	[SerializeField]
	private PatternType m_Type;

	[SerializeField]
	[ShowIf("IsCustom")]
	private BlueprintAttackPatternReference m_Blueprint;

	[HideIf("IsCustom")]
	[SerializeField]
	private int m_Radius;

	[ShowIf("IsCone")]
	[SerializeField]
	[RangeWithStep(30, 180, 30)]
	private int m_Angle;

	[ShowIf("IsCone")]
	[SerializeField]
	[InfoBox("Width in cells of the row next to the caster's body the cone starts from (0 and 1 both mean the usual single cell). Works only with 'Directional' spreading; cuts the caster's own cells out.")]
	private int m_ConeBaseWidth;

	[ShowIf("IsWideRay")]
	[SerializeField]
	[InfoBox("Wide ray width in cells (0 and 1 both mean a one cell wide ray). Even widths are asymmetric.")]
	private int m_WideRayWidth;

	[ShowIf("IsWideRay")]
	[SerializeField]
	[InfoBox("Make only the line the ray is aimed at (center) count as a main pattern, the lines beside it become side pattern.")]
	[KDB("Помечает основную (центральную) линию паттерна, как основную. Остальные линии (боковые) становятся побочными. Разделение основной и побочный паттерн используется в некоторых местах, например для уменьшения урона (см. WarhammerAbilityAttackDelivery.SidePatternDamagePercent)")]
	private bool m_OnlyAimedLineIsMainPattern;

	public PatternType Type
	{
		get
		{
			if (!IsCustom || Blueprint == null)
			{
				return m_Type;
			}
			return Blueprint.Type;
		}
	}

	public bool CanBeDirectional => CanPatternBeDirectional(m_Type);

	public bool IsCustom => m_Type == PatternType.Custom;

	private bool IsCone
	{
		get
		{
			if (m_Type != PatternType.Cone)
			{
				return m_Type == PatternType.Sector;
			}
			return true;
		}
	}

	private bool IsWideRay => m_Type == PatternType.WideRay;

	public int WideRayWidth
	{
		get
		{
			if (!IsCustom || Blueprint == null)
			{
				return Math.Max(1, m_WideRayWidth);
			}
			return Blueprint.WideRayWidth;
		}
	}

	public bool OnlyAimedLineIsMainPattern
	{
		get
		{
			if (!IsCustom || Blueprint == null)
			{
				return m_OnlyAimedLineIsMainPattern;
			}
			return Blueprint.OnlyAimedLineIsMainPattern;
		}
	}

	private bool IsLosCheckedByWideRayLines
	{
		get
		{
			if (Type == PatternType.WideRay)
			{
				return WideRayWidth > 1;
			}
			return false;
		}
	}

	public int ConeBaseWidth
	{
		get
		{
			if (!IsCustom || Blueprint == null)
			{
				return Math.Max(1, m_ConeBaseWidth);
			}
			return Blueprint.ConeBaseWidth;
		}
	}

	public bool HasWideConeBase
	{
		get
		{
			PatternType type = Type;
			if (type == PatternType.Cone || type == PatternType.Sector)
			{
				return ConeBaseWidth > 1;
			}
			return false;
		}
	}

	private BlueprintAttackPattern Blueprint => m_Blueprint?.Get();

	public int Angle => m_Type switch
	{
		PatternType.Cone => m_Angle, 
		PatternType.Sector => m_Angle, 
		PatternType.Ray => 0, 
		PatternType.WideRay => 0, 
		PatternType.Custom => Blueprint.Angle, 
		PatternType.Circle => 360, 
		_ => throw new ArgumentOutOfRangeException(), 
	};

	public int Radius
	{
		get
		{
			if (m_Type != PatternType.Custom)
			{
				return m_Radius;
			}
			if (Blueprint.Type != PatternType.Custom)
			{
				return Blueprint.Radius;
			}
			IntRect bounds = Bounds;
			return Math.Max(Math.Max(bounds.xmax, bounds.ymax), Math.Max(-bounds.xmin, -bounds.ymin));
		}
	}

	public IntRect Bounds
	{
		get
		{
			using PatternGridData patternGridData = GetGridData(Vector2.up);
			using PatternGridData patternGridData2 = GetGridData((Vector2.up + Vector2.right).normalized);
			return IntRect.Union(patternGridData.Bounds, patternGridData2.Bounds);
		}
	}

	public bool IsDirectional => Blueprint.IsDirectional;

	public PatternGridData GetGridData(Vector2 direction, Size entitySizeRect = Size.Medium)
	{
		float sqrMagnitude = direction.sqrMagnitude;
		if (sqrMagnitude > 1.1f || sqrMagnitude < 0.9f)
		{
			throw new ArgumentException("Need nonzero vector", "direction");
		}
		if (m_Type == PatternType.Custom)
		{
			return Blueprint.GetOrientedNodes(direction);
		}
		if (m_Type != PatternType.WideRay)
		{
			return GridPatterns.ConstructPattern(m_Type, m_Radius, m_Angle, direction, entitySizeRect);
		}
		return GridPatterns.ConstructWideRayPattern(m_Radius, direction, WideRayWidth);
	}

	private PatternGridData GetGridData(Vector2 direction, Size entitySizeRect, Vector2Int applicationCoordinates, ConeBase coneBase)
	{
		if (!coneBase.IsWide || !HasWideConeBase)
		{
			return GetGridData(direction, entitySizeRect);
		}
		List<Vector2Int> value;
		using (CollectionPool<List<Vector2Int>, Vector2Int>.Get(out value))
		{
			coneBase.CollectOffsets(applicationCoordinates, value);
			return GridPatterns.ConstructWideConePattern(Type, Radius, Angle, direction, value);
		}
	}

	public OrientedPatternData GetOriented(CustomGridNodeBase applicationNode, Vector3 direction)
	{
		return GetOriented(applicationNode, applicationNode, direction, isIgnoreLos: true, isIgnoreLevelDifference: true);
	}

	public PatternGridData GetOrientedGridData(CustomGridNodeBase checkLosFromNode, CustomGridNodeBase applicationNode, Vector3 direction, bool isIgnoreLos = false, bool isIgnoreLevelDifference = false, bool isDirectional = false, bool coveredTargetsOnly = false, bool useMeleeLos = false, Size entitySizeRect = Size.Medium, bool excludeUnwalkable = false, RangeClip rangeClip = default(RangeClip), CasterClip casterClip = default(CasterClip), ConeBase coneBase = default(ConeBase))
	{
		Vector2 patternDirection = GetPatternDirection(direction);
		float num = 0f;
		bool flag = Math.Abs(patternDirection.x) > Math.Abs(patternDirection.y);
		CustomGridGraph customGridGraph = (CustomGridGraph)applicationNode.Graph;
		if (isDirectional)
		{
			Vector3 normalized = direction.normalized;
			float nodeSize = customGridGraph.nodeSize;
			float num2 = (flag ? (nodeSize / Math.Abs(normalized.x)) : (nodeSize / Math.Abs(normalized.z)));
			num = (normalized * num2).y;
		}
		float num3 = (isIgnoreLevelDifference ? float.MaxValue : (isDirectional ? 0.3f : 1.6f));
		HashSet<Vector2Int> value;
		using (CollectionPool<HashSet<Vector2Int>, Vector2Int>.Get(out value))
		{
			HashSet<CustomGridNodeBase> value2;
			using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value2))
			{
				if (coveredTargetsOnly)
				{
					CollectDestructibleNodes(value2);
				}
				PatternGridData pattern = GetGridData(patternDirection, entitySizeRect, applicationNode.CoordinatesInGrid, coneBase).Move(applicationNode.CoordinatesInGrid);
				NodeList nodeList = new NodeList(customGridGraph, in pattern);
				Dictionary<CustomGridNodeBase, CustomGridNodeBase> value3;
				using (CollectionPool<Dictionary<CustomGridNodeBase, CustomGridNodeBase>, KeyValuePair<CustomGridNodeBase, CustomGridNodeBase>>.Get(out value3))
				{
					bool flag2 = !isIgnoreLos && IsLosCheckedByWideRayLines;
					if (flag2)
					{
						CollectWideRayLineOrigins(customGridGraph, checkLosFromNode, applicationNode, patternDirection, useMeleeLos, value3);
					}
					float num4 = checkLosFromNode.Vector3Position.y - applicationNode.Vector3Position.y;
					foreach (CustomGridNodeBase item in nodeList)
					{
						if (rangeClip.Excludes(item) || casterClip.Excludes(item) || (coveredTargetsOnly && !item.ContainsUnit() && !value2.Contains(item)))
						{
							continue;
						}
						float heightGap;
						if (isDirectional)
						{
							int num5 = (flag ? Mathf.Abs(applicationNode.XCoordinateInGrid - item.XCoordinateInGrid) : Mathf.Abs(applicationNode.ZCoordinateInGrid - item.ZCoordinateInGrid));
							float height = applicationNode.Vector3Position.y + (float)num5 * num + num4;
							heightGap = item.GetHeightGap(height);
						}
						else
						{
							heightGap = item.GetHeightGap(applicationNode);
						}
						if (heightGap > num3)
						{
							continue;
						}
						if (!isIgnoreLos && !AoEPatternHelper.TryIgnorePreviewLos())
						{
							CustomGridNodeBase from = checkLosFromNode;
							if (flag2 && value3.TryGetValue(item, out var value4))
							{
								from = value4;
							}
							if (!HasLos(from, item, useMeleeLos))
							{
								continue;
							}
						}
						if (!excludeUnwalkable || item.Walkable)
						{
							value.Add(item.CoordinatesInGrid);
						}
					}
					return PatternGridData.Create(value, disposable: true);
				}
			}
		}
	}

	private static void CollectDestructibleNodes(HashSet<CustomGridNodeBase> nodesOut)
	{
		foreach (DestructibleEntity destructibleEntity in Game.Instance.State.DestructibleEntities)
		{
			foreach (CustomGridNodeBase occupiedNode in destructibleEntity.GetOccupiedNodes())
			{
				nodesOut.Add(occupiedNode);
			}
		}
	}

	private void CollectWideRayLineOrigins(CustomGridGraph graph, CustomGridNodeBase checkLosFromNode, CustomGridNodeBase applicationNode, Vector2 patternDirection, bool useMeleeLos, Dictionary<CustomGridNodeBase, CustomGridNodeBase> lineOriginsOut)
	{
		List<Vector2Int> value;
		using (CollectionPool<List<Vector2Int>, Vector2Int>.Get(out value))
		{
			Vector2Int wideRayWidthDirection = GridPatterns.GetWideRayWidthDirection(patternDirection);
			(int First, int Last) wideRayLineOffsets = GridPatterns.GetWideRayLineOffsets(WideRayWidth);
			int item = wideRayLineOffsets.First;
			int item2 = wideRayLineOffsets.Last;
			for (int i = item; i <= item2; i++)
			{
				CustomGridNodeBase wideRayLineOrigin = GetWideRayLineOrigin(graph, checkLosFromNode, wideRayWidthDirection * i, useMeleeLos);
				value.Clear();
				GridPatterns.GetWideRayLine(value, Radius, patternDirection, i);
				foreach (Vector2Int item3 in value)
				{
					Vector2Int vector2Int = applicationNode.CoordinatesInGrid + item3;
					CustomGridNodeBase node = graph.GetNode(vector2Int.x, vector2Int.y);
					if (node != null)
					{
						lineOriginsOut.TryAdd(node, wideRayLineOrigin);
					}
				}
			}
		}
	}

	private static CustomGridNodeBase GetWideRayLineOrigin(CustomGridGraph graph, CustomGridNodeBase checkLosFromNode, Vector2Int shift, bool useMeleeLos)
	{
		Vector2Int vector2Int = checkLosFromNode.CoordinatesInGrid + shift;
		CustomGridNodeBase node = graph.GetNode(vector2Int.x, vector2Int.y);
		if (node == null || !node.Walkable || !(node.GetHeightGap(checkLosFromNode) <= 1.6f) || !HasLos(checkLosFromNode, node, useMeleeLos))
		{
			return checkLosFromNode;
		}
		return node;
	}

	private static bool HasLos(CustomGridNodeBase from, CustomGridNodeBase to, bool useMeleeLos)
	{
		if (!useMeleeLos)
		{
			return LosCalculations.HasLos(from, default(IntRect), to, default(IntRect));
		}
		return from.HasMeleeLos(to);
	}

	public OrientedPatternData GetOriented(CustomGridNodeBase checkLosFromNode, [NotNull] CustomGridNodeBase applicationNode, Vector3 direction, bool isIgnoreLos = false, bool isIgnoreLevelDifference = false, bool isDirectional = false, bool coveredTargetsOnly = false, bool useMeleeLos = false, bool excludeUnwalkable = false, RangeClip rangeClip = default(RangeClip), CasterClip casterClip = default(CasterClip), ConeBase coneBase = default(ConeBase))
	{
		PatternGridData orientedGridData = GetOrientedGridData(checkLosFromNode, applicationNode, direction, isIgnoreLos, isIgnoreLevelDifference, isDirectional, coveredTargetsOnly, useMeleeLos, Size.Medium, excludeUnwalkable, rangeClip, casterClip, coneBase);
		CustomGridGraph graph = (CustomGridGraph)applicationNode.Graph;
		ReadonlyList<CustomGridNodeBase> nodes = orientedGridData.Select((Vector2Int i) => graph.GetNode(i.x, i.y)).ToTempList();
		PatternGridData mainCells = GetMainCells(applicationNode, direction);
		return new OrientedPatternData(nodes, applicationNode, in mainCells);
	}

	private PatternGridData GetMainCells(CustomGridNodeBase applicationNode, Vector3 direction)
	{
		if (Type != PatternType.WideRay || !OnlyAimedLineIsMainPattern || WideRayWidth <= 1)
		{
			return PatternGridData.Empty;
		}
		return GridPatterns.ConstructWideRayPattern(Radius, GetPatternDirection(direction), 1).Move(applicationNode.CoordinatesInGrid);
	}

	private static Vector2 GetPatternDirection(Vector3 direction)
	{
		if (!((double)direction.sqrMagnitude < 0.0001))
		{
			return direction.To2D().normalized;
		}
		return Vector2.down;
	}

	public static AoEPattern Ray(int length)
	{
		return new AoEPattern
		{
			m_Type = PatternType.Ray,
			m_Radius = length
		};
	}

	public static AoEPattern Cone(int angle, int radius)
	{
		return new AoEPattern
		{
			m_Type = PatternType.Cone,
			m_Radius = radius,
			m_Angle = angle
		};
	}

	public static AoEPattern Sector(int angle, int radius)
	{
		return new AoEPattern
		{
			m_Type = PatternType.Sector,
			m_Radius = radius,
			m_Angle = angle
		};
	}

	public static AoEPattern Circle(int radius)
	{
		return new AoEPattern
		{
			m_Type = PatternType.Circle,
			m_Radius = radius
		};
	}

	public static AoEPattern CopyAndOverrideRadius(AoEPattern pattern, int radius)
	{
		return new AoEPattern
		{
			m_Blueprint = pattern.m_Blueprint,
			m_Type = pattern.m_Type,
			m_Radius = radius,
			m_Angle = pattern.m_Angle,
			m_ConeBaseWidth = pattern.m_ConeBaseWidth,
			m_WideRayWidth = pattern.m_WideRayWidth,
			m_OnlyAimedLineIsMainPattern = pattern.m_OnlyAimedLineIsMainPattern
		};
	}

	public static AoEPattern FromBlueprint(BlueprintAttackPattern blueprint)
	{
		return new AoEPattern
		{
			m_Type = PatternType.Custom,
			m_Blueprint = blueprint.ToReference<BlueprintAttackPatternReference>()
		};
	}

	public static Vector3 GetCastDirection(PatternType patternType, CustomGridNodeBase casterNode, CustomGridNodeBase castNode, CustomGridNodeBase targetNode)
	{
		Vector3 result = targetNode.Vector3Position - casterNode.Vector3Position;
		if (CanPatternBeDirectional(patternType))
		{
			Vector3 vector = (((targetNode.Vector3Position - castNode.Vector3Position).sqrMagnitude < 1f) ? (targetNode.Vector3Position - casterNode.Vector3Position) : (targetNode.Vector3Position - castNode.Vector3Position));
			result = new Vector3(vector.x, result.y, vector.z);
		}
		return result;
	}

	private static bool CanPatternBeDirectional(PatternType patternType)
	{
		if (patternType != PatternType.Ray && patternType != PatternType.WideRay && patternType != PatternType.Cone)
		{
			return patternType == PatternType.Sector;
		}
		return true;
	}
}
