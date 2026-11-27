using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.QA;
using Kingmaker.Visual.CharacterSystem;
using UnityEngine;

namespace Kingmaker.AreaLogic.Cutscenes.Commands;

[Serializable]
[TypeId("ba6d4f6d238af3d419709dc7fdc422eb")]
public class UnclotheUnit : CommandBase
{
	[SerializeReference]
	public AbstractUnitEvaluator Unit;

	public bool ClotheON;

	protected override void OnRun(CutscenePlayerData player, bool skipping)
	{
		if (TryGetUnit(out var unit, out var avatar))
		{
			if (ClotheON)
			{
				Clothe(unit, avatar);
			}
			else
			{
				Unclothe(unit, avatar);
			}
		}
	}

	protected override void OnSetTime(double time, CutscenePlayerData player)
	{
	}

	public override bool IsFinished(CutscenePlayerData player)
	{
		return true;
	}

	public override void Interrupt(CutscenePlayerData player)
	{
		base.Interrupt(player);
		if (TryGetUnit(out var unit, out var avatar))
		{
			Clothe(unit, avatar);
		}
	}

	public override string GetCaption()
	{
		return (ClotheON ? "Clothe" : "Unclothe") + " " + (Unit ? Unit.GetCaptionShort() : "???");
	}

	public override string GetWarning()
	{
		if (!Unit || !Unit.CanEvaluate())
		{
			return "No unit specified";
		}
		return null;
	}

	private bool TryGetUnit(out BaseUnitEntity unit, out Character avatar)
	{
		avatar = null;
		unit = (Unit ? (Unit.GetValue() as BaseUnitEntity) : null);
		if (unit == null)
		{
			string text = $"[IS NOT BASE UNIT ENTITY] Cutscene command {this}, {Unit} is not BaseUnitEntity";
			if (!QAModeExceptionReporter.MaybeShowError(text))
			{
				PFLog.TechArt.Error(text);
			}
			return false;
		}
		avatar = unit.View?.CharacterAvatar;
		if (avatar == null)
		{
			PFLog.TechArt.Error("[UnclotheUnit] Character avatar not found for unit " + unit.CharacterName);
			return false;
		}
		if (avatar.BakedCharacter != null)
		{
			PFLog.TechArt.Log("[UnclotheUnit] Skip baked character: " + unit.CharacterName);
			return false;
		}
		if (UnitUnclotheUtility.ShouldSkipUnclothe(unit))
		{
			PFLog.TechArt.Log("[UnclotheUnit] Skip unit with mechadendrites: " + unit.CharacterName);
			return false;
		}
		return true;
	}

	private static void Unclothe(BaseUnitEntity unit, Character avatar)
	{
		avatar.SavedBeforeCutsceneEquipment.Clear();
		avatar.SavedBeforeCutsceneRampIndices.Clear();
		avatar.SavedBeforeCutsceneEquipment.AddRange(avatar.EquipmentEntities);
		avatar.SavedBeforeCutsceneRampIndices.AddRange(avatar.RampIndices);
		if (!avatar.SavedBeforeCutsceneShowHelmAboveAll.HasValue)
		{
			avatar.SavedBeforeCutsceneShowHelmAboveAll = unit.UISettings.ShowHelmAboveAll;
		}
		avatar.UpdateHelmetVisibilityAboveAll(showHelmetAboveAll: false);
		List<EquipmentEntity> nakedEquipmentEntities = UnitUnclotheUtility.GetNakedEquipmentEntities(unit, avatar, avatar);
		avatar.RemoveAllEquipmentEntities();
		foreach (EquipmentEntity item in nakedEquipmentEntities)
		{
			if (!UnitUnclotheUtility.IsUnderwear(item))
			{
				avatar.AddEquipmentEntity(item);
				UnitUnclotheUtility.ApplySavedRamp(avatar, item);
			}
		}
		EquipmentEntity targetUnderwear = UnitUnclotheUtility.GetTargetUnderwear(unit);
		if (targetUnderwear != null)
		{
			avatar.AddEquipmentEntity(targetUnderwear);
		}
		UnitUnclotheUtility.AddAugmentEquipmentEntities(unit, avatar);
		unit.View.HandsEquipment.UpdateVisibility(isVisible: false);
		unit.View.HandsEquipment.HiddenByCutscene = true;
		PFLog.TechArt.Log("[UnclotheUnit] Unclothed " + unit.CharacterName + ": " + $"{avatar.SavedBeforeCutsceneEquipment.Count} -> {avatar.EquipmentEntities.Count} EE");
	}

	private static void Clothe(BaseUnitEntity unit, Character avatar)
	{
		if (!avatar.SavedBeforeCutsceneShowHelmAboveAll.HasValue)
		{
			PFLog.TechArt.Log("[UnclotheUnit] Skip clothe, " + unit.CharacterName + " is not unclothed");
			return;
		}
		avatar.UpdateHelmetVisibilityAboveAll(avatar.SavedBeforeCutsceneShowHelmAboveAll.Value);
		avatar.SavedBeforeCutsceneShowHelmAboveAll = null;
		avatar.RemoveAllEquipmentEntities();
		avatar.RestoreEquipment();
		foreach (EquipmentEntity item in avatar.SavedBeforeCutsceneEquipment)
		{
			UnitUnclotheUtility.ApplySavedRamp(avatar, item);
		}
		unit.View.UpdateBodyEquipmentModel();
		avatar.IsDirty = true;
		unit.View.HandsEquipment.HiddenByCutscene = false;
		unit.View.HandsEquipment.UpdateVisibility(isVisible: true);
		PFLog.TechArt.Log($"[UnclotheUnit] Clothed {unit.CharacterName}: {avatar.EquipmentEntities.Count} EE");
	}
}
