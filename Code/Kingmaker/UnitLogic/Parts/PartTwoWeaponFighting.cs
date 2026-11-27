using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints.Root.SystemMechanics;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public class PartTwoWeaponFighting : UnitPart, IHashable
{
	private static readonly BlueprintAbilityGroup PrimaryHandAbilityGroup;

	private static readonly BlueprintAbilityGroup SecondaryHandAbilityGroup;

	public bool EnableAttackWithPairedWeapon { get; set; }

	static PartTwoWeaponFighting()
	{
		BlueprintCombatRoot combatRoot = BlueprintWarhammerRoot.Instance.CombatRoot;
		PrimaryHandAbilityGroup = combatRoot.PrimaryHandAbilityGroup.Get();
		SecondaryHandAbilityGroup = combatRoot.SecondaryHandAbilityGroup.Get();
	}

	public bool IsPairedWeaponAttack(AbilityData ability, [CanBeNull] AbilityExecutionContext cast = null)
	{
		ItemEntityWeapon weapon = ability.Weapon;
		if (EnableAttackWithPairedWeapon && IsOtherAbilityGroupOnCooldown(ability, cast) && weapon != null && !weapon.HoldInTwoHands && !ability.IsFreeAction && ability.Blueprint.Type == AbilityType.Weapon && !ability.IsBonusUsage && !ability.IsHeroicAct)
		{
			return !ability.IsDesperateMeasure;
		}
		return false;
	}

	public void RecordHandCooldowns(AbilityExecutionContext context)
	{
		context.PrimaryHandWasOnCooldown = GetCroupCooldown(PrimaryHandAbilityGroup) > 0;
		context.SecondaryHandWasOnCooldown = GetCroupCooldown(SecondaryHandAbilityGroup) > 0;
	}

	public bool IsOtherAbilityGroupOnCooldown(AbilityData abilityData, [CanBeNull] AbilityExecutionContext cast = null)
	{
		if (abilityData.Weapon == null)
		{
			return false;
		}
		if (!abilityData.AbilityGroups.Contains(PrimaryHandAbilityGroup) && !abilityData.AbilityGroups.Contains(SecondaryHandAbilityGroup))
		{
			return false;
		}
		if ((cast?.SecondaryHandWasOnCooldown ?? (GetCroupCooldown(SecondaryHandAbilityGroup) > 0)) && abilityData.Caster.GetFirstWeapon() == abilityData.Weapon)
		{
			return true;
		}
		if ((cast?.PrimaryHandWasOnCooldown ?? (GetCroupCooldown(PrimaryHandAbilityGroup) > 0)) && abilityData.Caster.GetSecondaryHandWeapon() == abilityData.Weapon)
		{
			return true;
		}
		return false;
	}

	private int GetCroupCooldown(BlueprintAbilityGroup group)
	{
		return base.Owner.GetAbilityCooldownsOptional()?.GroupCooldown(group) ?? 0;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
