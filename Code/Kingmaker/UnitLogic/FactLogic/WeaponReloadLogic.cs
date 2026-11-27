using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace Kingmaker.UnitLogic.FactLogic;

[AllowedOn(typeof(BlueprintAbility))]
[TypeId("ad05cd9aa5084d5eb9bb95bfdcb04c18")]
public class WeaponReloadLogic : BlueprintComponent
{
	public bool ReloadsGrenadeBelt;

	public bool IsAvailable(AbilityData ability)
	{
		MechanicEntity caster = ability.Caster;
		ItemEntityWeapon weapon = ability.Weapon;
		if (caster == null || weapon == null)
		{
			return false;
		}
		if (ReloadsGrenadeBelt)
		{
			return !GetBeltUnavailabilityReason(caster).HasValue;
		}
		if (!caster.IsPlayerFaction)
		{
			return !ability.HasEnoughAmmo;
		}
		return weapon.CurrentAmmo < weapon.Blueprint.WarhammerMaxAmmo;
	}

	public AbilityData.UnavailabilityReasonType? GetUnavailabilityReason(AbilityData ability)
	{
		MechanicEntity caster = ability.Caster;
		ItemEntityWeapon weapon = ability.Weapon;
		if (caster == null || weapon == null)
		{
			return null;
		}
		if (ReloadsGrenadeBelt)
		{
			return GetBeltUnavailabilityReason(caster);
		}
		if (weapon.CurrentAmmo < weapon.Blueprint.WarhammerMaxAmmo)
		{
			return null;
		}
		return AbilityData.UnavailabilityReasonType.AlreadyFullAmmo;
	}

	private static AbilityData.UnavailabilityReasonType? GetBeltUnavailabilityReason(MechanicEntity caster)
	{
		if (!caster.IsPlayerFaction || !(caster is BaseUnitEntity unit) || !GrenadeBeltHelper.HasFreeQuickSlot(unit))
		{
			return AbilityData.UnavailabilityReasonType.AlreadyFullAmmo;
		}
		if (!GrenadeBeltHelper.HasStashGrenade(unit))
		{
			return AbilityData.UnavailabilityReasonType.NoGrenadesInInventory;
		}
		return null;
	}
}
