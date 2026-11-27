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
[ComponentName("Predicates/AbilityTargetNoCoverBetweenCasterAndTarget")]
[TypeId("ef4db0d0492bc9f49a2cfb144a78f8c0")]
[KDB("Цель абилки может быть выбрана, только если на прямой между ней и кастером нет укрытий: непроходимых клеток и заборов выше 0.5м (халф-кавер) или проходимых клеток выше 1.5м (фулл-кавер). Высота считается от пола того из двоих, кто стоит выше, поэтому уступ, на котором стоит цель или кастер, укрытием не считается.")]
public class AbilityTargetNoCoverBetweenCasterAndTarget : BlueprintComponent, IAbilityTargetRestriction
{
	private readonly struct NoCoverAboveFloor : Linecast.ICanTransitionBetweenCells
	{
		private readonly int m_FloorHeight;

		public NoCoverAboveFloor(int floorHeight)
		{
			m_FloorHeight = floorHeight;
		}

		public bool CanTransitionBetweenCells(CustomGridNodeBase nodeFrom, CustomGridNodeBase nodeTo, Vector3 transitionPosition, float distanceFactor)
		{
			if (nodeFrom.HasFenceWithNode(nodeTo, out var fenceHeight) && fenceHeight - m_FloorHeight > 500)
			{
				return false;
			}
			int num = (nodeTo.Walkable ? 1500 : 500);
			return nodeTo.position.y - m_FloorHeight <= num;
		}
	}

	public bool IsTargetRestrictionPassed(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		CustomGridNodeBase nearestNode = target.NearestNode;
		if (nearestNode == null)
		{
			return false;
		}
		int floorHeight = (int)(Mathf.Max(target.Point.y, casterPosition.y) * 1000f);
		NoCoverAboveFloor condition = new NoCoverAboveFloor(floorHeight);
		GraphHitInfo hit;
		return !Linecast.LinecastGrid(nearestNode.Graph, target.Point, casterPosition, nearestNode, out hit, ref condition);
	}

	public string GetAbilityTargetRestrictionUIText(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		return BlueprintRoot.Instance.LocalizedTexts.Reasons.ObstacleBetweenCasterAndTarget;
	}
}
