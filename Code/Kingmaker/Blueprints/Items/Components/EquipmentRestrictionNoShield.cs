using JetBrains.Annotations;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;

namespace Kingmaker.Blueprints.Items.Components;

[KDB("Запрет работает в обе стороны: предмет нельзя надеть, пока надет щит, и щит нельзя надеть, пока надет предмет.")]
[TypeId("c77b7fae6d56958438e1bb2af0e67dec")]
public class EquipmentRestrictionNoShield : EquipmentRestriction
{
	public override bool CanBeEquippedBy(MechanicEntity unit)
	{
		return FindEquippedShield(unit) == null;
	}

	[CanBeNull]
	public static ItemEntityShield FindEquippedShield(MechanicEntity unit)
	{
		PartUnitBody partUnitBody = unit?.GetBodyOptional();
		if (partUnitBody == null)
		{
			return null;
		}
		foreach (HandsEquipmentSet handsEquipmentSet in partUnitBody.HandsEquipmentSets)
		{
			if (handsEquipmentSet?.SecondaryHand.MaybeItem is ItemEntityShield result)
			{
				return result;
			}
		}
		return null;
	}

	[CanBeNull]
	public static ItemEntity FindBlockingItem(MechanicEntity unit)
	{
		PartUnitBody partUnitBody = unit?.GetBodyOptional();
		if (partUnitBody == null)
		{
			return null;
		}
		foreach (ItemSlot allSlot in partUnitBody.AllSlots)
		{
			ItemEntity itemEntity = allSlot?.MaybeItem;
			if (itemEntity?.Blueprint?.GetComponent<EquipmentRestrictionNoShield>() != null)
			{
				return itemEntity;
			}
		}
		return null;
	}
}
