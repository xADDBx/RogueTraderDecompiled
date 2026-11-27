using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.AttackRedirection;
using Kingmaker.RuleSystem.Rules.Block;
using Kingmaker.RuleSystem.Rules.Starships;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Damage;
using Kingmaker.Utility.StatefulRandom;
using Kingmaker.View.Covers;
using UnityEngine;
using Warhammer.SpaceCombat.StarshipLogic.Weapon;

namespace Kingmaker.UnitLogic.Abilities;

public struct AbilityTargetUIData : IEquatable<AbilityTargetUIData>
{
	public AbilityData Ability { get; }

	public MechanicEntity Target { get; }

	public Vector3 CasterPosition { get; }

	public float HitWithAvoidanceChance { get; private set; }

	public float InitialHitChance { get; private set; }

	public int MinDamage { get; private set; }

	public int MaxDamage { get; private set; }

	public int Lines { get; }

	public int BurstIndex { get; private set; }

	public float DodgeChance { get; private set; }

	public float ParryChance { get; private set; }

	public float CoverChance { get; private set; }

	public float BlockChance { get; private set; }

	public float ProjectileRedirectionChance { get; private set; }

	public float EvasionChance { get; private set; }

	public bool CanPush { get; private set; }

	public List<float> BurstHitChances { get; }

	public bool HitAlways { get; }

	public bool IsAbilityRedirected { get; }

	public bool IsContourTarget { get; }

	public int DamagePercent { get; }

	public AbilityTargetUIData(AbilityData ability, MechanicEntity target, Vector3 casterPosition, bool hitAlways, float initialHitChance, float hitWithAvoidanceChance, int minDamage, int maxDamage, int lines, int burstIndex, List<float> burstHitChances, float dodgeChance, float coverChance, float evasionChance, bool isContourTarget = false, int damagePercent = 100)
	{
		Ability = ability.Clone(isPreview: true);
		Target = target;
		CasterPosition = casterPosition;
		HitAlways = hitAlways;
		HitWithAvoidanceChance = hitWithAvoidanceChance;
		InitialHitChance = initialHitChance;
		MinDamage = minDamage;
		MaxDamage = maxDamage;
		Lines = lines;
		BurstIndex = burstIndex;
		BurstHitChances = burstHitChances;
		DodgeChance = dodgeChance;
		EvasionChance = evasionChance;
		CoverChance = coverChance;
		ParryChance = 0f;
		BlockChance = 0f;
		ProjectileRedirectionChance = 0f;
		CanPush = false;
		IsAbilityRedirected = false;
		IsContourTarget = isContourTarget;
		DamagePercent = damagePercent;
	}

	public AbilityTargetUIData(AbilityData ability, MechanicEntity target, Vector3 casterPosition, ref OverpenetrationUIData overpenetrationData, bool isAbilityRedirected = false, int damagePercent = 100, bool hitChanceOnly = false)
	{
		using (ContextData<DisableStatefulRandomContext>.Request())
		{
			Ability = ability.Clone(isPreview: true);
			Target = target;
			CasterPosition = casterPosition;
			Lines = 1;
			BurstIndex = Ability.BurstAttacksCount;
			BurstHitChances = ((Ability.BurstAttacksCount > 1) ? new List<float>() : null);
			HitWithAvoidanceChance = 0f;
			InitialHitChance = 0f;
			MinDamage = 0;
			MaxDamage = 0;
			DodgeChance = 0f;
			CoverChance = 0f;
			BlockChance = 0f;
			ParryChance = 0f;
			ProjectileRedirectionChance = 0f;
			EvasionChance = 0f;
			CanPush = false;
			HitAlways = Ability.IsAOE || Ability.IsCharge;
			IsAbilityRedirected = isAbilityRedirected;
			IsContourTarget = false;
			DamagePercent = damagePercent;
			SetAbilityWeapon(Ability);
			ItemEntityWeapon weapon = Ability.Weapon;
			ItemEntityStarshipWeapon starshipWeapon = Ability.StarshipWeapon;
			bool flag = Ability.IsValid(target, casterPosition);
			UnitPredictionManager instance = UnitPredictionManager.Instance;
			if ((object)instance != null && instance.IsUnitIndirectPreviewTarget(target))
			{
				return;
			}
			if (target != null && starshipWeapon != null && target is StarshipEntity target2)
			{
				UpdateWithStarshipWeapon(Ability, target2, casterPosition, starshipWeapon);
				return;
			}
			bool flag2 = Ability.IsSingleShot && !IsAbilityRedirected;
			DamageData damageData = ((flag2 && overpenetrationData.CountOverpenetration) ? overpenetrationData.CarriedDamage : null);
			if (target != null && weapon != null)
			{
				float overpenetrationFactor = damageData?.EffectiveOverpenetrationFactor ?? 1f;
				UpdateWithWeapon(Ability, target, casterPosition, weapon, 0, overpenetrationFactor);
			}
			else
			{
				float num = (flag ? 100f : (-1f));
				if (flag)
				{
					HitAlways = true;
				}
				float hitWithAvoidanceChance = (InitialHitChance = num);
				HitWithAvoidanceChance = hitWithAvoidanceChance;
			}
			if (hitChanceOnly || (!flag && !HitAlways))
			{
				return;
			}
			DamagePredictionData damagePrediction = Ability.GetDamagePrediction(target, casterPosition, Ability.CreateExecutionContext(target), damageData, damagePercent);
			HealPredictionData healPrediction = Ability.GetHealPrediction(target);
			MinDamage = damagePrediction?.MinDamage ?? healPrediction?.MinValue ?? 0;
			MaxDamage = damagePrediction?.MaxDamage ?? healPrediction?.MaxValue ?? 0;
			if (flag2)
			{
				RuleCalculateOverpenetration ruleCalculateOverpenetration = new RuleCalculateOverpenetration(Ability.Caster, target, damagePrediction?.WeaponDamageData, Ability);
				Rulebook.Trigger(ruleCalculateOverpenetration);
				int baseOverpenetrationChance = BlueprintWarhammerRoot.Instance.CombatRoot.BaseOverpenetrationChance;
				int overpenetrationReductionPerHit = BlueprintWarhammerRoot.Instance.CombatRoot.OverpenetrationReductionPerHit;
				if (!overpenetrationData.CountOverpenetration)
				{
					overpenetrationData.CountOverpenetration = true;
					overpenetrationData.OverpenetrationDamagePercent = 100 - overpenetrationReductionPerHit;
				}
				else
				{
					overpenetrationData.OverpenetrationDamagePercent -= overpenetrationReductionPerHit;
				}
				overpenetrationData.OverpenetrationHitChance = HitWithAvoidanceChance * (float)baseOverpenetrationChance / 100f;
				if (target.HasMechanicFeature(MechanicsFeatureType.BlockOverpenetration))
				{
					overpenetrationData.OverpenetrationDamagePercent = 0;
				}
				if ((bool)ability.Caster.Features.OverpenetrationDoesNotDecreaseDamage)
				{
					overpenetrationData.OverpenetrationDamagePercent = 100;
				}
				overpenetrationData.CarriedDamage = ruleCalculateOverpenetration.OverpenetrationDamage;
			}
		}
	}

	public void UpdateDamage()
	{
		ItemEntityWeapon weapon = Ability.Weapon;
		ItemEntityStarshipWeapon starshipWeapon = Ability.StarshipWeapon;
		if (Target != null && starshipWeapon != null && Target is StarshipEntity target)
		{
			UpdateWithStarshipWeapon(Ability, target, CasterPosition, starshipWeapon);
			return;
		}
		if (Target != null && weapon != null)
		{
			UpdateWithWeapon(Ability, Target, CasterPosition, weapon);
		}
		DamagePredictionData damagePrediction = Ability.GetDamagePrediction(Target, CasterPosition, null, null, DamagePercent);
		HealPredictionData healPrediction = Ability.GetHealPrediction(Target);
		MinDamage = damagePrediction?.MinDamage ?? healPrediction?.MinValue ?? 0;
		MaxDamage = damagePrediction?.MaxDamage ?? healPrediction?.MaxValue ?? 0;
	}

	public AbilityTargetUIData CopyWithOverride(AbilityData abilityOverride = null, MechanicEntity targetOverride = null, Vector3? casterPositionOverride = null, bool? hitAlwaysOverride = null, float? initialHitChanceOverride = null, float? hitWithAvoidanceChanceOverride = null, int? minDamageOverride = null, int? maxDamageOverride = null, int? linesOverride = null, int? burstIndexOverride = null, List<float> burstHitChancesOverride = null, float? dodgeChanceOverride = null, float? coverChanceOverride = null, float? evasionChanceOverride = null, int? damagePercentOverride = null)
	{
		return new AbilityTargetUIData(abilityOverride ?? Ability, targetOverride ?? Target, casterPositionOverride ?? CasterPosition, hitAlwaysOverride ?? HitAlways, initialHitChanceOverride ?? InitialHitChance, hitWithAvoidanceChanceOverride ?? HitWithAvoidanceChance, minDamageOverride ?? MinDamage, maxDamageOverride ?? MaxDamage, linesOverride ?? Lines, burstIndexOverride ?? BurstIndex, burstHitChancesOverride ?? BurstHitChances, dodgeChanceOverride ?? DodgeChance, coverChanceOverride ?? CoverChance, evasionChanceOverride ?? EvasionChance, damagePercent: damagePercentOverride ?? DamagePercent, isContourTarget: IsContourTarget);
	}

	private void UpdateWithWeapon(AbilityData ability, MechanicEntity target, Vector3 casterPosition, ItemEntityWeapon weapon, int counter = 0, float overpenetrationFactor = 1f)
	{
		MechanicEntity caster = ability.Caster;
		float[] array = new float[BurstIndex];
		float[] array2 = new float[BurstIndex];
		float num = 0f;
		float num2 = 0f;
		Vector3 bestShootingPosition = LosCalculations.GetBestShootingPosition(casterPosition + LosCalculations.EyeShift, caster.SizeRect, target.Position, target.SizeRect);
		LosCalculations.CoverType warhammerLos = LosCalculations.GetWarhammerLos(caster, casterPosition, target);
		LosDescription warhammerLos2 = LosCalculations.GetWarhammerLos(bestShootingPosition, caster.SizeRect, target.Position, target.SizeRect);
		LosDescription warhammerLos3 = LosCalculations.GetWarhammerLos(bestShootingPosition, caster.SizeRect, target);
		bool flag = AttackRedirectionHelper.IsRedirectableAttack(ability);
		using (ability.CreateExecutionContext(target)?.GetDataScope(target))
		{
			CoverChance = (weapon.Blueprint.IsMelee ? 0f : ((float)Rulebook.Trigger(new RuleCalculateCoverHitChance(ability.Caster, target, ability, warhammerLos3, null)).ResultChance));
			for (int i = 0; i < BurstIndex; i++)
			{
				RuleCalculateHitChances ruleCalculateHitChances = GameHelper.TriggerRule(new RuleCalculateHitChances(caster, target, ability, i, bestShootingPosition, target.Position, overpenetrationFactor));
				array[i] = Math.Max(ruleCalculateHitChances.ResultHitChance, 0);
				float hitRollChance = Math.Max(ruleCalculateHitChances.ResultHitChance, 0);
				DodgeChance = 0f;
				ParryChance = 0f;
				BlockChance = 0f;
				ProjectileRedirectionChance = 0f;
				if (target is UnitEntity defender)
				{
					RuleCalculateDodgeChance ruleCalculateDodgeChance = Rulebook.Trigger(new RuleCalculateDodgeChance(defender, caster, ability, warhammerLos2, i));
					DodgeChance = Mathf.Min(Math.Max(ruleCalculateDodgeChance.Result, 0f), 100f);
					RuleCalculateParryChance ruleCalculateParryChance = Rulebook.Trigger(new RuleCalculateParryChance(defender, caster, ability, ruleCalculateHitChances.ResultSuperiorityNumber));
					ParryChance = (weapon.Blueprint.IsMelee ? Mathf.Min(Math.Max(ruleCalculateParryChance.Result, 0f), 100f) : 0f);
					BlockChance = CalculateBlockChance(ability.Caster, target, ability);
					ProjectileRedirectionChance = (flag ? CalculateProjectileRedirectionChance(ability.Caster, defender, ability) : 0f);
				}
				array2[i] = UIUtility.GetTotalHitChance(hitRollChance, DodgeChance, ParryChance, CoverChance, BlockChance, ProjectileRedirectionChance);
				num += array[i];
				num2 += array2[i];
				BurstHitChances?.Add(array2[i]);
			}
		}
		float initialHitChance = num / (float)BurstIndex;
		float hitWithAvoidanceChance = num2 / (float)BurstIndex - (float)(counter * 10);
		if (CoverChance < 100f || (LosCalculations.CoverType)warhammerLos2 != LosCalculations.CoverType.Invisible || warhammerLos != LosCalculations.CoverType.Invisible)
		{
			HitWithAvoidanceChance = hitWithAvoidanceChance;
			InitialHitChance = initialHitChance;
		}
		else
		{
			float hitWithAvoidanceChance2 = (InitialHitChance = -1f);
			HitWithAvoidanceChance = hitWithAvoidanceChance2;
		}
	}

	private float CalculateBlockChance(MechanicEntity abilityCaster, MechanicEntity target, AbilityData ability)
	{
		if (!UIUtilityUnit.HasEquipedShield(target))
		{
			return 0f;
		}
		if (target is UnitEntity unitEntity)
		{
			int shieldBlockChance = UIUtilityUnit.GetShieldBlockChance(unitEntity);
			return Rulebook.Trigger(new RuleCalculateBlockChance(unitEntity, shieldBlockChance, abilityCaster, ability)).Result;
		}
		return 0f;
	}

	private float CalculateProjectileRedirectionChance(MechanicEntity abilityCaster, UnitEntity defender, AbilityData ability)
	{
		return Rulebook.Trigger(new RuleCalculateAttackRedirectionChance(defender, abilityCaster, ability)).Result;
	}

	private void UpdateWithStarshipWeapon(AbilityData ability, StarshipEntity target, Vector3 casterPosition, ItemEntityStarshipWeapon weapon)
	{
		if (ability.Caster is StarshipEntity initiator)
		{
			RuleStarshipCalculateHitChances ruleStarshipCalculateHitChances = Rulebook.Trigger(new RuleStarshipCalculateHitChances(initiator, target, weapon));
			float hitWithAvoidanceChance = (InitialHitChance = ruleStarshipCalculateHitChances.ResultHitChance);
			HitWithAvoidanceChance = hitWithAvoidanceChance;
			EvasionChance = ruleStarshipCalculateHitChances.ResultEvasionChance;
			DamagePredictionData damagePrediction = ability.GetDamagePrediction(target, casterPosition);
			MinDamage = damagePrediction.MinDamage;
			MaxDamage = damagePrediction.MaxDamage;
			BurstIndex = weapon.Blueprint.DamageInstances;
		}
	}

	private void SetAbilityWeapon(AbilityData ability)
	{
		if (ability.Weapon != null || !ability.IsCharge || !(ability.Blueprint.PatternSettings is AbilityCustomDirectMovement abilityCustomDirectMovement))
		{
			return;
		}
		GameAction[] actions = abilityCustomDirectMovement.ActionsOnEncounteredTarget.Actions;
		for (int i = 0; i < actions.Length; i++)
		{
			if (actions[i] is WarhammerContextActionPerformAttack { UseCurrentWeapon: not false } warhammerContextActionPerformAttack)
			{
				ability.OverrideWeapon = (ability.Blueprint.GetComponent<WarhammerOverrideAbilityWeapon>()?.Weapon?.CreateEntity() as ItemEntityWeapon) ?? warhammerContextActionPerformAttack.GetFirstAttackWeapon(ability.Caster, ability);
				break;
			}
		}
	}

	public bool Equals(AbilityTargetUIData other)
	{
		if (object.Equals(Ability, other.Ability) && object.Equals(Target, other.Target) && CasterPosition.Equals(other.CasterPosition) && object.Equals(HitWithAvoidanceChance, other.HitWithAvoidanceChance) && object.Equals(InitialHitChance, other.InitialHitChance) && MaxDamage == other.MaxDamage && MinDamage == other.MinDamage)
		{
			return IsAbilityRedirected == other.IsAbilityRedirected;
		}
		return false;
	}

	public override bool Equals(object obj)
	{
		if (obj is AbilityTargetUIData other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(Ability, Target, CasterPosition);
	}

	public static bool operator ==(AbilityTargetUIData left, AbilityTargetUIData right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(AbilityTargetUIData left, AbilityTargetUIData right)
	{
		return !left.Equals(right);
	}
}
