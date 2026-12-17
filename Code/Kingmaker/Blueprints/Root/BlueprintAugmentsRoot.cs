using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Items.Augments;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.ResourceLinks;
using Kingmaker.Visual.CharacterSystem;
using UnityEngine;

namespace Kingmaker.Blueprints.Root;

[TypeId("2e6d0752c3d64ce5a901f1c1f62a5347")]
public class BlueprintAugmentsRoot : BlueprintScriptableObject
{
	[Serializable]
	public class AugmentDollRoomVisual
	{
		public BlueprintUnitReference Unit;

		public BlueprintAugmentSlotReference Slot;

		[Tooltip("The lore visual can't be changed: the entry applies whatever is in the slot, an empty slot included. Items is not checked.")]
		public bool IsLocked;

		[Tooltip("Lore augments of the unit for the slot; the entry applies while one of them is in the slot.")]
		public BlueprintItemAugmentReference[] Items = Array.Empty<BlueprintItemAugmentReference>();

		[Tooltip("Visual of the lore augments. Empty — the equipped item's own visual.")]
		public KingmakerEquipmentEntityReference EquipmentEntity;

		[Tooltip("EEs of the unit's base look shown only while a lore augment is in the slot.")]
		public EquipmentEntityLink[] HiddenEquipmentEntities = Array.Empty<EquipmentEntityLink>();

		public bool MatchesUnit(BaseUnitEntity unit)
		{
			BlueprintUnit blueprintUnit = Unit?.Get();
			if (blueprintUnit != null)
			{
				if (blueprintUnit != unit.Blueprint)
				{
					return blueprintUnit == unit.OriginalBlueprint;
				}
				return true;
			}
			return false;
		}

		public bool AppliesTo(BlueprintItemAugment item)
		{
			if (!IsLocked)
			{
				if (item != null && Items != null)
				{
					return Items.Any((BlueprintItemAugmentReference r) => r?.Get() == item);
				}
				return false;
			}
			return true;
		}
	}

	[Serializable]
	public class Reference : BlueprintReference<BlueprintAugmentsRoot>
	{
	}

	[SerializeField]
	private BlueprintAugmentSlotReference[] m_CommonSlots;

	[SerializeField]
	[Tooltip("Lore augment visuals of the naked unit: the augmentations window and cutscene undress. Dressed, the unit keeps its own look (e.g. the arm from its base outfit).")]
	private AugmentDollRoomVisual[] m_DollRoomVisuals = Array.Empty<AugmentDollRoomVisual>();

	private static HashSet<BlueprintAugmentSlot> s_CommonSlotsCache;

	public IReadOnlyCollection<BlueprintAugmentSlot> CommonSlots => s_CommonSlotsCache ?? (s_CommonSlotsCache = m_CommonSlots.Select((BlueprintAugmentSlotReference r) => r.Get()).ToHashSet());

	public KingmakerEquipmentEntity GetDollRoomVisual(BaseUnitEntity unit, AugmentSlot slot)
	{
		if (unit == null || slot == null || m_DollRoomVisuals == null)
		{
			return null;
		}
		AugmentDollRoomVisual[] dollRoomVisuals = m_DollRoomVisuals;
		foreach (AugmentDollRoomVisual augmentDollRoomVisual in dollRoomVisuals)
		{
			if (augmentDollRoomVisual != null && augmentDollRoomVisual.Slot?.Get() == slot.Blueprint && augmentDollRoomVisual.MatchesUnit(unit) && augmentDollRoomVisual.AppliesTo(slot.ItemBlueprint))
			{
				return augmentDollRoomVisual.EquipmentEntity?.Get();
			}
		}
		return null;
	}

	public KingmakerEquipmentEntity GetLockedVisual(BaseUnitEntity unit, AugmentSlot slot)
	{
		if (unit == null || slot == null || m_DollRoomVisuals == null)
		{
			return null;
		}
		AugmentDollRoomVisual[] dollRoomVisuals = m_DollRoomVisuals;
		foreach (AugmentDollRoomVisual augmentDollRoomVisual in dollRoomVisuals)
		{
			if (augmentDollRoomVisual != null && augmentDollRoomVisual.IsLocked && augmentDollRoomVisual.Slot?.Get() == slot.Blueprint && augmentDollRoomVisual.MatchesUnit(unit))
			{
				return augmentDollRoomVisual.EquipmentEntity?.Get();
			}
		}
		return null;
	}

	public bool IsHiddenInDollRoom(BaseUnitEntity unit, EquipmentEntity ee)
	{
		if (unit == null || ee == null || m_DollRoomVisuals == null)
		{
			return false;
		}
		AugmentDollRoomVisual[] dollRoomVisuals = m_DollRoomVisuals;
		foreach (AugmentDollRoomVisual augmentDollRoomVisual in dollRoomVisuals)
		{
			if (augmentDollRoomVisual?.HiddenEquipmentEntities == null || !augmentDollRoomVisual.MatchesUnit(unit) || !augmentDollRoomVisual.HiddenEquipmentEntities.Any((EquipmentEntityLink link) => link?.Load() == ee))
			{
				continue;
			}
			BlueprintAugmentSlot blueprintAugmentSlot = augmentDollRoomVisual.Slot?.Get();
			AugmentSlot value = null;
			if (blueprintAugmentSlot != null)
			{
				PartUnitBody body = unit.Body;
				if (body != null && body.Augments?.Slots.TryGetValue(blueprintAugmentSlot, out value) == true && augmentDollRoomVisual.AppliesTo(value.ItemBlueprint))
				{
					continue;
				}
			}
			return true;
		}
		return false;
	}
}
