using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View.Covers;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.Mechanics.Actions;

[TypeId("3dceeebfe2154b33b1ed2de319123fd6")]
public class ContextActionMoveToCoverFromCaster : ContextAction
{
	[SerializeField]
	private int m_movementRange;

	[SerializeField]
	private LosCalculations.CoverType[] m_coverTypesInPreferrableOrder;

	[SerializeField]
	[HideIf("RunFromCaster")]
	private bool MoveToCaster;

	[SerializeField]
	[HideIf("MoveToCaster")]
	private bool RunFromCaster;

	[SerializeField]
	private bool m_ProvokeAttackOfOpportunity;

	public override string GetCaption()
	{
		string text = "";
		if (MoveToCaster)
		{
			text = "closer ";
		}
		if (RunFromCaster)
		{
			text = "away ";
		}
		return "Move " + text + "to position with required cover from caster";
	}

	protected override void RunAction()
	{
		if (m_coverTypesInPreferrableOrder.Empty() || m_movementRange <= 0)
		{
			return;
		}
		MechanicEntity caster2 = base.Caster;
		BaseUnitEntity caster = caster2 as BaseUnitEntity;
		if (caster != null && base.Target?.Entity is BaseUnitEntity baseUnitEntity && !(baseUnitEntity.View == null))
		{
			MechanicsContext context = base.Context;
			TargetWrapper target = base.Target;
			Vector3 position = base.TargetEntity.Position;
			TurnBasedPathfindingService.Instance.FindAllReachableTiles_Delayed(baseUnitEntity.View.MovementAgent, position, m_movementRange, delegate(Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
			{
				OnReachableCalculated(context, caster, target, reachable);
			}, ignoreThreateningAreaCost: true);
		}
	}

	private void OnReachableCalculated(MechanicsContext context, BaseUnitEntity caster, TargetWrapper target, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
	{
		if (reachable != null && reachable.Count != 0)
		{
			GraphNode graphNode = FindBestCoverNode(context, caster, target, reachable);
			if (graphNode != null)
			{
				MoveToCoverCommand(target, graphNode);
			}
		}
	}

	[CanBeNull]
	private GraphNode FindBestCoverNode(MechanicsContext context, BaseUnitEntity caster, TargetWrapper target, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
	{
		if (target?.Entity == null)
		{
			return null;
		}
		Vector3 casterBestShootingPosition = GetCasterBestShootingPosition(context, caster, target);
		GraphNode node2 = target.Entity.CurrentNode.node;
		LosCalculations.CoverType coverTypeForNode = GetCoverTypeForNode(casterBestShootingPosition, caster, target, node2);
		Dictionary<LosCalculations.CoverType, List<GraphNode>> dictionary = (from node in reachable.Keys
			group node by GetCoverTypeForNode(casterBestShootingPosition, caster, target, node)).ToDictionary((IGrouping<LosCalculations.CoverType, GraphNode> group) => group.Key, (IGrouping<LosCalculations.CoverType, GraphNode> group) => group.ToList());
		GraphNode graphNode = null;
		LosCalculations.CoverType[] coverTypesInPreferrableOrder = m_coverTypesInPreferrableOrder;
		foreach (LosCalculations.CoverType coverType in coverTypesInPreferrableOrder)
		{
			if (coverType == coverTypeForNode && !MoveToCaster && !RunFromCaster)
			{
				break;
			}
			if (dictionary.TryGetValue(coverType, out var value) && !value.Empty())
			{
				IOrderedEnumerable<GraphNode> source = (MoveToCaster ? value.OrderBy((GraphNode node) => caster.DistanceTo(reachable[node].Position)) : ((!RunFromCaster) ? value.OrderBy((GraphNode node) => reachable[node].Length) : value.OrderByDescending((GraphNode node) => caster.DistanceTo(reachable[node].Position))));
				graphNode = source.FirstOrDefault((GraphNode node) => target.Entity.CanStandHere(node));
				if (graphNode != null)
				{
					break;
				}
			}
		}
		return graphNode;
	}

	private void MoveToCoverCommand(TargetWrapper target, GraphNode resultNode)
	{
		if (target?.Entity is BaseUnitEntity baseUnitEntity && !(baseUnitEntity.View == null))
		{
			ForcedMoveParams parameters = new ForcedMoveParams(m_ProvokeAttackOfOpportunity, ignoreThreateningArea: false, passThroughUnits: false);
			UnitForcedMoveService.Instance.TryMoveToNode(baseUnitEntity, (CustomGridNodeBase)resultNode, parameters, (WarhammerPathPlayer path) => ForcedPath.Construct(path), null);
		}
	}

	private static Vector3 GetCasterBestShootingPosition(MechanicsContext context, MechanicEntity caster, TargetWrapper target)
	{
		BlueprintAbility sourceAbility = context.SourceAbility;
		if (sourceAbility == null || !sourceAbility.UseBestShootingPosition)
		{
			return caster.Position;
		}
		return LosCalculations.GetBestShootingNode(caster.CurrentUnwalkableNode, caster.SizeRect, target.NearestNode, target.SizeRect).Vector3Position;
	}

	private static LosCalculations.CoverType GetCoverTypeForNode(Vector3 casterLosPosition, MechanicEntity caster, TargetWrapper target, GraphNode node)
	{
		return LosCalculations.GetWarhammerLos(casterLosPosition, caster.SizeRect, node.Vector3Position, target.SizeRect).CoverType;
	}
}
