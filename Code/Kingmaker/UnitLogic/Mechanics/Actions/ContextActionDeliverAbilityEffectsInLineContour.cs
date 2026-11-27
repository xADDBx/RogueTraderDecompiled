using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.Utility;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[KDB("Применяет эффекты заданных абилок по прямой линии, по одному применению на каждую клетку. В отличие от ContextActionDeliverAbilityEffectsInContour, форма жестко задана (линия) и модификаторы контура PatternContourModifier на неё не влияют.")]
[TypeId("a2ab036bb33e65c47bac563ded17798f")]
public class ContextActionDeliverAbilityEffectsInLineContour : ContextAction, IContourCellsProvider, IContourProvider
{
	public enum LineOriginSource
	{
		Target,
		Caster
	}

	public enum LineDirectionSource
	{
		AwayFromCaster,
		Left,
		Right
	}

	private const float RightAngleDegree = 90f;

	[KDB("Абилки, эффекты которых доставляются в каждую клетку линии.")]
	[SerializeField]
	private BlueprintAbilityReference[] m_DeliveredAbilities = new BlueprintAbilityReference[0];

	[KDB("Откуда пойдет линия (исключая саму указанную стартовую клетку)")]
	public LineOriginSource Origin;

	[KDB("Куда пойдет линия")]
	public LineDirectionSource Direction;

	[KDB("Длина линии в клетках, считая от клетки за стартовой")]
	public ContextValue Length = new ContextValue();

	public ReferenceArrayProxy<BlueprintAbility> ContourAbilities
	{
		get
		{
			BlueprintReference<BlueprintAbility>[] deliveredAbilities = m_DeliveredAbilities;
			return deliveredAbilities;
		}
	}

	public bool MatchesForPreview(AbilityData ability)
	{
		return true;
	}

	public override string GetCaption()
	{
		object arg = Direction;
		object arg2 = Origin;
		BlueprintAbilityReference[] deliveredAbilities = m_DeliveredAbilities;
		return $"Deliver ability effects in {arg} line from {arg2} ({((deliveredAbilities != null) ? deliveredAbilities.Length : 0)} abilities)";
	}

	protected override void RunAction()
	{
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		if (maybeCaster == null)
		{
			Element.LogError(this, "Caster is missing");
			return;
		}
		List<CustomGridNodeBase> value;
		using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			List<TargetWrapper> value2;
			using (CollectionPool<List<TargetWrapper>, TargetWrapper>.Get(out value2))
			{
				CustomGridNodeBase customGridNodeBase = CollectLine(maybeCaster, maybeCaster.Position, base.AbilityContext, base.Target, value, value2);
				if (customGridNodeBase != null && value2.Count != 0)
				{
					ContourDeliveryHelper.DeliverToTargets(maybeCaster, value2, ContourAbilities, base.AbilityContext, new TargetWrapper(customGridNodeBase.Vector3Position));
				}
			}
		}
	}

	public void CollectContourCells(MechanicEntity caster, Vector3 casterPosition, AbilityData ability, TargetWrapper target, List<CustomGridNodeBase> cellsOut, List<TargetWrapper> targetsOut)
	{
		AbilityExecutionContext context = ((!(target != null)) ? null : ability?.CreateExecutionContext(target, casterPosition));
		CollectLine(caster, casterPosition, context, target, cellsOut, targetsOut);
	}

	[CanBeNull]
	private CustomGridNodeBase CollectLine(MechanicEntity caster, Vector3 casterPosition, [CanBeNull] MechanicsContext context, [CanBeNull] TargetWrapper target, List<CustomGridNodeBase> cellsOut, List<TargetWrapper> targetsOut)
	{
		if (caster == null || context == null || target == null)
		{
			return null;
		}
		CustomGridNodeBase nearestNodeXZUnwalkable = casterPosition.GetNearestNodeXZUnwalkable();
		if (nearestNodeXZUnwalkable == null)
		{
			return null;
		}
		CustomGridNodeBase customGridNodeBase = (target.IsPoint ? target.NearestNode : (target.Entity?.GetInnerNodeNearestToTarget(nearestNodeXZUnwalkable.Vector3Position) ?? target.Entity?.CurrentUnwalkableNode ?? target.NearestNode));
		if (customGridNodeBase == null)
		{
			return null;
		}
		CustomGridNodeBase innerNodeNearestToTarget = caster.GetInnerNodeNearestToTarget(nearestNodeXZUnwalkable, customGridNodeBase.Vector3Position);
		if (innerNodeNearestToTarget == null || customGridNodeBase == innerNodeNearestToTarget)
		{
			return null;
		}
		CustomGridNodeBase customGridNodeBase2 = ((Origin == LineOriginSource.Caster) ? innerNodeNearestToTarget : customGridNodeBase);
		int num = Length.Calculate(context);
		if (num <= 0)
		{
			return customGridNodeBase2;
		}
		Vector3 direction = Rotate(customGridNodeBase.Vector3Position - innerNodeNearestToTarget.Vector3Position);
		foreach (CustomGridNodeBase node in AoEPattern.Ray(num + 1).GetOriented(customGridNodeBase2, customGridNodeBase2, direction).Nodes)
		{
			if (node != customGridNodeBase2)
			{
				cellsOut.Add(node);
				BaseUnitEntity unit = node.GetUnit();
				MechanicEntity mechanicEntity = ((unit != null && unit != caster && !unit.IsExtra) ? unit : node.GetIntactCover());
				targetsOut.Add((mechanicEntity != null) ? new TargetWrapper(node.Vector3Position, null, mechanicEntity) : new TargetWrapper(node.Vector3Position));
			}
		}
		return customGridNodeBase2;
	}

	private Vector3 Rotate(Vector3 direction)
	{
		return Direction switch
		{
			LineDirectionSource.Left => Quaternion.Euler(0f, -90f, 0f) * direction, 
			LineDirectionSource.Right => Quaternion.Euler(0f, 90f, 0f) * direction, 
			_ => direction, 
		};
	}
}
