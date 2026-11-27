using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.View.Covers;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Conditions;

[TypeId("c7d85382057ab8045b08a6cfd58272e6")]
[KDB("Проверяет, стоит ли цель в укрытии от кастера. Кастер считается одной клеткой, поэтому направление на укрытие берётся от одной точки даже у существа крупнее 1х1 — от какой именно, задаёт CasterOrigin. Для цели крупнее одной клетки укрытие не определяется: проверка видит «нет укрытия» либо «нет линии видимости» — а «нет укрытия» проходит условие, если MinimalCover выставлен в None. Размеры берутся боевые: вне боя у существ из партии футпринт считается размером в одну клетку.")]
public class ContextConditionIsInCoverFromCaster : ContextCondition
{
	public enum CasterOriginType
	{
		Centre,
		NearestCellToTarget,
		CellInFrontOfCaster
	}

	[Tooltip("Which cell of the caster the cover direction is measured from. Centre matches a pattern cast on the caster itself. CellInFrontOfCaster matches a directional pattern for the unit that pattern aims at: the pattern takes its direction from the aim point, this condition from the unit being checked. Both matches hold while the attacking ability leaves UseBestShootingPosition off, since that flag can move the pattern's own origin.")]
	[KDB("Клетка кастера, от которой считается направление на укрытие. Centre — центр кастера, совпадает с точкой применения паттерна, скастованного в самого себя. NearestCellToTarget — ближайшая к цели клетка кастера. CellInFrontOfCaster — клетка сразу за границей кастера в сторону цели; с точкой применения направленного паттерна она совпадает для того юнита, в которого паттерн нацелен, для остальных накрытых — нет. Оба совпадения держатся, пока у атакующей абилки выключен UseBestShootingPosition: с ним паттерн может считать от другой клетки, а это поле за ним не следует.")]
	public CasterOriginType CasterOrigin;

	[KDB("Минимальное укрытие, при котором условие истинно: Half засчитывает и половинное, и полное, Full — только полное, None — что угодно, включая цель без укрытия. Случай «нет линии видимости» в это сравнение не попадает никогда, его решает CountNoLosAsCover. Поэтому Invisible здесь означает «истинно только когда линии видимости нет вовсе», а вместе с выключенным CountNoLosAsCover — условие, не истинное ни при каком укрытии.")]
	public LosCalculations.CoverType MinimalCover = LosCalculations.CoverType.Full;

	[KDB("Что делать, когда линии видимости до цели нет вовсе: включено — считать это укрытием, выключено — условие ложно. MinimalCover в этом случае не учитывается.")]
	public bool CountNoLosAsCover = true;

	protected override string GetConditionCaption()
	{
		return $"Check if target is in cover from the caster ({CasterOrigin})";
	}

	protected override bool CheckCondition()
	{
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		MechanicEntity entity = base.Target.Entity;
		if (maybeCaster == null || entity == null)
		{
			return false;
		}
		CustomGridNodeBase originNode = GetOriginNode(maybeCaster, entity);
		if (originNode == null)
		{
			return false;
		}
		LosCalculations.CoverType coverType = LosCalculations.GetWarhammerLos(originNode.Vector3Position, default(IntRect), entity).CoverType;
		if (coverType != LosCalculations.CoverType.Invisible)
		{
			return coverType >= MinimalCover;
		}
		return CountNoLosAsCover;
	}

	private CustomGridNodeBase GetOriginNode(MechanicEntity caster, MechanicEntity target)
	{
		return CasterOrigin switch
		{
			CasterOriginType.NearestCellToTarget => caster.GetInnerNodeNearestToTarget(target.Position), 
			CasterOriginType.CellInFrontOfCaster => GetCellInFrontOfCaster(caster, target), 
			_ => caster.CurrentUnwalkableNode, 
		};
	}

	private CustomGridNodeBase GetCellInFrontOfCaster(MechanicEntity caster, MechanicEntity target)
	{
		CustomGridNode currentUnwalkableNode = caster.CurrentUnwalkableNode;
		if (currentUnwalkableNode == null)
		{
			return null;
		}
		CustomGridNodeBase outerNodeNearestToTarget = caster.GetOuterNodeNearestToTarget(currentUnwalkableNode, target.Position);
		if (outerNodeNearestToTarget == null || !outerNodeNearestToTarget.Walkable)
		{
			return currentUnwalkableNode;
		}
		return outerNodeNearestToTarget;
	}
}
