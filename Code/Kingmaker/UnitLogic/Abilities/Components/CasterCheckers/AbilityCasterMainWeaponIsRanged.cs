using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;

namespace Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;

[AllowedOn(typeof(BlueprintAbility))]
[AllowMultipleComponents]
[TypeId("f3b3043a983784646b4f7d0cabc930fc")]
public class AbilityCasterMainWeaponIsRanged : BlueprintComponent, IAbilityCasterRestriction
{
	public bool CanBeSecondaryWeapon;

	public bool IsCasterRestrictionPassed(MechanicEntity caster)
	{
		PartUnitBody bodyOptional = caster.GetBodyOptional();
		bool flag = bodyOptional != null && bodyOptional.PrimaryHand.HasWeapon && bodyOptional.PrimaryHand.Weapon.Blueprint.IsRanged;
		if (CanBeSecondaryWeapon)
		{
			flag |= bodyOptional != null && bodyOptional.SecondaryHand.HasWeapon && bodyOptional.SecondaryHand.Weapon.Blueprint.IsRanged;
		}
		return flag;
	}

	public string GetAbilityCasterRestrictionUIText(MechanicEntity caster)
	{
		return LocalizedTexts.Instance.Reasons.RangedWeaponRequired;
	}
}
