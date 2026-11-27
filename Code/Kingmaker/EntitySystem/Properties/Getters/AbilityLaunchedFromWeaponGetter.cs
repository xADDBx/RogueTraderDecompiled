using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.Items;
using Owlcat.QA.Validation;
using Owlcat.Runtime.Core.Utility.EditorAttributes;
using UnityEngine;

namespace Kingmaker.EntitySystem.Properties.Getters;

[TypeId("af9885441dff0044289ff4e70600a757")]
[KDB("1, если абилка выпущена из одного из указанных оружий — например граната, вылетевшая из гранатомёта.\r\nПодходят и прототипы указанного оружия. У гранаты, брошенной рукой с пояса, 0.")]
public class AbilityLaunchedFromWeaponGetter : MechanicEntityPropertyGetter, PropertyContextAccessor.IOptionalAbility, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase
{
	[SerializeField]
	[ValidateNotEmpty]
	[ValidateNoNullEntries]
	[InfoBox("The weapon the ability was FIRED THROUGH, or one of its prototypes. For a grenade shot out of a launcher this is the launcher")]
	private BlueprintItemWeaponReference[] m_Weapons;

	public ReferenceArrayProxy<BlueprintItemWeapon> Weapons
	{
		get
		{
			BlueprintReference<BlueprintItemWeapon>[] weapons = m_Weapons;
			return weapons;
		}
	}

	protected override int GetBaseValue()
	{
		ItemEntityWeapon itemEntityWeapon = this.GetAbility()?.LaunchedFromWeapon;
		if (itemEntityWeapon == null)
		{
			return 0;
		}
		for (BlueprintItemWeapon blueprintItemWeapon = itemEntityWeapon.Blueprint; blueprintItemWeapon != null; blueprintItemWeapon = blueprintItemWeapon.PrototypeLink as BlueprintItemWeapon)
		{
			if (Weapons.HasReference(blueprintItemWeapon))
			{
				return 1;
			}
		}
		return 0;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Ability was launched from " + string.Join("|", from i in Weapons
			where i != null
			select i.name) + " (or its prototype)";
	}
}
