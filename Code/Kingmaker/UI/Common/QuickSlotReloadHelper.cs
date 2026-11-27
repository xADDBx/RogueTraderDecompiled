using JetBrains.Annotations;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.ServiceWindows.Inventory;
using Kingmaker.Code.UI.MVVM.VM.ShipCustomization;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameCommands;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.Utility.DotNetExtensions;

namespace Kingmaker.UI.Common;

public static class QuickSlotReloadHelper
{
	private const int EquipmentSlotIndex = -1;

	private const int NoSlotIndex = -1;

	public static bool CanReload(BaseUnitEntity unit)
	{
		if (IsReloadAllowed(unit))
		{
			return HasSomethingToReload(unit);
		}
		return false;
	}

	public static bool HasSomethingToReload(BaseUnitEntity unit)
	{
		if (unit != null && unit.LifeState.IsConscious && unit.CanBeControlled() && GetReloadAbility(unit) != null && GrenadeBeltHelper.HasFreeQuickSlot(unit))
		{
			return GrenadeBeltHelper.HasStashGrenade(unit);
		}
		return false;
	}

	public static int GetFirstFreeQuickSlotIndex(BaseUnitEntity unit)
	{
		UsableSlot[] array = unit?.Body.QuickSlots;
		if (array == null)
		{
			return -1;
		}
		for (int i = 0; i < array.Length; i++)
		{
			if (!array[i].HasItem)
			{
				return i;
			}
		}
		return -1;
	}

	public static bool IsValidQuickSlotTarget(ItemSlot slot, ItemEntity item)
	{
		if (!(slot is UsableSlot) || item == null)
		{
			return false;
		}
		if (!slot.HasItem && !slot.Lock && GrenadeBeltHelper.IsGrenade(item))
		{
			return slot.PossibleEquipItem(item);
		}
		return false;
	}

	public static bool IsValidQuickSlotTarget(BaseUnitEntity unit, int index, ItemEntity item)
	{
		UsableSlot[] array = unit?.Body.QuickSlots;
		if (array == null || index < 0 || index >= array.Length)
		{
			return false;
		}
		return IsValidQuickSlotTarget(array[index], item);
	}

	public static bool CanPutToQuickSlot(BaseUnitEntity unit, int index, ItemEntity item)
	{
		if (IsReloadAllowed(unit))
		{
			return IsValidQuickSlotTarget(unit, index, item);
		}
		return false;
	}

	public static bool TryPutToQuickSlot(BaseUnitEntity unit, int index, ItemEntity item)
	{
		if (!CanPutToQuickSlot(unit, index, item))
		{
			return false;
		}
		ItemSlotRef to = new ItemSlotRef(EquipSlotType.QuickSlot1, index, -1, item, item.Collection, ShipComponentSlotType.PlasmaDrives);
		Game.Instance.GameCommandQueue.ReloadQuickSlot(item, unit, to);
		return true;
	}

	public static bool TryPutToFirstFreeQuickSlot(BaseUnitEntity unit, ItemEntity item)
	{
		return TryPutToQuickSlot(unit, GetFirstFreeQuickSlotIndex(unit), item);
	}

	private static AbilityData GetReloadAbility(BaseUnitEntity unit)
	{
		PartUnitBody partUnitBody = unit?.Body;
		if (partUnitBody == null)
		{
			return null;
		}
		return GetReloadAbility(partUnitBody.PrimaryHand) ?? GetReloadAbility(partUnitBody.SecondaryHand);
	}

	private static AbilityData GetReloadAbility(HandSlot hand)
	{
		return GetReloadAbility(hand?.MaybeWeapon);
	}

	private static AbilityData GetReloadAbility([CanBeNull] ItemEntityWeapon weapon)
	{
		return weapon?.Abilities.FirstItem((Ability ability) => ability.Blueprint == UIConfig.Instance.GrenadeLauncherReloadAbility)?.Data;
	}

	public static bool FeedsFromBelt([CanBeNull] ItemEntityWeapon weapon)
	{
		return GetReloadAbility(weapon) != null;
	}

	public static bool IsReloadAllowed(BaseUnitEntity unit)
	{
		if (unit == null || Game.Instance?.Player == null || !unit.CanBeControlled())
		{
			return false;
		}
		TurnController turnController = Game.Instance.TurnController;
		if (turnController.TurnBasedModeActive && !turnController.IsPreparationTurn)
		{
			return turnController.CurrentUnit == unit;
		}
		return true;
	}
}
