using System.Collections.Generic;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Abilities.Components;

[KDB("Компонент для использования абилки, как вспомогательной контурной, с доставкой эффектов через полноценный каст \r\nабилки с поддержкой \"волны\". Если скорость волны установлена, то эффекты будут доставляться со скоростью, \r\nпропорциональной расстоянию от точки каста до цели.")]
[TypeId("4b13e2a6b1eb9af4d82d6dcfcdd865be")]
public class ContourTargetsAbility : AbilitySelectTarget
{
	[KDB("Скорость расхождения волны. 0 - волны нет, все цели контура получают эффект одновременно.")]
	[SerializeField]
	private Feet _spreadSpeedPerSecond;

	public override IEnumerable<TargetWrapper> Select(AbilityExecutionContext context, TargetWrapper anchor)
	{
		return context.HandedCast?.Targets ?? BuildContourAround(context, anchor);
	}

	public override float? GetSpreadSpeedMps()
	{
		float meters = _spreadSpeedPerSecond.Meters;
		if (!(meters <= 1E-06f))
		{
			return meters;
		}
		return null;
	}

	private static List<TargetWrapper> BuildContourAround(AbilityExecutionContext context, TargetWrapper anchor)
	{
		List<TargetWrapper> result = new List<TargetWrapper>();
		MechanicEntity maybeCaster = context.MaybeCaster;
		if (maybeCaster == null || anchor == null)
		{
			PFLog.Default.Error(context.AbilityBlueprint, "Cannot build a contour: caster or anchor is missing");
			return result;
		}
		HashSet<CustomGridNodeBase> value;
		using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			ContourDeliveryHelper.CollectCoreNodesFromTarget(anchor.Entity, anchor.NearestNode, value);
			using PatternContour patternContour = PatternContour.Build(maybeCaster, context.Ability, value);
			patternContour.CollectCellDeliveriesTargets(result);
			return result;
		}
	}
}
