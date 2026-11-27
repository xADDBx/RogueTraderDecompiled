using System;
using System.Collections.Generic;
using System.Text;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using UnityEngine;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("82291f7a1d9b4de39ab337e8712715d4")]
public class EquippedWeaponBlueprintStatsGetter : MechanicEntityPropertyGetter, PropertyContextAccessor.IAbilityWeapon, PropertyContextAccessor.IRequired, PropertyContextAccessor.IBase
{
	public enum HandRestriction
	{
		AnyHand,
		PrimaryHand,
		SecondaryHand
	}

	[SerializeField]
	private CurrentWeaponBlueprintStatsGetter.WeaponStatType StatType;

	[SerializeField]
	private HandRestriction Hand;

	public bool RestrictByFamily;

	[ShowIf("RestrictByFamily")]
	public WeaponFamily AllowedWeaponFamily;

	[ShowIf("RestrictByFamily")]
	public bool InvertFamilyRestriction;

	public bool RestrictByCategory;

	[ShowIf("RestrictByCategory")]
	public WeaponCategory AllowedWeaponCategory;

	[ShowIf("RestrictByCategory")]
	public bool InvertCategoryRestriction;

	public bool RestrictByClassification;

	[ShowIf("RestrictByClassification")]
	public WeaponClassification[] AllowedWeaponClassifications;

	[ShowIf("RestrictByClassification")]
	public bool InvertClassificationRestriction;

	public bool RestrictByEquipmentFact;

	[ShowIf("RestrictByEquipmentFact")]
	public List<BlueprintUnitFactReference> AllowedFacts;

	[ShowIf("RestrictByEquipmentFact")]
	public bool InvertFactRestriction;

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		StringBuilder stringBuilder = new StringBuilder(StatType.ToString() + " of equipped weapon under restrictions");
		if (Hand != 0)
		{
			stringBuilder.Append(", " + Hand);
		}
		if (RestrictByFamily)
		{
			AppendRestrictionCaption(stringBuilder, AllowedWeaponFamily.ToString(), InvertFamilyRestriction);
		}
		if (RestrictByCategory)
		{
			AppendRestrictionCaption(stringBuilder, AllowedWeaponCategory.ToString(), InvertCategoryRestriction);
		}
		if (RestrictByClassification)
		{
			string value = ((AllowedWeaponClassifications == null) ? string.Empty : string.Join("/", AllowedWeaponClassifications));
			AppendRestrictionCaption(stringBuilder, value, InvertClassificationRestriction);
		}
		if (RestrictByEquipmentFact)
		{
			AppendRestrictionCaption(stringBuilder, "equipment fact", InvertFactRestriction);
		}
		return stringBuilder.ToString();
	}

	protected override int GetBaseValue()
	{
		ItemEntityWeapon correctWeapon = GetCorrectWeapon();
		if (correctWeapon == null)
		{
			PFLog.EntityFact.Warning($"no valid weapon for EquippedWeaponBlueprintStatsGetter of {base.CurrentEntity}");
			return 0;
		}
		switch (StatType)
		{
		case CurrentWeaponBlueprintStatsGetter.WeaponStatType.Damage:
			return correctWeapon.Blueprint.WarhammerDamage;
		case CurrentWeaponBlueprintStatsGetter.WeaponStatType.MaxDamage:
			return correctWeapon.Blueprint.WarhammerMaxDamage;
		case CurrentWeaponBlueprintStatsGetter.WeaponStatType.Penetration:
			return correctWeapon.Blueprint.WarhammerPenetration;
		case CurrentWeaponBlueprintStatsGetter.WeaponStatType.DodgePenetration:
			return correctWeapon.Blueprint.DodgePenetration;
		case CurrentWeaponBlueprintStatsGetter.WeaponStatType.AdditionalHitChance:
			return correctWeapon.Blueprint.AdditionalHitChance;
		case CurrentWeaponBlueprintStatsGetter.WeaponStatType.Recoil:
			return correctWeapon.Blueprint.WarhammerRecoil;
		case CurrentWeaponBlueprintStatsGetter.WeaponStatType.MaxDistance:
			return correctWeapon.Blueprint.WarhammerMaxDistance;
		case CurrentWeaponBlueprintStatsGetter.WeaponStatType.MaxAmmo:
			return correctWeapon.Blueprint.WarhammerMaxAmmo;
		case CurrentWeaponBlueprintStatsGetter.WeaponStatType.RateOfFire:
			return correctWeapon.Blueprint.RateOfFire;
		default:
			PFLog.Ability.Error($"Wrong stat type in EquippedWeaponBlueprintStatsGetter : {StatType}");
			return 0;
		}
	}

	[CanBeNull]
	private ItemEntityWeapon GetCorrectWeapon()
	{
		PartUnitBody bodyOptional = base.CurrentEntity.GetBodyOptional();
		if (bodyOptional == null)
		{
			return null;
		}
		HandsEquipmentSet currentHandsEquipmentSet = bodyOptional.CurrentHandsEquipmentSet;
		if (Hand != HandRestriction.SecondaryHand)
		{
			ItemEntityWeapon maybeWeapon = currentHandsEquipmentSet.PrimaryHand.MaybeWeapon;
			if (IsMatchesRestrictions(maybeWeapon))
			{
				return maybeWeapon;
			}
		}
		if (Hand != HandRestriction.PrimaryHand)
		{
			ItemEntityWeapon maybeWeapon2 = currentHandsEquipmentSet.SecondaryHand.MaybeWeapon;
			if (IsMatchesRestrictions(maybeWeapon2))
			{
				return maybeWeapon2;
			}
		}
		return null;
	}

	private bool IsMatchesRestrictions([CanBeNull] ItemEntityWeapon weapon)
	{
		if (weapon == null)
		{
			return false;
		}
		BlueprintItemWeapon blueprint = weapon.Blueprint;
		if (RestrictByFamily && !PassesRestriction(blueprint.Family == AllowedWeaponFamily, InvertFamilyRestriction))
		{
			return false;
		}
		if (RestrictByCategory && !PassesRestriction(blueprint.Category == AllowedWeaponCategory, InvertCategoryRestriction))
		{
			return false;
		}
		if (RestrictByClassification && !PassesRestriction(AllowedWeaponClassifications.HasItem(blueprint.Classification), InvertClassificationRestriction))
		{
			return false;
		}
		if (RestrictByEquipmentFact && !PassesRestriction(HasAllowedFact(blueprint), InvertFactRestriction))
		{
			return false;
		}
		return true;
	}

	private bool HasAllowedFact([NotNull] BlueprintItemWeapon blueprint)
	{
		if (AllowedFacts == null)
		{
			return false;
		}
		foreach (AddFactToEquipmentWielder component in blueprint.GetComponents<AddFactToEquipmentWielder>())
		{
			if (component.Fact == null)
			{
				continue;
			}
			foreach (BlueprintUnitFactReference allowedFact in AllowedFacts)
			{
				if (allowedFact.Get() == component.Fact)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool PassesRestriction(bool matches, bool invert)
	{
		return matches != invert;
	}

	private static void AppendRestrictionCaption(StringBuilder caption, string value, bool invert)
	{
		caption.Append(invert ? (", not " + value) : (", " + value));
	}
}
