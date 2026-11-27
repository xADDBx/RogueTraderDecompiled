using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;

[TypeId("bc23117a326f4ecebd9ac8ac952d6eca")]
public class AbilityTargetIsReachable : BlueprintComponent, IAbilityTargetRestriction
{
	public bool CheckNodeOnUnitOccupation;

	public bool IsTargetRestrictionPassed(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		CustomGridNodeBase nearestNode = target.NearestNode;
		CustomGridNodeBase nearestNodeXZ = casterPosition.GetNearestNodeXZ();
		if (nearestNode == null || nearestNodeXZ == null)
		{
			return false;
		}
		if (nearestNode.Area != nearestNodeXZ.Area && !ability.Caster.CanEnterUnwalkableNode(nearestNode))
		{
			return false;
		}
		if (CheckNodeOnUnitOccupation)
		{
			return !IsOccupiedByOtherUnit(ability, nearestNode);
		}
		return true;
	}

	private static bool IsOccupiedByOtherUnit(AbilityData ability, CustomGridNodeBase targetNode)
	{
		MechanicEntity caster = ability.Caster;
		if (caster == null)
		{
			return false;
		}
		if (targetNode == caster.GetNearestNodeXZ())
		{
			return true;
		}
		NodeList nodes = GridAreaHelper.GetNodes(targetNode, caster.SizeRect);
		foreach (BaseUnitEntity allBaseAwakeUnit in Game.Instance.State.AllBaseAwakeUnits)
		{
			if (allBaseAwakeUnit == caster || allBaseAwakeUnit.LifeState.IsDead)
			{
				continue;
			}
			foreach (CustomGridNodeBase occupiedNode in allBaseAwakeUnit.GetOccupiedNodes())
			{
				if (nodes.Contains(occupiedNode))
				{
					return true;
				}
			}
		}
		return false;
	}

	public string GetAbilityTargetRestrictionUIText(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		return BlueprintRoot.Instance.LocalizedTexts.Reasons.CanNotReachTarget;
	}
}
