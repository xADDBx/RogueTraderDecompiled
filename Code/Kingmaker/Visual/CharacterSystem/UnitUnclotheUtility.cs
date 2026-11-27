using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Base;
using Kingmaker.Blueprints.Items.Augments;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items.Slots;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic;

namespace Kingmaker.Visual.CharacterSystem;

public static class UnitUnclotheUtility
{
	private const string FemaleUnderwearName = "EE_Underwear1_F_Any";

	private const string MaleUnderwearName = "EE_Underwear1_M_Any";

	private static readonly string[] BaseClothingNameParts = new string[10] { "baseoutfit", "baseou", "cape", "backpack", "armor", "gloves", "belt", "pants", "boots", "helmet" };

	public static bool ShouldSkipUnclothe(BaseUnitEntity unit)
	{
		bool flag = unit != null && unit.Body?.Mechadendrites?.Any((EquipmentSlot<BlueprintItemMechadendrite> slot) => slot?.MaybeItem != null) == true;
		return !unit.IsMainCharacter && flag;
	}

	public static bool IsUnderwear(EquipmentEntity ee)
	{
		return (ee?.name?.ToLower().Contains("underwear")).GetValueOrDefault();
	}

	public static bool IsBaseClothing(EquipmentEntity ee)
	{
		string @object = ee.name.ToLower();
		return BaseClothingNameParts.Any(@object.Contains);
	}

	public static List<EquipmentEntity> GetNakedEquipmentEntities(BaseUnitEntity unit, Character currentAvatar, Character prefabAvatar)
	{
		DollData doll = unit.ViewSettings.Doll;
		if (doll != null && doll.EquipmentEntityIds.Count > 0)
		{
			List<EquipmentEntity> list = (from id in doll.EquipmentEntityIds
				select ResourcesLibrary.TryGetResource<EquipmentEntity>(id) into ee
				where ee != null
				select ee).ToList();
			if (doll.RacePreset != null)
			{
				list.AddRange(from link in doll.RacePreset.Skin.GetLinks(unit.Gender, doll.RacePreset.RaceId)
					select link.Load() into ee
					where ee != null
					select ee);
			}
			return list;
		}
		if (unit.IsMainCharacter)
		{
			BlueprintCharGenRoot instance = BlueprintCharGenRoot.Instance;
			List<EquipmentEntity> dontUnequipLoaded = (from x in ((unit.Gender == Gender.Male) ? instance.MaleDontUnequip : instance.FemaleDontUnequip)?.Select((EquipmentEntityLink x) => x.Load())
				where x != null
				select x).ToList() ?? new List<EquipmentEntity>();
			return currentAvatar.EquipmentEntities.Where((EquipmentEntity ee) => dontUnequipLoaded.Contains(ee)).ToList();
		}
		return (from link in prefabAvatar.SavedEquipmentEntities
			select link.Load() into ee
			where ee != null && !IsBaseClothing(ee)
			select ee).ToList();
	}

	public static EquipmentEntity GetTargetUnderwear(BaseUnitEntity unit)
	{
		BlueprintCharGenRoot instance = BlueprintCharGenRoot.Instance;
		EquipmentEntityLink[] obj = ((unit.Gender == Gender.Female) ? instance.FemaleClothes : instance.MaleClothes);
		string targetName = ((unit.Gender == Gender.Female) ? "EE_Underwear1_F_Any" : "EE_Underwear1_M_Any");
		return obj?.Select((EquipmentEntityLink link) => link.Load()).FirstOrDefault((EquipmentEntity ee) => ee != null && ee.name == targetName);
	}

	public static IEnumerable<(EquipmentEntity Entity, AugmentSlot Slot)> GetAugmentEquipmentEntities(BaseUnitEntity unit, bool useDollRoomVisuals = false)
	{
		IReadOnlyDictionary<BlueprintAugmentSlot, AugmentSlot> readOnlyDictionary = unit.Body?.Augments?.Slots;
		if (readOnlyDictionary == null)
		{
			yield break;
		}
		Gender gender = unit.Gender;
		Race race = (unit.Progression?.Race?.RaceId).GetValueOrDefault();
		BlueprintAugmentsRoot augmentsRoot = BlueprintRoot.Instance.Augments;
		foreach (AugmentSlot augmentSlot in readOnlyDictionary.Values)
		{
			KingmakerEquipmentEntity kingmakerEquipmentEntity = ((!useDollRoomVisuals) ? augmentSlot?.GetVisualItemBlueprint()?.EquipmentEntity : (augmentsRoot?.GetDollRoomVisual(unit, augmentSlot) ?? augmentSlot?.ItemBlueprint?.EquipmentEntity));
			if (kingmakerEquipmentEntity == null)
			{
				continue;
			}
			foreach (EquipmentEntity item in kingmakerEquipmentEntity.Load(gender, race))
			{
				yield return (Entity: item, Slot: augmentSlot);
			}
		}
	}

	public static void AddAugmentEquipmentEntities(BaseUnitEntity unit, Character avatar)
	{
		foreach (var augmentEquipmentEntity in GetAugmentEquipmentEntities(unit))
		{
			EquipmentEntity item = augmentEquipmentEntity.Entity;
			avatar.AddEquipmentEntity(item);
			ApplySavedRamp(avatar, item);
		}
	}

	public static void ApplySavedRamp(Character avatar, EquipmentEntity ee)
	{
		Character.SelectedRampIndices selectedRampIndices = avatar.SavedBeforeCutsceneRampIndices.FirstOrDefault((Character.SelectedRampIndices x) => x.EquipmentEntity == ee);
		if (selectedRampIndices != null)
		{
			avatar.SetRampIndices(ee, selectedRampIndices.PrimaryIndex, selectedRampIndices.SecondaryIndex);
		}
	}
}
