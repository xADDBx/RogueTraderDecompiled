using System.Collections.Generic;
using System.Linq;
using Code.Enums;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;

namespace Kingmaker.Items;

public static class GrenadeBeltHelper
{
	public static bool IsGrenade([CanBeNull] ItemEntity item)
	{
		if (item is ItemEntityUsable)
		{
			return item.Blueprint.Tag.HasFlag(ItemTag.Grenade);
		}
		return false;
	}

	[CanBeNull]
	public static ItemEntityUsable GetFirstGrenade([CanBeNull] BaseUnitEntity unit)
	{
		UsableSlot[] array = unit?.Body?.QuickSlots;
		if (array == null)
		{
			return null;
		}
		UsableSlot[] array2 = array;
		foreach (UsableSlot usableSlot in array2)
		{
			if (usableSlot.HasItem && IsGrenade(usableSlot.Item) && GetShotsLeft(usableSlot.Item) > 0)
			{
				return usableSlot.Item;
			}
		}
		return null;
	}

	public static bool IsStoppedByEmptyBelt([CanBeNull] AbilityData ability)
	{
		MechanicEntity mechanicEntity = ability?.Caster;
		if (mechanicEntity == null)
		{
			return false;
		}
		IAbilityCasterRestriction[] casterRestrictions = ability.Blueprint.CasterRestrictions;
		foreach (IAbilityCasterRestriction abilityCasterRestriction in casterRestrictions)
		{
			if (abilityCasterRestriction.IsCasterRestrictionPassed(mechanicEntity))
			{
				continue;
			}
			if (!(abilityCasterRestriction is AbilityCasterHasGrenadeOnBelt))
			{
				if (abilityCasterRestriction is AbilityCasterMainWeaponHasAmmo abilityCasterMainWeaponHasAmmo)
				{
					return abilityCasterMainWeaponHasAmmo.IsFedFromBelt(mechanicEntity);
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public static bool HasFreeQuickSlot([CanBeNull] BaseUnitEntity unit)
	{
		UsableSlot[] array = unit?.Body?.QuickSlots;
		if (array == null)
		{
			return false;
		}
		UsableSlot[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			if (!array2[i].HasItem)
			{
				return true;
			}
		}
		return false;
	}

	public static IEnumerable<ItemEntity> GetStashGrenades([CanBeNull] BaseUnitEntity unit)
	{
		UsableSlot[] quickSlots = unit?.Body?.QuickSlots;
		if (quickSlots == null)
		{
			yield break;
		}
		foreach (ItemEntity item in Game.Instance.Player.Inventory)
		{
			if (FitsBelt(quickSlots, item))
			{
				yield return item;
			}
		}
	}

	public static bool HasStashGrenade([CanBeNull] BaseUnitEntity unit)
	{
		UsableSlot[] array = unit?.Body?.QuickSlots;
		if (array == null)
		{
			return false;
		}
		foreach (ItemEntity item in Game.Instance.Player.Inventory)
		{
			ItemSlot[] quickSlots = array;
			if (FitsBelt(quickSlots, item))
			{
				return true;
			}
		}
		return false;
	}

	private static bool FitsBelt([NotNull] ItemSlot[] quickSlots, [NotNull] ItemEntity item)
	{
		if (item.HoldingSlot != null || !IsGrenade(item))
		{
			return false;
		}
		for (int i = 0; i < quickSlots.Length; i++)
		{
			if (quickSlots[i].PossibleEquipItem(item))
			{
				return true;
			}
		}
		return false;
	}

	public static int GetGrenadesCount([CanBeNull] BaseUnitEntity unit)
	{
		UsableSlot[] array = unit?.Body?.QuickSlots;
		if (array == null)
		{
			return 0;
		}
		int num = 0;
		UsableSlot[] array2 = array;
		foreach (UsableSlot usableSlot in array2)
		{
			if (usableSlot.HasItem && IsGrenade(usableSlot.Item))
			{
				num += GetShotsLeft(usableSlot.Item);
			}
		}
		return num;
	}

	public static int GetGrenadeSlotsCount([CanBeNull] BaseUnitEntity unit)
	{
		UsableSlot[] array = unit?.Body?.QuickSlots;
		if (array == null)
		{
			return 0;
		}
		int num = 0;
		UsableSlot[] array2 = array;
		foreach (UsableSlot usableSlot in array2)
		{
			if (usableSlot.HasItem && IsGrenade(usableSlot.Item))
			{
				num++;
			}
		}
		return num;
	}

	public static int GetSlotsAvailableForGrenades([CanBeNull] BaseUnitEntity unit)
	{
		UsableSlot[] array = unit?.Body?.QuickSlots;
		if (array == null)
		{
			return 0;
		}
		int num = 0;
		UsableSlot[] array2 = array;
		foreach (UsableSlot usableSlot in array2)
		{
			if (!usableSlot.HasItem || IsGrenade(usableSlot.Item))
			{
				num++;
			}
		}
		return num;
	}

	private static int GetShotsLeft([NotNull] ItemEntityUsable grenade)
	{
		if (grenade.IsSpendCharges)
		{
			if (grenade.Count <= 1)
			{
				return grenade.Charges;
			}
			return grenade.Count;
		}
		return 1;
	}

	[CanBeNull]
	public static BlueprintAbility GetGrenadeAbility([CanBeNull] ItemEntity grenade)
	{
		return (grenade?.Blueprint as BlueprintItemEquipment)?.Abilities.FirstOrDefault();
	}
}
