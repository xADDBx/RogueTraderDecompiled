using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities;
using UnityEngine;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("53ddc60b996d4bd2aa81e66b49d5f97d")]
public class CheckAbilityWeaponRangeTypeGetter : PropertyGetter, PropertyContextAccessor.IOptionalAbilityWeapon, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase, PropertyContextAccessor.IOptionalAbility
{
	private enum WeaponRangeType
	{
		Melee,
		Ranged
	}

	[SerializeField]
	private WeaponRangeType m_RangeType;

	protected override int GetBaseValue()
	{
		ItemEntityWeapon abilityWeapon = this.GetAbilityWeapon();
		if (abilityWeapon == null)
		{
			return 0;
		}
		AbilityData ability = this.GetAbility();
		bool flag = ((ability?.Weapon == abilityWeapon) ? ability.IsMelee : abilityWeapon.Blueprint.IsMelee);
		if ((flag && m_RangeType == WeaponRangeType.Melee) || (!flag && m_RangeType == WeaponRangeType.Ranged))
		{
			return 1;
		}
		return 0;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		string text = ((m_RangeType == WeaponRangeType.Melee) ? "Melee" : "Ranged");
		return "Ability Weapon Range is " + text;
	}
}
