using System;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View.Mechadendrites;

namespace Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;

[Serializable]
[AllowedOn(typeof(BlueprintAbility))]
[AllowMultipleComponents]
[TypeId("05f57cde631729b47a2599acad016423")]
public class AbilityCasterMainWeaponHasAmmo : BlueprintComponent, IAbilityCasterRestriction
{
	public bool SecondWeapon;

	public bool IsCasterRestrictionPassed(MechanicEntity caster)
	{
		ItemEntityWeapon weapon = GetWeapon(caster);
		if (weapon == null || (SecondWeapon && caster.GetSecondaryHandWeapon().Blueprint.IsTwoHanded && caster.Parts.GetOptional<UnitPartMechadendrites>() == null))
		{
			return false;
		}
		AbilityCasterHasGrenadeOnBelt beltAmmo = GetBeltAmmo(weapon);
		if (beltAmmo != null)
		{
			return beltAmmo.IsCasterRestrictionPassed(caster);
		}
		if (weapon.CurrentAmmo <= 0)
		{
			return weapon.Blueprint.IsMelee;
		}
		return true;
	}

	public string GetAbilityCasterRestrictionUIText(MechanicEntity caster)
	{
		if (GetWeapon(caster) == null)
		{
			return "";
		}
		return IsFedFromBelt(caster) ? LocalizedTexts.Instance.Reasons.NoGrenadesOnBelt : LocalizedTexts.Instance.Reasons.NotEnoughAmmo;
	}

	public bool IsFedFromBelt(MechanicEntity caster)
	{
		return GetBeltAmmo(GetWeapon(caster)) != null;
	}

	[CanBeNull]
	private ItemEntityWeapon GetWeapon(MechanicEntity caster)
	{
		if (SecondWeapon)
		{
			return caster.GetSecondaryHandWeapon();
		}
		return caster.GetFirstWeapon();
	}

	[CanBeNull]
	private static AbilityCasterHasGrenadeOnBelt GetBeltAmmo([CanBeNull] ItemEntityWeapon weapon)
	{
		if (weapon == null)
		{
			return null;
		}
		return (weapon.Shield?.Abilities.Get(0) ?? weapon.Abilities.Get(0))?.Blueprint.GetComponent<AbilityCasterHasGrenadeOnBelt>();
	}
}
