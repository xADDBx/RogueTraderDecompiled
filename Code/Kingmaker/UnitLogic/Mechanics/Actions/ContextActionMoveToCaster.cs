using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Units;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.Utility;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("80bcc9b54f1a4ae2849b8f449d86e0ea")]
public class ContextActionMoveToCaster : ContextAction
{
	[SerializeField]
	private bool m_ProvokeAttackOfOpportunity;

	[SerializeField]
	[KDB("Цель двигается к кастеру не дальше, чем позволяет её максимум MP.")]
	private bool m_LimitByMaxMovementPoints;

	public override string GetCaption()
	{
		if (!m_LimitByMaxMovementPoints)
		{
			return "Move to caster";
		}
		return "Move to caster within max MP";
	}

	protected override void RunAction()
	{
		MechanicEntity caster = base.Caster;
		BaseUnitEntity casterEntity = caster as BaseUnitEntity;
		if (casterEntity == null)
		{
			return;
		}
		caster = base.Target?.Entity;
		BaseUnitEntity targetEntity = caster as BaseUnitEntity;
		if (targetEntity != null && !(targetEntity.View == null) && targetEntity.CanMove)
		{
			float? maxLength = (m_LimitByMaxMovementPoints ? new float?(targetEntity.CombatState.ActionPointsBlueMax) : null);
			ForcedMoveParams parameters = new ForcedMoveParams(m_ProvokeAttackOfOpportunity, ignoreThreateningArea: false, passThroughUnits: false);
			UnitForcedMoveService.Instance.MoveToEntity(targetEntity, casterEntity, parameters, (WarhammerPathPlayer path) => BuildPathToCaster(path, targetEntity, casterEntity, maxLength), null);
		}
	}

	[CanBeNull]
	private static ForcedPath BuildPathToCaster(WarhammerPathPlayer path, BaseUnitEntity targetEntity, BaseUnitEntity casterEntity, float? maxLength)
	{
		if (path.CompleteState == PathCompleteState.Partial)
		{
			return BuildPathToClosestReachableNode(path, targetEntity, casterEntity, maxLength);
		}
		if (maxLength.HasValue)
		{
			return WarhammerPathHelper.ConstructPathTrimmedByLength(path, targetEntity, maxLength.Value);
		}
		if (path.vectorPath.Count > 0)
		{
			List<Vector3> vectorPath = path.vectorPath;
			CustomGridNodeBase nearestNodeXZ = vectorPath[vectorPath.Count - 1].GetNearestNodeXZ();
			if (nearestNodeXZ != null && !targetEntity.CanStandHere(nearestNodeXZ))
			{
				path.vectorPath.RemoveAt(path.vectorPath.Count - 1);
			}
		}
		return ForcedPath.Construct(path);
	}

	[CanBeNull]
	private static ForcedPath BuildPathToClosestReachableNode(WarhammerPathPlayer path, BaseUnitEntity targetEntity, BaseUnitEntity casterEntity, float? maxLength)
	{
		Dictionary<GraphNode, WarhammerPathPlayerCell> allNodesAndReset = path.GetAllNodesAndReset();
		if (allNodesAndReset == null)
		{
			return null;
		}
		int num = DistanceToCaster(targetEntity.Position, targetEntity, casterEntity);
		float num2 = 0f;
		GraphNode graphNode = null;
		foreach (KeyValuePair<GraphNode, WarhammerPathPlayerCell> item in allNodesAndReset)
		{
			item.Deconstruct(out var key, out var value);
			GraphNode graphNode2 = key;
			WarhammerPathPlayerCell warhammerPathPlayerCell = value;
			CustomGridNodeBase customGridNodeBase = (CustomGridNodeBase)graphNode2;
			if (warhammerPathPlayerCell.IsCanStand && !(warhammerPathPlayerCell.Length > maxLength) && targetEntity.CanStandHere(customGridNodeBase))
			{
				int num3 = DistanceToCaster(customGridNodeBase.Vector3Position, targetEntity, casterEntity);
				bool num4 = num3 < num;
				bool flag = graphNode != null && num3 == num && warhammerPathPlayerCell.Length < num2;
				if (num4 || flag)
				{
					graphNode = customGridNodeBase;
					num = num3;
					num2 = warhammerPathPlayerCell.Length;
				}
			}
		}
		if (graphNode == null)
		{
			return null;
		}
		return WarhammerPathHelper.ConstructPathTo(graphNode, allNodesAndReset);
	}

	private static int DistanceToCaster(Vector3 position, BaseUnitEntity targetEntity, BaseUnitEntity casterEntity)
	{
		return WarhammerGeometryUtils.DistanceToInCells(position, targetEntity.SizeRect, casterEntity.Position, casterEntity.SizeRect);
	}
}
