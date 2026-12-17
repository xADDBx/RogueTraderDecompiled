using System;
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
	private const string LogTag = "UnclotheUnit";

	[SerializeReference]
	public AbstractUnitEvaluator Unit;

	public bool ClotheON;

	protected override void OnRun(CutscenePlayerData player, bool skipping)
	{
		if (TryGetUnit(out var unit, out var avatar))
		{
			if (ClotheON)
			{
				UnitUnclotheUtility.Clothe(unit, avatar, "UnclotheUnit");
			}
			else
			{
				UnitUnclotheUtility.Unclothe(unit, avatar, "UnclotheUnit");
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
			UnitUnclotheUtility.Clothe(unit, avatar, "UnclotheUnit");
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
		return UnitUnclotheUtility.TryGetUnclotheAvatar(unit, "UnclotheUnit", out avatar);
	}
}
