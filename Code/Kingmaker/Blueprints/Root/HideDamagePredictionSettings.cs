using System;
using Kingmaker.Settings;
using Kingmaker.Utility.Attributes;
using UnityEngine;

namespace Kingmaker.Blueprints.Root;

[Serializable]
public class HideDamagePredictionSettings
{
	[Tooltip("While a target carries this buff, the predicted damage on it is shown as ???")]
	public BlueprintBuffReference Buff;

	public bool HasDifficultyRequirements;

	[ShowIf("HasDifficultyRequirements")]
	[Tooltip("Hide only on difficulties lower than or equal to MinDifficulty")]
	public bool InvertDifficultyRequirements;

	[ShowIf("HasDifficultyRequirements")]
	[Tooltip("Hide only on difficulties higher than or equal to this one")]
	public GameDifficultyOption MinDifficulty;

	public bool IsAllowedByDifficulty()
	{
		if (!HasDifficultyRequirements)
		{
			return true;
		}
		int num = SettingsController.Instance.DifficultyPresetsController.CurrentDifficultyCompareTo(MinDifficulty);
		if (!InvertDifficultyRequirements)
		{
			return num >= 0;
		}
		return num <= 0;
	}
}
