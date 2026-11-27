using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Units;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.Mechanics.Actions;

[TypeId("8cfda13e37ea4234a6015ed326d9ceb3")]
public class ContextActionMoveOutsideZone : ContextAction
{
	private const int ESCAPE_RADIUS = 10;

	[SerializeField]
	[SerializeReference]
	private PositionEvaluator m_TargetPoint;

	[SerializeField]
	private AoEPattern m_Zone;

	[SerializeField]
	private bool m_UseForceMove;

	[SerializeField]
	private bool m_ProvokeAttackOfOpportunity;

	public override string GetCaption()
	{
		return $"Move unit out of {m_Zone} in {m_TargetPoint}";
	}

	protected override void RunAction()
	{
		MechanicEntity target = base.TargetEntity;
		MechanicsContext context = base.Context;
		Vector3 targetPoint = m_TargetPoint.GetValue();
		CustomGridNodeBase directionPoint = targetPoint.GetNearestNodeXZ();
		CustomGridNodeBase unitCell = (CustomGridNodeBase)AstarPath.active.GetNearest(target.Position).node;
		if (target.MaybeMovementAgent == null)
		{
			return;
		}
		BaseUnitEntity unit = target as BaseUnitEntity;
		if (unit != null)
		{
			TurnBasedPathfindingService.Instance.FindAllReachableTiles_Delayed(unit.View.MovementAgent, target.Position, 10f, delegate(Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
			{
				OnReachableCalculated(context, unit, target, targetPoint, directionPoint, unitCell, reachable);
			}, ignoreThreateningAreaCost: true);
		}
	}

	private void OnReachableCalculated(MechanicsContext context, BaseUnitEntity unit, MechanicEntity target, Vector3 targetPoint, CustomGridNodeBase directionPoint, CustomGridNodeBase unitCell, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
	{
		if (reachable != null && reachable.Count != 0)
		{
			CustomGridNodeBase customGridNodeBase = FindEscapeCell(context, unit, target, directionPoint, unitCell, reachable);
			if (customGridNodeBase != null)
			{
				MoveToEscapeCell(context, target, targetPoint, customGridNodeBase);
			}
		}
	}

	[CanBeNull]
	private CustomGridNodeBase FindEscapeCell(MechanicsContext context, BaseUnitEntity unit, MechanicEntity target, CustomGridNodeBase directionPoint, CustomGridNodeBase unitCell, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
	{
		IOrderedEnumerable<KeyValuePair<GraphNode, WarhammerPathPlayerCell>> orderedEnumerable = reachable.OrderBy((KeyValuePair<GraphNode, WarhammerPathPlayerCell> x) => x.Value.Length);
		int num = int.MaxValue;
		OrientedPatternData zone = ((directionPoint != null) ? m_Zone.GetOriented(context.MainTarget.NearestNode, directionPoint.Vector3Position - target.Position) : OrientedPatternData.Empty);
		List<GraphNode> list = new List<GraphNode>();
		foreach (var (graphNode2, cellData) in orderedEnumerable)
		{
			if (IsValidEscapeCell(target, unitCell, in zone, graphNode2, cellData))
			{
				if ((int)cellData.Length > num)
				{
					break;
				}
				num = (int)cellData.Length;
				list.Add(graphNode2);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		return (CustomGridNodeBase)list[unit.Random.Range(0, list.Count)];
	}

	private static bool IsValidEscapeCell(MechanicEntity target, CustomGridNodeBase unitCell, in OrientedPatternData zone, GraphNode cell, WarhammerPathPlayerCell cellData)
	{
		if (cell == null || cell == unitCell || !cellData.IsCanStand)
		{
			return false;
		}
		if (cell is CustomGridNodeBase node && zone.Contains(node))
		{
			return false;
		}
		return target.CanStandHere(cell);
	}

	private void MoveToEscapeCell(MechanicsContext context, MechanicEntity target, Vector3 targetPoint, CustomGridNodeBase escapeCell)
	{
		int distance = target.Position.GetNearestNodeXZ().CellDistanceTo(escapeCell);
		if (m_UseForceMove)
		{
			ForceEscape(context, target, targetPoint, distance);
		}
		else
		{
			PathMoveToEscapeCell(context, target, escapeCell, distance);
		}
	}

	private static void ForceEscape(MechanicsContext context, MechanicEntity target, Vector3 targetPoint, int distance)
	{
		EventBus.RaiseEvent(delegate(IUnitGetAbilityPush h)
		{
			h.HandleUnitResultPush(distance, targetPoint, target, context.MaybeCaster);
		});
	}

	private void PathMoveToEscapeCell(MechanicsContext context, MechanicEntity target, CustomGridNodeBase escapeCell, int distance)
	{
		UnitEntity targetEntity = target as UnitEntity;
		if (targetEntity == null || targetEntity.View == null || !targetEntity.CanMove)
		{
			return;
		}
		ForcedMoveParams parameters = new ForcedMoveParams(m_ProvokeAttackOfOpportunity, ignoreThreateningArea: false, passThroughUnits: false);
		UnitForcedMoveService.Instance.TryMoveToNode(targetEntity, escapeCell, parameters, (WarhammerPathPlayer path) => ForcedPath.Construct(path), delegate
		{
			EventBus.RaiseEvent(delegate(IUnitAbilityNonPushForceMoveHandler h)
			{
				h.HandleUnitNonPushForceMove(distance, context, targetEntity);
			});
		});
	}
}
