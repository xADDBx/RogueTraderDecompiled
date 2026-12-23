using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Utility.Attributes;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[Serializable]
[TypeId("48bc013150074ae8b49ce84959124bd3")]
public class WarhammerContextActionPerformAttack : ContextAction, IDamagePredictingAction
{
	public enum AttackHand
	{
		AnyHand,
		PrimaryHand,
		SecondaryHand,
		BothHands
	}

	private readonly struct WeaponAttackEntry
	{
		public readonly ItemEntityWeapon Weapon;

		public readonly AbilityData AttackAbility;

		public WeaponAttackEntry(ItemEntityWeapon weapon, AbilityData attackAbility)
		{
			Weapon = weapon;
			AttackAbility = attackAbility;
		}
	}

	public bool UseCurrentWeapon;

	[ShowIf("UseCurrentWeapon")]
	public bool OnlyMeleeWeapon;

	[ShowIf("UseCurrentWeapon")]
	public AttackHand Hand;

	[ShowIf("UseCurrentWeapon")]
	public bool CountAsAoE;

	public bool PerformActionsOnDamagePortion;

	public bool PerformActionsOnHit;

	public bool PerformActionsOnKill;

	[ShowIf("PerformActionsOnDamagePortion")]
	public int PercentOfMaxDamageNeededForActions;

	[ShowIf("PerformActionsOnDamagePortion")]
	public ActionList ActionsOnDamagePortion;

	[ShowIf("PerformActionsOnKill")]
	public ActionList ActionsOnKill;

	[ShowIf("PerformActionsOnHit")]
	public ActionList ActionsOnHit;

	public bool PerformWeaponSpecificOnHitActions;

	public bool UseSpecificWeaponClassification;

	[ShowIf("UseSpecificWeaponClassification")]
	public WeaponClassification Classification;

	[SerializeField]
	private BlueprintAbilityReference m_SpecificAttack;

	public BlueprintAbility SpecificAttack => m_SpecificAttack?.Get();

	protected override void RunAction()
	{
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		MechanicEntity entity = base.Target.Entity;
		if (maybeCaster == null || entity == null)
		{
			return;
		}
		List<WeaponAttackEntry> value;
		using (CollectionPool<List<WeaponAttackEntry>, WeaponAttackEntry>.Get(out value))
		{
			GetWeaponAttacks(maybeCaster, base.Context.SourceAbilityContext?.Ability, value);
			foreach (WeaponAttackEntry item in value)
			{
				WeaponAttackEntry weaponAttack = item;
				PerformAttackWithWeapon(maybeCaster, entity, in weaponAttack);
			}
		}
	}

	private void GetWeaponAttacks([NotNull] MechanicEntity caster, [CanBeNull] AbilityData sourceAbility, [NotNull] List<WeaponAttackEntry> result)
	{
		if (!UseCurrentWeapon)
		{
			if (sourceAbility?.Weapon != null)
			{
				result.Add(new WeaponAttackEntry(sourceAbility.Weapon, sourceAbility));
			}
			return;
		}
		List<ItemEntityWeapon> value;
		using (CollectionPool<List<ItemEntityWeapon>, ItemEntityWeapon>.Get(out value))
		{
			FillWeapons(caster, value);
			foreach (ItemEntityWeapon item in value)
			{
				AbilityData abilityData = CreateWeaponAttackAbility(caster, item, sourceAbility);
				if (abilityData != null)
				{
					result.Add(new WeaponAttackEntry(item, abilityData));
				}
			}
		}
	}

	private void FillWeapons([NotNull] MechanicEntity caster, [NotNull] List<ItemEntityWeapon> result)
	{
		switch (Hand)
		{
		case AttackHand.PrimaryHand:
			AddWeaponIfMatches(caster.GetPrimaryHandWeapon(), result);
			return;
		case AttackHand.SecondaryHand:
			AddWeaponIfMatches(caster.GetSecondaryHandWeapon(), result);
			return;
		case AttackHand.BothHands:
			AddWeaponIfMatches(caster.GetPrimaryHandWeapon(), result);
			AddWeaponIfMatches(caster.GetSecondaryHandWeapon(), result);
			return;
		}
		if (!AddWeaponIfMatches(caster.GetFirstWeapon(), result))
		{
			AddWeaponIfMatches(caster.GetSecondaryHandWeapon(), result);
		}
	}

	private bool AddWeaponIfMatches([CanBeNull] ItemEntityWeapon weapon, [NotNull] List<ItemEntityWeapon> result)
	{
		if (!MatchesFilters(weapon) || result.Contains(weapon))
		{
			return false;
		}
		result.Add(weapon);
		return true;
	}

	private bool MatchesFilters([CanBeNull] ItemEntityWeapon weapon)
	{
		if (weapon != null && (!OnlyMeleeWeapon || weapon.Blueprint.IsMelee))
		{
			if (UseSpecificWeaponClassification)
			{
				return weapon.Blueprint.Classification == Classification;
			}
			return true;
		}
		return false;
	}

	[CanBeNull]
	private AbilityData CreateWeaponAttackAbility([NotNull] MechanicEntity caster, [NotNull] ItemEntityWeapon weapon, [CanBeNull] AbilityData sourceAbility)
	{
		BlueprintAbility blueprintAbility = SpecificAttack ?? weapon.Blueprint.WeaponAbilities.FirstOrDefault()?.Ability;
		if (blueprintAbility == null)
		{
			return null;
		}
		return new AbilityData(blueprintAbility, caster)
		{
			IsCharge = (sourceAbility?.IsCharge ?? false),
			CountAsAoE = CountAsAoE,
			OverrideWeapon = weapon
		};
	}

	private void PerformAttackWithWeapon([NotNull] MechanicEntity caster, [NotNull] MechanicEntity target, in WeaponAttackEntry weaponAttack)
	{
		AbilityData attackAbility = weaponAttack.AttackAbility;
		ItemEntityWeapon weapon = weaponAttack.Weapon;
		if (attackAbility == null || weapon == null || (OnlyMeleeWeapon && !weapon.Blueprint.IsMelee))
		{
			return;
		}
		RulePerformAttack rulePerformAttack = new RulePerformAttack(caster, target, attackAbility, 0);
		if (base.AbilityContext != null)
		{
			rulePerformAttack.RollPerformAttackRule.DangerArea.UnionWith(base.AbilityContext.Pattern.Nodes);
		}
		Rulebook.Trigger(rulePerformAttack);
		if (rulePerformAttack.ResultIsHit)
		{
			if (PerformActionsOnHit)
			{
				using (base.Context.GetDataScope((TargetWrapper)target))
				{
					ActionsOnHit.Run();
				}
			}
			if (PerformWeaponSpecificOnHitActions)
			{
				WeaponAbility weaponAbility = weapon.Blueprint.WeaponAbilities.FirstOrDefault();
				if (weaponAbility != null)
				{
					if (weaponAbility.OnHitActions != null)
					{
						using (base.Context.GetDataScope(target))
						{
							weaponAbility.OnHitActions?.OnHitActions.Run();
						}
					}
					AbilityEffectRunAction component = weaponAbility.Ability.GetComponent<AbilityEffectRunAction>();
					if (component != null)
					{
						using (base.Context.GetDataScope(target))
						{
							component.Actions.Run();
						}
					}
				}
			}
		}
		RuleDealDamage resultDamageRule = rulePerformAttack.ResultDamageRule;
		if (resultDamageRule == null || resultDamageRule.Result * 100 < weapon.Blueprint.WarhammerMaxDamage * PercentOfMaxDamageNeededForActions)
		{
			return;
		}
		if (PerformActionsOnDamagePortion)
		{
			using (base.Context.GetDataScope((TargetWrapper)target))
			{
				ActionsOnDamagePortion.Run();
			}
		}
		if (!PerformActionsOnKill)
		{
			return;
		}
		PartHealth targetHealth = resultDamageRule.TargetHealth;
		if (targetHealth != null && targetHealth.HitPointsLeft <= 0 && resultDamageRule.HPBeforeDamage > 0)
		{
			using (base.Context.GetDataScope((TargetWrapper)target))
			{
				ActionsOnKill.Run();
			}
		}
	}

	[CanBeNull]
	public ItemEntityWeapon GetFirstAttackWeapon([NotNull] MechanicEntity caster, [CanBeNull] AbilityData sourceAbility)
	{
		if (!UseCurrentWeapon)
		{
			return sourceAbility?.Weapon;
		}
		List<ItemEntityWeapon> value;
		using (CollectionPool<List<ItemEntityWeapon>, ItemEntityWeapon>.Get(out value))
		{
			FillWeapons(caster, value);
			return (value.Count > 0) ? value[0] : null;
		}
	}

	[CanBeNull]
	public DamagePredictionData GetDamagePrediction([NotNull] AbilityExecutionContext context, [CanBeNull] MechanicEntity target, Vector3 casterPosition)
	{
		if (!UseCurrentWeapon || target == null)
		{
			return null;
		}
		if (context.Ability.DeliversWeaponAttackTo(target))
		{
			return null;
		}
		MechanicEntity maybeCaster = context.MaybeCaster;
		if (maybeCaster == null)
		{
			return null;
		}
		List<WeaponAttackEntry> value;
		using (CollectionPool<List<WeaponAttackEntry>, WeaponAttackEntry>.Get(out value))
		{
			GetWeaponAttacks(maybeCaster, context.Ability, value);
			DamagePredictionData damagePredictionData = null;
			foreach (WeaponAttackEntry item in value)
			{
				AbilityData attackAbility = item.AttackAbility;
				if (attackAbility.Blueprint == context.Ability.Blueprint)
				{
					continue;
				}
				DamagePredictionData damagePrediction = attackAbility.GetDamagePrediction(target, casterPosition);
				if (damagePrediction != null)
				{
					if (damagePredictionData == null)
					{
						damagePredictionData = new DamagePredictionData();
					}
					damagePredictionData.MinDamage += damagePrediction.MinDamage;
					damagePredictionData.MaxDamage += damagePrediction.MaxDamage;
					damagePredictionData.Penetration = Math.Max(damagePredictionData.Penetration, damagePrediction.Penetration);
				}
			}
			return damagePredictionData;
		}
	}

	public override string GetCaption()
	{
		if (!UseCurrentWeapon)
		{
			return "Perform an attack with the weapon that gave this ability";
		}
		string text = (UseSpecificWeaponClassification ? $"if it is {Classification}" : string.Empty);
		return Hand switch
		{
			AttackHand.PrimaryHand => "Perform an attack with the primary hand weapon " + text, 
			AttackHand.SecondaryHand => "Perform an attack with the secondary hand weapon " + text, 
			AttackHand.BothHands => "Perform an attack with the weapon in each hand " + text, 
			_ => "Perform an attack with any one of the current weapons " + text, 
		};
	}
}
