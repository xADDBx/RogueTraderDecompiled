using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility.Attributes;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components;

[AllowedOn(typeof(BlueprintAbility))]
[TypeId("b4dae371427041c0a5a50b366d5a1b74")]
public class UseCurrentWeaponAnimation : BlueprintComponent
{
	public bool OnlyMeleeWeapon;

	[KDB("Брать ли в том числе FX с абилки оружия вместо текущих с абилки")]
	[Tooltip("Брать FX с абилки оружия")]
	public bool UseWeaponFx = true;

	[KDB("Брать ли звуки с абилки оружия. Если выключено, звуки берутся из SoundSettings в FX Settings самой абилки, а анимация и визуальные FX остаются от оружия. Если у абилки SoundSettings не задан - звук идет от оружия.")]
	[Tooltip("Брать звуки с абилки оружия")]
	[ShowIf("UseWeaponFx")]
	public bool UseWeaponSfx = true;

	public bool ShouldUseWeaponSfx
	{
		get
		{
			if (UseWeaponFx)
			{
				return UseWeaponSfx;
			}
			return false;
		}
	}

	public ItemEntityWeapon GetWeapon(MechanicEntity caster)
	{
		ItemEntityWeapon firstWeapon = caster.GetFirstWeapon();
		ItemEntityWeapon secondaryHandWeapon = caster.GetSecondaryHandWeapon();
		if (firstWeapon == null || (OnlyMeleeWeapon && !firstWeapon.Blueprint.IsMelee))
		{
			return secondaryHandWeapon;
		}
		return firstWeapon;
	}
}
