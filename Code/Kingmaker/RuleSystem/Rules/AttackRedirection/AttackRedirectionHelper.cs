using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Optimization;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.View.Covers;
using Pathfinding;

namespace Kingmaker.RuleSystem.Rules.AttackRedirection;

public static class AttackRedirectionHelper
{
	public const int RedirectionRangeCells = 5;

	private const int MaxCreatureFootprintExtentCells = 2;

	public static bool IsRedirectableAttack([CanBeNull] AbilityData ability)
	{
		if ((object)ability != null && !ability.IsMelee && !ability.IsAOE)
		{
			WarhammerAbilityAttackDelivery component = ability.Blueprint.GetComponent<WarhammerAbilityAttackDelivery>();
			if (component != null)
			{
				return component.WeaponAttack == WarhammerAbilityAttackDelivery.WeaponAttackType.Ranged;
			}
			return false;
		}
		return false;
	}

	public static void CollectCandidates([NotNull] RuleCalculateAttackRedirectionChance rule, [NotNull] List<MechanicEntity> candidates)
	{
		candidates.Clear();
		UnitEntity defender = rule.Defender;
		AbilityData ability = rule.Ability;
		HashSet<MechanicEntity> excludedCandidates = rule.ExcludedCandidates;
		bool onlyEnemies = rule.OnlyEnemies;
		List<BaseUnitEntity> list = EntityBoundsHelper.FindUnitsInRange(defender.Position, GetPrefilterRangeMeters(defender));
		for (int i = 0; i < list.Count; i++)
		{
			BaseUnitEntity baseUnitEntity = list[i];
			if (baseUnitEntity != null && baseUnitEntity != defender && (excludedCandidates == null || !excludedCandidates.Contains(baseUnitEntity)) && !baseUnitEntity.IsInFogOfWar && baseUnitEntity.CanBeAttackedDirectly && (!(ability != null) || ability.IsValidTargetForAttack(baseUnitEntity)) && (!onlyEnemies || defender.IsEnemy(baseUnitEntity)) && defender.DistanceToInCells(baseUnitEntity) <= 5 && LosCalculations.HasLos(defender, baseUnitEntity))
			{
				candidates.Add(baseUnitEntity);
			}
		}
	}

	private static float GetPrefilterRangeMeters([NotNull] MechanicEntity defender)
	{
		IntRect sizeRect = defender.SizeRect;
		int num = Math.Max(Math.Max(Math.Abs(sizeRect.xmin), Math.Abs(sizeRect.xmax)), Math.Max(Math.Abs(sizeRect.ymin), Math.Abs(sizeRect.ymax)));
		return (float)(5 + num + 2) * GraphParamsMechanicsCache.GridCellSize;
	}
}
