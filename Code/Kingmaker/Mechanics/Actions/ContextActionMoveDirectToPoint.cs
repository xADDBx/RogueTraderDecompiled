using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.View;
using UnityEngine;

namespace Kingmaker.Mechanics.Actions;

[TypeId("4fe5d760cc3d43949668a3634631c971")]
public class ContextActionMoveDirectToPoint : ContextActionMove
{
	[SerializeField]
	private ContextValue m_Cells;

	[SerializeField]
	private bool m_UseForceMove;

	[SerializeField]
	private bool m_UseJump;

	[SerializeField]
	private bool m_EndInTargetPoint;

	[SerializeField]
	private bool m_ProvokeAttackOfOpportunity;

	[SerializeField]
	private bool m_FromPoint;

	[SerializeField]
	private bool m_IgnoreThreateningArea;

	public override string GetCaption()
	{
		return $"Move direct to {m_TargetPoint}";
	}

	protected override void RunAction()
	{
		CustomGridNodeBase nearestNodeXZ = m_TargetPoint.GetValue().GetNearestNodeXZ();
		int num = m_Cells.Calculate(base.Context);
		CustomGridNodeBase nearestNodeXZ2;
		CustomGridNodeBase endPoint;
		if (!m_UseJump)
		{
			nearestNodeXZ2 = base.TargetEntity.Position.GetNearestNodeXZ();
			endPoint = ((!m_EndInTargetPoint || nearestNodeXZ2.CellDistanceTo(nearestNodeXZ) >= num) ? (m_FromPoint ? (m_TargetPoint.GetValue() + (base.TargetEntity.Position - m_TargetPoint.GetValue()).normalized * ((float)num * GraphParamsMechanicsCache.GridCellSize)).GetNearestNodeXZ() : (base.TargetEntity.Position + (m_TargetPoint.GetValue() - base.TargetEntity.Position).normalized * ((float)num * GraphParamsMechanicsCache.GridCellSize)).GetNearestNodeXZ()) : nearestNodeXZ);
		}
		else
		{
			nearestNodeXZ2 = base.Caster.Position.GetNearestNodeXZ();
			endPoint = ((!m_EndInTargetPoint || nearestNodeXZ2.CellDistanceTo(nearestNodeXZ) >= num) ? (m_FromPoint ? (m_TargetPoint.GetValue() + (base.Caster.Position - m_TargetPoint.GetValue()).normalized * ((float)num * GraphParamsMechanicsCache.GridCellSize)).GetNearestNodeXZ() : (base.Caster.Position + (m_TargetPoint.GetValue() - base.Caster.Position).normalized * ((float)num * GraphParamsMechanicsCache.GridCellSize)).GetNearestNodeXZ()) : nearestNodeXZ);
		}
		if (m_UseJump)
		{
			JumpMove(nearestNodeXZ2, endPoint);
		}
		else if (m_UseForceMove)
		{
			ForceMove(nearestNodeXZ2, endPoint);
		}
		else
		{
			PathMove(nearestNodeXZ2, endPoint, num);
		}
	}

	private void JumpMove(CustomGridNodeBase startPoint, CustomGridNodeBase endPoint)
	{
		UnitJumpMoveController.TryStartJump(base.Caster, startPoint.CellDistanceTo(endPoint), m_TargetPoint.GetValue());
	}

	private void ForceMove(CustomGridNodeBase startPoint, CustomGridNodeBase endPoint)
	{
		EventBus.RaiseEvent(delegate(IUnitGetAbilityPush h)
		{
			h.HandleUnitResultPush(startPoint.CellDistanceTo(endPoint), m_TargetPoint.GetValue(), base.Target.Entity, base.Caster);
		});
	}

	private void PathMove(CustomGridNodeBase startPoint, CustomGridNodeBase endPoint, int distanceInCells)
	{
		MechanicEntity mechanicEntity = base.Target?.Entity;
		UnitEntity targetEntity = mechanicEntity as UnitEntity;
		if (targetEntity == null || targetEntity.View == null || endPoint == null || !targetEntity.CanMove || !GridAreaHelper.TryGetStandableNode(targetEntity, endPoint, distanceInCells, out var targetNode))
		{
			return;
		}
		if (base.TargetEntity is AbstractUnitEntity abstractUnitEntity)
		{
			abstractUnitEntity.LookAt(targetNode.Vector3Position);
		}
		MechanicsContext context = base.Context;
		UnitMovementAgentBase agent = targetEntity.View.MovementAgent;
		ForcedMoveParams parameters = new ForcedMoveParams(m_ProvokeAttackOfOpportunity, m_IgnoreThreateningArea, passThroughUnits: true);
		UnitForcedMoveService.Instance.TryMoveToNode(targetEntity, targetNode, parameters, (WarhammerPathPlayer path) => WarhammerPathHelper.ConstructTrimmedTraversablePath(path, agent), delegate
		{
			EventBus.RaiseEvent(delegate(IUnitAbilityNonPushForceMoveHandler h)
			{
				h.HandleUnitNonPushForceMove(startPoint.CellDistanceTo(endPoint), context, targetEntity);
			});
		});
	}
}
