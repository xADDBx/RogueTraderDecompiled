using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.Designers.EventConditionActionSystem.ContextData;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.Random;
using Kingmaker.View;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components;

[KDB("Вешается на абилку и позволяет выбрать две точки между которыми будет проложен указанный Ареа эффект. Паттерн указанной зоны не используется и будет перезаписан на луч между двумя выбранными точками.")]
[TypeId("c71ac31a363bb1746a29153ebb240395")]
public class AbilitySpawnAreaBetweenTwoPoints : AbilityCustomLogic, IAbilityMultiTarget, IAbilityAoEPatternProvider
{
	[KDB("Паттерн указанной зоны будет перезаписан на линию между двумя точками.")]
	[SerializeField]
	private BlueprintAbilityAreaEffectReference m_AreaEffect;

	public ContextDurationValue DurationValue;

	[KDB("Ограничивает длину линии.")]
	[SerializeField]
	private ContextValue m_MaxRange;

	[KDB("Фиксирует линию в горизонтальном или вертикальном положении, запрещая строить ее по диагонали.")]
	[SerializeField]
	private bool m_ForceCardinal;

	[SerializeField]
	private bool m_IgnoreLos;

	public BlueprintAbilityAreaEffect AreaEffect => m_AreaEffect?.Get();

	public bool IsIgnoreLos => m_IgnoreLos;

	public bool UseMeleeLos => false;

	public bool IsIgnoreLevelDifference => false;

	public int PatternAngle => 0;

	public bool CalculateAttackFromPatternCentre => false;

	public bool ExcludeUnwalkable => false;

	public TargetType Targets => TargetType.Any;

	public AoEPattern Pattern => null;

	public int TargetAbilityCount => 2;

	public override void Cleanup(AbilityExecutionContext context)
	{
	}

	public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
	{
		List<TargetWrapper> allTargets = context.AllTargets;
		if (allTargets.Count < 2)
		{
			PFLog.Default.Error(context.AbilityBlueprint, "Two target points are required.");
			yield break;
		}
		BlueprintAbilityAreaEffect areaEffect = AreaEffect;
		if (areaEffect == null)
		{
			PFLog.Default.Error(context.AbilityBlueprint, "No area effect is set.");
			yield break;
		}
		CustomGridNodeBase nearestNode = allTargets[0].NearestNode;
		CustomGridNodeBase nearestNode2 = allTargets[1].NearestNode;
		if (nearestNode == null || nearestNode2 == null)
		{
			PFLog.Default.Error(context.AbilityBlueprint, "No grid node under one of the two selected points, cannot lay the line.");
			yield break;
		}
		Vector3 point = allTargets[0].Point;
		Vector3 point2 = allTargets[1].Point;
		SpawnAreaEffect(context, areaEffect, allTargets[0], nearestNode, nearestNode2);
		HashSet<TargetWrapper> targetsBetween = GetTargetsBetween(context, point, point2);
		foreach (TargetWrapper item in targetsBetween)
		{
			yield return new AbilityDeliveryTarget(item);
		}
	}

	private HashSet<TargetWrapper> GetTargetsBetween(AbilityExecutionContext context, Vector3 startPoint, Vector3 endPoint)
	{
		HashSet<TargetWrapper> hashSet = new HashSet<TargetWrapper>();
		CustomGridNodeBase startNode = (CustomGridNodeBase)ObstacleAnalyzer.GetNearestNode(startPoint).node;
		CustomGridNodeBase endNode = (CustomGridNodeBase)ObstacleAnalyzer.GetNearestNode(endPoint).node;
		foreach (CustomGridNodeBase item in GetNodesAlongLine(startNode, endNode, m_ForceCardinal, context))
		{
			BaseUnitEntity unit;
			TargetWrapper targetWrapper = ((!item.TryGetUnit(out unit)) ? new TargetWrapper(item.Vector3Position) : new TargetWrapper(unit));
			if (context.Ability.IsValid(targetWrapper))
			{
				hashSet.Add(targetWrapper);
			}
		}
		return hashSet;
	}

	private List<CustomGridNodeBase> GetNodesAlongLine(CustomGridNodeBase startNode, CustomGridNodeBase endNode, bool forceCardinal, MechanicsContext context)
	{
		List<CustomGridNodeBase> list = new List<CustomGridNodeBase>();
		LineAreaHelper.CollectLineNodes(startNode, endNode, forceCardinal, m_IgnoreLos, m_MaxRange.Calculate(context), list);
		return list;
	}

	public bool TryGetNextTargetAbility(AbilityData rootAbility, int targetIndex, out AbilityData ability)
	{
		ability = rootAbility;
		return targetIndex < TargetAbilityCount;
	}

	public void OverridePattern(AoEPattern pattern)
	{
	}

	public OrientedPatternData GetOrientedPattern(IAbilityDataProviderForPattern ability, CustomGridNodeBase startNode, CustomGridNodeBase endNode, bool coveredTargetsOnly = false)
	{
		ClickWithSelectedAbilityHandler selectedAbilityHandler = Game.Instance.SelectedAbilityHandler;
		startNode = ((selectedAbilityHandler == null || selectedAbilityHandler.MultiTargetHandler.Targets.Count <= 0) ? endNode : Game.Instance.SelectedAbilityHandler?.MultiTargetHandler.Targets.FirstOrDefault()?.NearestNode);
		AbilityExecutionContext context = ability.Data.CreateExecutionContext(new TargetWrapper(endNode.Vector3Position));
		return new OrientedPatternData(GetNodesAlongLine(startNode, endNode, m_ForceCardinal, context), startNode);
	}

	private void SpawnAreaEffect(AbilityExecutionContext context, [NotNull] BlueprintAbilityAreaEffect areaEffect, TargetWrapper target, [NotNull] CustomGridNodeBase startNode, [NotNull] CustomGridNodeBase endNode)
	{
		TimeSpan seconds = DurationValue.Calculate(context).Seconds;
		List<CustomGridNodeBase> nodesAlongLine = GetNodesAlongLine(startNode, endNode, m_ForceCardinal, context);
		AreaEffectEntity areaEffectEntity = LineAreaHelper.SpawnLineArea(context, areaEffect, target, nodesAlongLine, startNode, seconds);
		if (areaEffectEntity != null && ContextData<FactData>.Current?.Fact is UnitFact { SourceFact: { } sourceFact } unitFact && sourceFact.Owner is Entity)
		{
			areaEffectEntity.SourceFact = new EntityFactRef(unitFact.SourceFact);
		}
		LineAreaHelper.RaiseApplyEffectForUnitsInside(context, areaEffectEntity);
		LaunchLineProjectile(context, nodesAlongLine);
	}

	private static void LaunchLineProjectile(AbilityExecutionContext context, List<CustomGridNodeBase> nodes)
	{
		if (!(context?.Ability == null) && nodes != null && nodes.Count >= 2)
		{
			BlueprintProjectile blueprintProjectile = context.Ability.ProjectileVariants.Random(PFStatefulRandom.UnitLogic.Abilities);
			if (blueprintProjectile != null)
			{
				Vector3 vector3Position = nodes[0].Vector3Position;
				Vector3 vector3Position2 = nodes[nodes.Count - 1].Vector3Position;
				new ProjectileLauncher(blueprintProjectile, new TargetWrapper(vector3Position), new TargetWrapper(vector3Position2)).Ability(context.Ability).Launch();
			}
		}
	}
}
