using System;
using Kingmaker.Localization;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.Utility.GameConst;
using Owlcat.Runtime.Core.Utility.EditorAttributes;

namespace Kingmaker.Blueprints.Root.Strings;

[Serializable]
public class UICombatTexts
{
	public LocalizedString CombatLogShowHide;

	public LocalizedString CombatLogEventsFilter;

	public LocalizedString CombatLogDialogueFilter;

	public LocalizedString CombatLogCombatFilter;

	public LocalizedString AttackOfOpportunity;

	public LocalizedString ThrowSave;

	public LocalizedString Avoid;

	public LocalizedString Morale;

	public LocalizedString Miss;

	public LocalizedString Parried;

	public LocalizedString Dodge;

	public LocalizedString Cover;

	[InfoBox("Floating combat text over a character who has just redirected an incoming attack into somebody else. A short word that has to read at a glance.")]
	public LocalizedString Redirected;

	public LocalizedString HPUninjured;

	public LocalizedString HPBarelyInjured;

	public LocalizedString HPInjured;

	public LocalizedString HPBadlyInjured;

	public LocalizedString HPNearDeath;

	public LocalizedString HPDead;

	public LocalizedString CultAmbush;

	public string GetAvoidText(AttackResult result)
	{
		return result switch
		{
			AttackResult.Parried => Parried, 
			AttackResult.Dodge => Dodge, 
			AttackResult.CoverHit => Cover, 
			AttackResult.Miss => Miss, 
			AttackResult.Redirected => Redirected, 
			_ => Avoid, 
		};
	}

	public LocalizedString GetHPText(float hp)
	{
		if (hp >= UIConsts.HPUninjured)
		{
			return UIStrings.Instance.CombatTexts.HPUninjured;
		}
		if (hp >= UIConsts.HPBarelyInjured)
		{
			return UIStrings.Instance.CombatTexts.HPBarelyInjured;
		}
		if (hp >= UIConsts.HPInjured)
		{
			return UIStrings.Instance.CombatTexts.HPInjured;
		}
		if (hp >= UIConsts.HPBadlyInjured)
		{
			return UIStrings.Instance.CombatTexts.HPBadlyInjured;
		}
		if (hp >= UIConsts.HPNearDeath)
		{
			return UIStrings.Instance.CombatTexts.HPNearDeath;
		}
		return UIStrings.Instance.CombatTexts.HPDead;
	}

	public string GetTbmCombatText(string text, int roll, int dc)
	{
		if (roll <= 0)
		{
			return text;
		}
		return $"{text}   ({roll} vs {dc})";
	}
}
