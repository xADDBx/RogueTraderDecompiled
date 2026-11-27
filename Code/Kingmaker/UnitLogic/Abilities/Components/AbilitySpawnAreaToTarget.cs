using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Abilities.Components;

[AllowedOn(typeof(BlueprintAbility))]
[KDB("Вешается на абилку и прокладывает указанный ареа-эффект линией от кастера до цели. Паттерн указанной зоны не используется и будет перезаписан этой линией.")]
[TypeId("0e9b3cffe02e21648a0a66dac561a5e6")]
public class AbilitySpawnAreaToTarget : AbilityCustomLogic, IAbilityAoEPatternProvider
{
	[KDB("Паттерн указанной зоны будет перезаписан на линию от кастера до цели.")]
	[SerializeField]
	private BlueprintAbilityAreaEffectReference m_AreaEffect;

	public ContextDurationValue DurationValue;

	[KDB("Ограничивает длину линии в клетках. 0 — без ограничения. Считается ДО удаления клетки кастера, поэтому вместе с «не покрывать клетку кастера» видимая длина на клетку меньше, а значение 1 не даёт ничего.")]
	[SerializeField]
	private int m_MaxRangeCells;

	[KDB("Прокладывать линию сквозь стены и обрывы.")]
	[SerializeField]
	private bool m_IgnoreLos;

	[KDB("Добавлять клетку на каждом диагональном шаге мимо непроходимого угла, чтобы по линии можно было пройти без разрывов. Такие клетки идут сверх ограничения длины.")]
	[SerializeField]
	private bool m_BridgeCutCorners;

	[KDB("Не покрывать клетку, с которой кастуют. Нужно, когда зона что-то делает с тем, кто в неё вошёл (урон, бафф): иначе кастер получает это сразу при касте, не сделав ни шага.")]
	[SerializeField]
	private bool m_ExcludeCasterCell;

	public BlueprintAbilityAreaEffect AreaEffect => m_AreaEffect?.Get();

	public int MaxRangeCells => m_MaxRangeCells;

	public bool ExcludeCasterCell => m_ExcludeCasterCell;

	public bool IsIgnoreLos => m_IgnoreLos;

	public bool UseMeleeLos => false;

	public bool IsIgnoreLevelDifference => false;

	public int PatternAngle => 0;

	public bool CalculateAttackFromPatternCentre => false;

	public bool ExcludeUnwalkable => false;

	public TargetType Targets => TargetType.Any;

	public AoEPattern Pattern => null;

	public override void Cleanup(AbilityExecutionContext context)
	{
	}

	public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
	{
		BlueprintAbilityAreaEffect areaEffect = AreaEffect;
		if (areaEffect == null)
		{
			PFLog.Default.Error(context.AbilityBlueprint, "No area effect is set.");
			yield break;
		}
		CustomGridNodeBase nearestNodeXZUnwalkable = context.CastPosition.GetNearestNodeXZUnwalkable();
		CustomGridNodeBase nearestNodeXZUnwalkable2 = target.Point.GetNearestNodeXZUnwalkable();
		if (nearestNodeXZUnwalkable == null || nearestNodeXZUnwalkable2 == null)
		{
			PFLog.Default.Error(context.AbilityBlueprint, "No grid node under the cast position or the target, cannot lay the line.");
			yield break;
		}
		List<CustomGridNodeBase> list = new List<CustomGridNodeBase>();
		CollectNodes(nearestNodeXZUnwalkable, nearestNodeXZUnwalkable2, list);
		if (list.Count >= 1)
		{
			TimeSpan seconds = DurationValue.Calculate(context).Seconds;
			AreaEffectEntity area = LineAreaHelper.SpawnLineArea(context, areaEffect, target, list, nearestNodeXZUnwalkable, seconds);
			LineAreaHelper.RaiseApplyEffectForUnitsInside(context, area);
		}
	}

	public void OverridePattern(AoEPattern pattern)
	{
	}

	public OrientedPatternData GetOrientedPattern(IAbilityDataProviderForPattern ability, CustomGridNodeBase casterNode, CustomGridNodeBase targetNode, bool coveredTargetsOnly = false)
	{
		if (casterNode == null || targetNode == null)
		{
			return default(OrientedPatternData);
		}
		List<CustomGridNodeBase> value;
		using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			CollectNodes(casterNode, targetNode, value);
			return new OrientedPatternData(value, casterNode);
		}
	}

	private void CollectNodes(CustomGridNodeBase casterNode, CustomGridNodeBase targetNode, List<CustomGridNodeBase> nodes)
	{
		LineAreaHelper.CollectLineNodes(casterNode, targetNode, forceCardinal: false, m_IgnoreLos, m_MaxRangeCells, nodes);
		if (m_BridgeCutCorners)
		{
			LineAreaHelper.BridgeCutCorners(nodes);
		}
		if (m_ExcludeCasterCell && nodes.Count > 0)
		{
			nodes.RemoveAt(0);
		}
	}
}
