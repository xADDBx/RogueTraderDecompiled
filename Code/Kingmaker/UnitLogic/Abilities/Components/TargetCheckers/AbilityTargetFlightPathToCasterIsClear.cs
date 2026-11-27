using System.Runtime.InteropServices;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.ElementsSystem;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;

[AllowedOn(typeof(BlueprintAbility))]
[ComponentName("Predicates/AbilityTargetFlightPathToCasterIsClear")]
[TypeId("3afd735ef3ca8b94686a3d91d3364f31")]
[KDB("Цель абилки может быть выбрана, только если на прямой между ней и кастером нет препятствий над линией полёта (непроходимых клеток, стен и каверов выше 0.5м (халф-кавер) или проходимых клеток выше 1.5м (фулл-кавер)).")]
public class AbilityTargetFlightPathToCasterIsClear : BlueprintComponent, IAbilityTargetRestriction
{
	[StructLayout(LayoutKind.Sequential, Size = 1)]
	private readonly struct NoObstacleAboveLine : Linecast.ICanTransitionBetweenCells
	{
		public bool CanTransitionBetweenCells(CustomGridNodeBase nodeFrom, CustomGridNodeBase nodeTo, Vector3 transitionPosition, float distanceFactor)
		{
			int num = (int)(transitionPosition.y * 1000f);
			if (nodeFrom.HasFenceWithNode(nodeTo, out var fenceHeight) && fenceHeight - num > 500)
			{
				return false;
			}
			if (PathExtras.IsDiagonal(nodeFrom, nodeTo))
			{
				CustomGridGraph customGridGraph = (CustomGridGraph)nodeTo.Graph;
				if (IsObstacle(customGridGraph.GetNode(nodeFrom.XCoordinateInGrid, nodeTo.ZCoordinateInGrid), num) || IsObstacle(customGridGraph.GetNode(nodeTo.XCoordinateInGrid, nodeFrom.ZCoordinateInGrid), num))
				{
					return false;
				}
			}
			return !IsObstacle(nodeTo, num);
		}

		private static bool IsObstacle(GraphNode node, int lineHeight)
		{
			if (node is CustomGridNodeBase customGridNodeBase)
			{
				return customGridNodeBase.position.y - lineHeight > (customGridNodeBase.Walkable ? 1500 : 500);
			}
			return false;
		}
	}

	public bool IsTargetRestrictionPassed(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		CustomGridNodeBase nearestNode = target.NearestNode;
		if (nearestNode == null)
		{
			return false;
		}
		NoObstacleAboveLine condition = default(NoObstacleAboveLine);
		GraphHitInfo hit;
		return !Linecast.LinecastGrid(nearestNode.Graph, target.Point, casterPosition, nearestNode, out hit, ref condition);
	}

	public string GetAbilityTargetRestrictionUIText(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		return BlueprintRoot.Instance.LocalizedTexts.Reasons.ObstacleBetweenCasterAndTarget;
	}
}
