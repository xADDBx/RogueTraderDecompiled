using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.View.Animation;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components;

[Serializable]
[AllowedOn(typeof(BlueprintAbility))]
[TypeId("dbc2c558fd814daaa755adc5dc92a1f8")]
public class WarhammerAttackAlternativeAnimationStyle : BlueprintComponent
{
	[SerializeField]
	private AnimationAlternativeStyle m_WeaponAnimationStyle;

	[SerializeField]
	private AnimationAlternativeStyle m_DualWieldWeaponAnimationStyle;

	[SerializeField]
	private BlueprintUnitFactReference m_DualWieldRequiredFact;

	public AnimationAlternativeStyle WeaponAnimationStyle => m_WeaponAnimationStyle;

	public AnimationAlternativeStyle GetWeaponAnimationStyle(MechanicEntity caster)
	{
		if (m_DualWieldWeaponAnimationStyle != 0 && IsDualWielding(caster) && HasRequiredFact(caster))
		{
			return m_DualWieldWeaponAnimationStyle;
		}
		return m_WeaponAnimationStyle;
	}

	private bool HasRequiredFact(MechanicEntity caster)
	{
		BlueprintUnitFact blueprintUnitFact = m_DualWieldRequiredFact?.Get();
		if (blueprintUnitFact != null)
		{
			return caster?.Facts.Contains(blueprintUnitFact) ?? false;
		}
		return true;
	}

	private static bool IsDualWielding(MechanicEntity caster)
	{
		ItemEntityWeapon itemEntityWeapon = caster?.GetPrimaryHandWeapon();
		ItemEntityWeapon itemEntityWeapon2 = caster?.GetSecondaryHandWeapon();
		if (itemEntityWeapon != null && itemEntityWeapon2 != null)
		{
			return itemEntityWeapon.Blueprint.Classification == itemEntityWeapon2.Blueprint.Classification;
		}
		return false;
	}
}
