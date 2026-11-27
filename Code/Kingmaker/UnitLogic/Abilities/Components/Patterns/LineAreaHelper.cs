using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components.Patterns;

public static class LineAreaHelper
{
	private readonly struct CollectLineNodesCallback : Linecast.ICanTransitionBetweenCells
	{
		private readonly List<CustomGridNodeBase> m_Nodes;

		private readonly int m_MaxSize;

		public CollectLineNodesCallback(List<CustomGridNodeBase> nodes, int maxSize)
		{
			m_Nodes = nodes;
			m_MaxSize = maxSize;
		}

		public bool CanTransitionBetweenCells(CustomGridNodeBase nodeFrom, CustomGridNodeBase nodeTo, Vector3 transitionPosition, float distanceFactor)
		{
			if (m_MaxSize > 0 && m_Nodes.Count >= m_MaxSize)
			{
				return false;
			}
			m_Nodes.Add(nodeFrom);
			return true;
		}
	}

	public const int UnlimitedRange = 0;

	public static void CollectLineNodes([NotNull] CustomGridNodeBase startNode, [NotNull] CustomGridNodeBase endNode, bool forceCardinal, bool ignoreLos, int maxRange, [NotNull] List<CustomGridNodeBase> lineNodes)
	{
		lineNodes.Clear();
		Vector3 vector = endNode.Vector3Position;
		CustomGridNodeBase item = endNode;
		if (forceCardinal)
		{
			Vector3 vector2 = endNode.Vector3Position - startNode.Vector3Position;
			if (Mathf.Abs(vector2.x) > Mathf.Abs(vector2.z))
			{
				vector2.z = 0f;
			}
			else
			{
				vector2.x = 0f;
			}
			vector = startNode.Vector3Position + vector2;
			if (ObstacleAnalyzer.GetNearestNode(vector).node is CustomGridNodeBase customGridNodeBase)
			{
				item = customGridNodeBase;
			}
		}
		Vector3 vector3Position = startNode.Vector3Position;
		CollectLineNodesCallback condition = new CollectLineNodesCallback(lineNodes, maxRange);
		NNConstraint constraint = (ignoreLos ? NNConstraint.None : NNConstraint.Default);
		Linecast.LinecastGrid2(startNode.Graph, vector3Position, vector, startNode, out var _, constraint, ref condition);
		if (maxRange <= 0 || lineNodes.Count < maxRange)
		{
			lineNodes.Add(item);
		}
	}

	public static void BridgeCutCorners([NotNull] List<CustomGridNodeBase> lineNodes)
	{
		for (int num = lineNodes.Count - 1; num > 0; num--)
		{
			CustomGridNodeBase customGridNodeBase = lineNodes[num - 1];
			CustomGridNodeBase customGridNodeBase2 = lineNodes[num];
			if (!customGridNodeBase.ContainsConnection(customGridNodeBase2))
			{
				CustomGridNodeBase customGridNodeBase3 = FindBridge(customGridNodeBase, customGridNodeBase2);
				if (customGridNodeBase3 != null)
				{
					lineNodes.Insert(num, customGridNodeBase3);
				}
			}
		}
	}

	[CanBeNull]
	public static CustomGridNodeBase FindBridge([NotNull] CustomGridNodeBase from, [NotNull] CustomGridNodeBase to)
	{
		if (!PathExtras.IsDiagonal(from, to))
		{
			return null;
		}
		int num = from.CoordinatesInGrid.Direction(to.CoordinatesInGrid);
		CustomGridNodeBase neighbourAlongDirection = from.GetNeighbourAlongDirection(CustomGraphHelper.LeftNeighbourDirection[num]);
		if (neighbourAlongDirection != null && neighbourAlongDirection.ContainsConnection(to))
		{
			return neighbourAlongDirection;
		}
		CustomGridNodeBase neighbourAlongDirection2 = from.GetNeighbourAlongDirection(CustomGraphHelper.RightNeighbourDirection[num]);
		if (neighbourAlongDirection2 == null || !neighbourAlongDirection2.ContainsConnection(to))
		{
			return null;
		}
		return neighbourAlongDirection2;
	}

	[CanBeNull]
	public static AreaEffectEntity SpawnLineArea([NotNull] AbilityExecutionContext context, [NotNull] BlueprintAbilityAreaEffect areaEffect, [NotNull] TargetWrapper target, [NotNull] List<CustomGridNodeBase> lineNodes, [NotNull] CustomGridNodeBase applicationNode, TimeSpan? duration)
	{
		OrientedPatternData pattern = new OrientedPatternData(lineNodes, applicationNode);
		OverrideAreaEffectPatternData value = new OverrideAreaEffectPatternData(pattern, overridePatternWithAttackPattern: true);
		return AreaEffectsController.Spawn(context, areaEffect, target, duration, value);
	}

	public static void RaiseApplyEffectForUnitsInside([CanBeNull] AbilityExecutionContext context, [CanBeNull] AreaEffectEntity area)
	{
		if (context == null || area == null || area.Blueprint.IsAllArea)
		{
			return;
		}
		foreach (BaseUnitEntity unit in Game.Instance.State.AllBaseUnits)
		{
			if (!unit.LifeState.IsDead && unit.IsInGame && area.Contains(unit) && (area.AffectEnemies || !context.Caster.IsEnemy(unit)))
			{
				EventBus.RaiseEvent(delegate(IApplyAbilityEffectHandler h)
				{
					h.OnTryToApplyAbilityEffect(context, new AbilityDeliveryTarget(unit));
				});
			}
		}
	}
}
