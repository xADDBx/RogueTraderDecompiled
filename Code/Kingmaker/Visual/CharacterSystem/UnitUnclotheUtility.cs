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

	private static readonly string[] BaseClothingNameParts = new string[13]
	{
		"baseoutfit", "baseou", "cape", "backpack", "armor", "gloves", "belt", "pants", "boots", "helmet",
		"mask", "cloak", "accesoriesoutfit"
	};

	public static bool ShouldSkipUnclothe(BaseUnitEntity unit)
	{
		bool flag = unit != null && unit.Body?.Mechadendrites?.Any((EquipmentSlot<BlueprintItemMechadendrite> slot) => slot?.MaybeItem != null) == true;
		return !IsRogueTrader(unit) && flag;
	}

	private static bool IsRogueTrader(BaseUnitEntity unit)
	{
		BaseUnitEntity mainCharacterOriginalEntity = Game.Instance.Player.MainCharacterOriginalEntity;
		for (BaseUnitEntity baseUnitEntity = unit; baseUnitEntity != null; baseUnitEntity = baseUnitEntity.CopyOf.Entity)
		{
			if (baseUnitEntity == mainCharacterOriginalEntity)
			{
				return true;
			}
		}
		return false;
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
		if (IsRogueTrader(unit))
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
			KingmakerEquipmentEntity kingmakerEquipmentEntity = ((!useDollRoomVisuals) ? (augmentsRoot?.GetLockedVisual(unit, augmentSlot) ?? augmentSlot?.GetVisualItemBlueprint()?.EquipmentEntity) : (augmentsRoot?.GetDollRoomVisual(unit, augmentSlot) ?? augmentSlot?.ItemBlueprint?.EquipmentEntity));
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

	public static bool TryGetUnclotheAvatar(BaseUnitEntity unit, string logTag, out Character avatar)
	{
		avatar = unit?.View?.CharacterAvatar;
		if (avatar == null)
		{
			PFLog.TechArt.Error("[" + logTag + "] Character avatar not found for unit " + unit?.CharacterName);
			return false;
		}
		if (avatar.BakedCharacter != null)
		{
			PFLog.TechArt.Log("[" + logTag + "] Skip baked character: " + unit.CharacterName);
			return false;
		}
		if (ShouldSkipUnclothe(unit))
		{
			PFLog.TechArt.Log("[" + logTag + "] Skip unit with mechadendrites: " + unit.CharacterName);
			return false;
		}
		return true;
	}

	public static bool IsUnclothed(Character avatar)
	{
		return avatar.SavedBeforeCutsceneShowHelmAboveAll.HasValue;
	}

	public static void Unclothe(BaseUnitEntity unit, Character avatar, string logTag)
	{
		if (IsUnclothed(avatar))
		{
			PFLog.TechArt.Log("[" + logTag + "] Skip unclothe, " + unit.CharacterName + " is already unclothed");
			return;
		}
		avatar.SavedBeforeCutsceneEquipment.Clear();
		avatar.SavedBeforeCutsceneRampIndices.Clear();
		avatar.SavedBeforeCutsceneEquipment.AddRange(avatar.EquipmentEntities);
		avatar.SavedBeforeCutsceneRampIndices.AddRange(avatar.RampIndices);
		avatar.SavedBeforeCutsceneShowHelmAboveAll = unit.UISettings.ShowHelmAboveAll;
		avatar.UpdateHelmetVisibilityAboveAll(showHelmetAboveAll: false);
		List<EquipmentEntity> nakedEquipmentEntities = GetNakedEquipmentEntities(unit, avatar, avatar);
		avatar.RemoveAllEquipmentEntities();
		BlueprintAugmentsRoot augments = BlueprintRoot.Instance.Augments;
		foreach (EquipmentEntity item in nakedEquipmentEntities)
		{
			if (!IsUnderwear(item) && (augments == null || !augments.IsHiddenInDollRoom(unit, item)))
			{
				avatar.AddEquipmentEntity(item);
				ApplySavedRamp(avatar, item);
			}
		}
		EquipmentEntity targetUnderwear = GetTargetUnderwear(unit);
		if (targetUnderwear != null)
		{
			avatar.AddEquipmentEntity(targetUnderwear);
		}
		AddAugmentEquipmentEntities(unit, avatar);
		RebuildNow(avatar);
		unit.View.HandsEquipment.HiddenByCutscene = true;
		unit.View.HandsEquipment.UpdateVisibility(isVisible: false);
		unit.View.HandsEquipment.UpdateBeltPrefabs();
		PFLog.TechArt.Log("[" + logTag + "] Unclothed " + unit.CharacterName + ": " + $"{avatar.SavedBeforeCutsceneEquipment.Count} -> {avatar.EquipmentEntities.Count} EE");
	}

	public static void Clothe(BaseUnitEntity unit, Character avatar, string logTag)
	{
		if (!IsUnclothed(avatar))
		{
			PFLog.TechArt.Log("[" + logTag + "] Skip clothe, " + unit.CharacterName + " is not unclothed");
			return;
		}
		avatar.UpdateHelmetVisibilityAboveAll(avatar.SavedBeforeCutsceneShowHelmAboveAll.Value);
		avatar.SavedBeforeCutsceneShowHelmAboveAll = null;
		avatar.RemoveAllEquipmentEntities();
		avatar.RestoreEquipment();
		foreach (EquipmentEntity item in avatar.SavedBeforeCutsceneEquipment)
		{
			ApplySavedRamp(avatar, item);
		}
		unit.View.UpdateBodyEquipmentModel();
		avatar.IsDirty = true;
		RebuildNow(avatar);
		unit.View.HandsEquipment.HiddenByCutscene = false;
		unit.View.HandsEquipment.UpdateVisibility(isVisible: true);
		unit.View.HandsEquipment.UpdateBeltPrefabs();
		PFLog.TechArt.Log($"[{logTag}] Clothed {unit.CharacterName}: {avatar.EquipmentEntities.Count} EE");
	}

	private static void RebuildNow(Character avatar)
	{
		bool? preventUpdate = avatar.PreventUpdate;
		avatar.PreventUpdate = false;
		avatar.UpdateMesh();
		avatar.PreventUpdate = preventUpdate;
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
