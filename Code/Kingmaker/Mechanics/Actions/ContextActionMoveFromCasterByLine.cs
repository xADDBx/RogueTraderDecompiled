using JetBrains.Annotations;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Units;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.View;
using UnityEngine;

namespace Kingmaker.Mechanics.Actions;

[TypeId("bedb007370b34bac85f110b30e5914d0")]
public class ContextActionMoveFromCasterByLine : ContextAction
{
	[SerializeField]
	private ContextValue m_Cells;

	[SerializeField]
	private bool m_UseForceMove;

	[SerializeField]
	private bool m_ProvokeAttackOfOpportunity;

	[SerializeField]
	private bool m_IgnoreThreateningArea;

	public override string GetCaption()
	{
		return $"Move directly from caster for {m_Cells} cells";
	}

	protected override void RunAction()
	{
		if (base.Target.Entity == null)
		{
			Element.LogError(this, "Target unit is missing");
			return;
		}
		int distanceInCells = m_Cells.Calculate(base.Context);
		if (m_UseForceMove)
		{
			ForceMove(distanceInCells);
			return;
		}
		CustomGridNodeBase nearestNodeXZ = base.Caster.Position.GetNearestNodeXZ();
		if (nearestNodeXZ != null)
		{
			CustomGridNodeBase nearestNodeXZ2 = base.TargetEntity.Position.GetNearestNodeXZ();
			if (nearestNodeXZ2 != null)
			{
				int gridDirection = nearestNodeXZ.CoordinatesInGrid.Direction(nearestNodeXZ2.CoordinatesInGrid);
				PathMove(nearestNodeXZ2, gridDirection, distanceInCells);
			}
		}
	}

	private void ForceMove(int distanceInCells)
	{
		MechanicEntity caster = base.Caster;
		EventBus.RaiseEvent(delegate(IUnitGetAbilityPush h)
		{
			h.HandleUnitResultPush(distanceInCells, caster, base.Target.Entity, caster.Position);
		});
	}

	private void PathMove(CustomGridNodeBase directionPoint, int gridDirection, int distanceInCells)
	{
		MechanicEntity mechanicEntity = base.Target?.Entity;
		UnitEntity targetEntity = mechanicEntity as UnitEntity;
		if (targetEntity == null || targetEntity.View == null)
		{
			return;
		}
		UnitMovementAgentBase agent = targetEntity.MaybeMovementAgent;
		if ((object)agent == null || !targetEntity.CanMove)
		{
			return;
		}
		CustomGridNodeBase endNode = FindTraversableLineEnd(targetEntity, agent, directionPoint, gridDirection, distanceInCells);
		if (endNode == null)
		{
			return;
		}
		targetEntity.LookAt(endNode.Vector3Position);
		MechanicsContext context = base.Context;
		ForcedMoveParams parameters = new ForcedMoveParams(m_ProvokeAttackOfOpportunity, m_IgnoreThreateningArea, passThroughUnits: true);
		UnitForcedMoveService.Instance.TryMoveToNode(targetEntity, endNode, parameters, (WarhammerPathPlayer path) => WarhammerPathHelper.ConstructTrimmedTraversablePath(path, agent), delegate
		{
			EventBus.RaiseEvent(delegate(IUnitAbilityNonPushForceMoveHandler h)
			{
				h.HandleUnitNonPushForceMove(directionPoint.CellDistanceTo(endNode), context, targetEntity);
			});
		});
	}

	[CanBeNull]
	private static CustomGridNodeBase FindTraversableLineEnd(UnitEntity unit, UnitMovementAgentBase agent, CustomGridNodeBase fromNode, int gridDirection, int distanceInCells)
	{
		CustomGridNodeBase result = null;
		CustomGridNodeBase nodeTo = fromNode;
		IWarhammerTraversalProvider warhammerTraversalProvider = (IWarhammerTraversalProvider)agent.TraversalProvider;
		BlockMode blockMode = unit.View.BlockMode;
		for (int i = 0; i < distanceInCells; i++)
		{
			if (!warhammerTraversalProvider.TryGetTraversableNodeAlongDirection(nodeTo, gridDirection, blockMode, out nodeTo))
			{
				break;
			}
			if (unit.CanStandHere(nodeTo))
			{
				result = nodeTo;
			}
		}
		return result;
	}
}
