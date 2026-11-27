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
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.Mechanics.Actions;

[TypeId("66f6fdc539a947a0a28892b83dd5729f")]
public class ContextActionMoveToTargetOnShortestPath : ContextAction
{
	[SerializeField]
	[SerializeReference]
	private PositionEvaluator m_TargetPoint;

	[SerializeField]
	private bool m_ConsideringLenght;

	[SerializeField]
	[ShowIf("m_ConsideringLenght")]
	private ContextValue m_Cells;

	[SerializeField]
	private bool m_ProvokeAttackOfOpportunity;

	public override string GetCaption()
	{
		return $"Move unit to the {m_TargetPoint} on the shortest path";
	}

	protected override void RunAction()
	{
		MechanicEntity mechanicEntity = base.Target?.Entity;
		UnitEntity targetEntity = mechanicEntity as UnitEntity;
		if (targetEntity == null || targetEntity.View == null || m_TargetPoint == null || !targetEntity.CanMove)
		{
			return;
		}
		Vector3 targetPoint = m_TargetPoint.GetValue();
		int distanceInCells = m_Cells.Calculate(base.Context);
		CustomGridNodeBase targetNode = FindTargetNode(targetEntity, targetPoint, distanceInCells);
		if (targetNode == null)
		{
			return;
		}
		Vector3 startingPosition = targetEntity.Position;
		MechanicsContext context = base.Context;
		ForcedMoveParams parameters = new ForcedMoveParams(m_ProvokeAttackOfOpportunity, ignoreThreateningArea: false, passThroughUnits: false);
		UnitForcedMoveService.Instance.TryMoveToNode(targetEntity, targetNode, parameters, (WarhammerPathPlayer path) => BuildAdjustedPath(path, targetEntity, targetNode, distanceInCells), delegate
		{
			EventBus.RaiseEvent(delegate(IUnitAbilityNonPushForceMoveHandler h)
			{
				h.HandleUnitNonPushForceMove(startingPosition.GetNearestNodeXZ().CellDistanceTo(targetPoint.GetNearestNodeXZ()), context, targetEntity);
			});
		});
	}

	[CanBeNull]
	private ForcedPath BuildAdjustedPath(WarhammerPathPlayer path, UnitEntity targetEntity, CustomGridNodeBase targetNode, int distanceInCells)
	{
		if (m_ConsideringLenght && path.vectorPath.Count > distanceInCells + 1)
		{
			path.vectorPath.RemoveRange(distanceInCells + 1, path.vectorPath.Count - distanceInCells - 1);
		}
		if (!TryAdjustPathEndNode(path, targetEntity, targetNode))
		{
			return null;
		}
		return ForcedPath.Construct(path);
	}

	private static bool TryAdjustPathEndNode(WarhammerPathPlayer path, UnitEntity targetEntity, CustomGridNodeBase targetNode)
	{
		int num = path.vectorPath.Count - 1;
		List<CustomGridNodeBase> checkedNodes = new List<CustomGridNodeBase>();
		CustomGridNodeBase nearestNodeXZ = path.vectorPath[num].GetNearestNodeXZ();
		if (CanStop(targetEntity, nearestNodeXZ))
		{
			return true;
		}
		checkedNodes.Add(nearestNodeXZ);
		path.vectorPath.RemoveLast();
		num--;
		bool flag = false;
		while (num > 0 && !flag)
		{
			nearestNodeXZ = path.vectorPath[num].GetNearestNodeXZ();
			if (CanStop(targetEntity, nearestNodeXZ))
			{
				flag = true;
				continue;
			}
			checkedNodes.Add(nearestNodeXZ);
			path.vectorPath.RemoveLast();
			num--;
			IEnumerable<CustomGridNodeBase> nodesSpiralAround = GridAreaHelper.GetNodesSpiralAround(nearestNodeXZ, default(IntRect), 1, ignoreHeightDiff: false);
			CustomGridNodeBase customGridNodeBase = nodesSpiralAround.Where((CustomGridNodeBase node) => !checkedNodes.Contains(node) && node.Walkable && CanStop(targetEntity, node)).MinBy((CustomGridNodeBase node) => node.CellDistanceTo(targetNode));
			if (customGridNodeBase != null)
			{
				path.vectorPath.Add(customGridNodeBase.Vector3Position);
				flag = true;
			}
			else
			{
				checkedNodes.AddRange(nodesSpiralAround);
			}
		}
		if (flag)
		{
			return num > 0;
		}
		return false;
	}

	[CanBeNull]
	private static CustomGridNodeBase FindTargetNode(UnitEntity targetEntity, Vector3 targetPoint, int distanceInCells)
	{
		return (from node in GridAreaHelper.GetNodesSpiralAround(targetPoint.GetNearestNodeXZ(), new IntRect(0, 0, 0, 0), distanceInCells)
			where WarhammerBlockManager.Instance.CanUnitStandOnNode(targetEntity, node) && node.Walkable
			select node).MinBy((CustomGridNodeBase node) => node.CellDistanceTo(targetPoint.GetNearestNodeXZ()));
	}

	private static bool CanStop(UnitEntity targetEntity, CustomGridNodeBase node)
	{
		NodeList nodes = GridAreaHelper.GetNodes(node, targetEntity.SizeRect);
		return !WarhammerBlockManager.Instance.NodeContainsAnyExcept(in nodes, targetEntity.View.MovementAgent.Blocker);
	}
}
