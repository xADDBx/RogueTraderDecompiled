using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Blueprints.Root.Strings.GameLog;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats.Base;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.AttackRedirection;
using Kingmaker.RuleSystem.Rules.Block;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.RuleSystem.Rules.Interfaces;
using Kingmaker.RuleSystem.Rules.Modifiers;
using Kingmaker.Settings;
using Kingmaker.UI.Common;
using Kingmaker.UI.Models.Log.Events;
using Kingmaker.UI.Models.Log.GameLogCntxt;
using Kingmaker.UI.MVVM.VM.Tooltip.Bricks.CombatLog;
using Kingmaker.UI.MVVM.VM.Tooltip.Templates;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Damage;
using Kingmaker.Utility.StatefulRandom;
using Owlcat.Runtime.UI.Tooltips;
using UnityEngine;

namespace Kingmaker.UI.Models.Log.CombatLog_ThreadSystem.LogThreads.Combat;

public class PerformAttackLogThread : LogThreadBase, IGameLogEventHandler<GameLogEventAttack>
{
	public void HandleEvent(GameLogEventAttack evt)
	{
		RulePerformAttack rule = evt.Rule;
		if (rule.Ability != null && rule.Ability.Blueprint.AbilityTag == AbilityTag.ThrowingGrenade)
		{
			return;
		}
		if (evt.TargetDamageList != null)
		{
			foreach (GameLogRuleEvent<RuleDealDamage> targetDamage in evt.TargetDamageList)
			{
				AddMessage(CreateMessage(evt, targetDamage.Rule));
			}
			return;
		}
		if (!rule.DisableWeaponAttackDamage)
		{
			AddMessage(CreateMessage(evt));
		}
	}

	public static CombatLogMessage CreateMessage(GameLogEventAttack evt, RuleDealDamage overrideDealDamage = null)
	{
		RulePerformAttack rule = evt.Rule;
		RuleDealDamage ruleDealDamage = overrideDealDamage ?? evt.Rule.ResultDamageRule;
		GameLogContext.SourceEntity = (GameLogContext.Property<IMechanicEntity>)(IMechanicEntity)rule.ConcreteInitiator;
		GameLogContext.TargetEntity = (GameLogContext.Property<IMechanicEntity>)(IMechanicEntity)rule.ConcreteTarget;
		GameLogContext.HitD100 = (GameLogContext.Property<IRuleRollD100>)(IRuleRollD100)rule.RollPerformAttackRule.ResultChanceRule;
		GameLogContext.DodgeD100 = (GameLogContext.Property<IRuleRollD100>)(IRuleRollD100)(rule.ResultDodgeRule?.ResultChanceRule);
		GameLogContext.ParryD100 = (GameLogContext.Property<IRuleRollD100>)(IRuleRollD100)(rule.ResultParryRule?.RollChanceRule);
		GameLogContext.BlockD100 = (GameLogContext.Property<IRuleRollD100>)(IRuleRollD100)(rule.ResultBlockRule?.RollChanceRule);
		RuleRollD100 ruleRollD = rule.RollPerformAttackRule.ResultRighteousFuryD100;
		if (ruleRollD == null && evt.Attacker != null)
		{
			using (ContextData<DisableStatefulRandomContext>.Request())
			{
				ruleRollD = new RuleRollD100(evt.Attacker);
				Rulebook.Trigger(ruleRollD);
			}
		}
		GameLogContext.RfD100 = (GameLogContext.Property<IRuleRollD100>)(IRuleRollD100)ruleRollD;
		GameLogContext.CoverHitD100 = (GameLogContext.Property<IRuleRollD100>)(IRuleRollD100)(rule.RollPerformAttackRule.ResultRollCoverHitRule?.ResultD100);
		GameLogContext.HitChance = rule.RollPerformAttackRule.HitChanceRule.ResultHitChance;
		GameLogContext.DodgeChance = rule.RollPerformAttackRule.ResultDodgeRule?.ChancesRule.Result ?? 0;
		GameLogContext.ParryChance = rule.RollPerformAttackRule.ResultParryRule?.ChancesRule.Result ?? 0;
		GameLogContext.BlockChance = rule.ResultBlockRule?.ChancesRule.Result ?? 0;
		GameLogContext.RedirectChance = rule.ResultAttackRedirectionRule?.ChancesRule.Result ?? 0;
		GameLogContext.RfChance = ((rule.RollPerformAttackRule.HitChanceRule.ResultRighteousFuryChance > 0) ? rule.RollPerformAttackRule.HitChanceRule.ResultRighteousFuryChance : rule.RollPerformAttackRule.HitChanceRule.RighteousFuryChanceRule.RawResult);
		GameLogContext.CoverHitChance = rule.RollPerformAttackRule.ResultRollCoverHitRule?.HitChanceRule.ResultChance ?? 0;
		GameLogContext.TargetSuperiorityPenalty = rule.RollPerformAttackRule.HitChanceRule.ResultTargetSuperiorityPenalty * 2;
		GameLogContext.PreMitigationDamage = ruleDealDamage?.ResultWithoutReduction ?? 0;
		GameLogContext.Absorption = ruleDealDamage?.Damage.AbsorptionPercentsWithoutPenetration ?? 0;
		GameLogContext.Deflection = ruleDealDamage?.Damage.DeflectionValue ?? 0;
		GameLogContext.Penetration = ruleDealDamage?.Damage.Penetration.Value ?? 0;
		GameLogContext.AbsorptionWithPenetration = ruleDealDamage?.Damage.AbsorptionPercentsWithPenetration ?? 0;
		GameLogContext.ResultDamage = ruleDealDamage?.Result ?? rule.ResultDamageValue;
		if (ruleDealDamage != null)
		{
			GameLogContext.DamageType = UIUtilityTexts.GetTextByKey(ruleDealDamage.Damage.Type);
		}
		GameLogContext.AttackNumber = rule.BurstIndex + 1;
		GameLogContext.TotalHitChance = Mathf.RoundToInt(UIUtility.GetTotalHitChance(GameLogContext.HitChance.Value, GameLogContext.DodgeChance.Value, GameLogContext.ParryChance.Value, GameLogContext.CoverHitChance.Value, GameLogContext.BlockChance.Value, GameLogContext.RedirectChance.Value));
		GameLogContext.Text = null;
		GameLogContext.Tooltip = null;
		GameLogContext.Description = null;
		if (evt.IsRicochetTrigger)
		{
			GameLogContext.Description = LogThreadBase.Strings.TooltipBrickStrings.TriggersRicochet.Text;
		}
		else if (evt.IsOverpenetrationTrigger)
		{
			GameLogContext.Description = LogThreadBase.Strings.TooltipBrickStrings.TriggersOverpenetration.Text;
		}
		if ((rule.RollPerformAttackRule?.ResultParryRule?.Result).GetValueOrDefault())
		{
			GameLogContext.TargetEntity = (GameLogContext.Property<IMechanicEntity>)(IMechanicEntity)rule.RollPerformAttackRule.ActualParryUnit;
		}
		CombatLogMessage combatLogMessage = GetMessage(evt, overrideDealDamage).CreateCombatLogMessage(null, null, isPerformAttackMessage: true, (rule.RollPerformAttackRule?.ResultParryRule?.Result).GetValueOrDefault() ? rule.RollPerformAttackRule.ActualParryUnit : rule.ConcreteTarget);
		if (combatLogMessage?.Tooltip is TooltipTemplateCombatLogMessage tooltipTemplateCombatLogMessage)
		{
			tooltipTemplateCombatLogMessage.ExtraTooltipBricks = CollectExtraBricks(evt, overrideDealDamage).ToArray();
			tooltipTemplateCombatLogMessage.ExtraInfoBricks = CollectExtraBricks(evt, overrideDealDamage, isInfotip: true).ToArray();
		}
		_ = (int)GameLogContext.AttacksCount;
		int shotNumber = ((GameLogContext.AttacksCount.Value > 1) ? GameLogContext.AttackNumber.Value : 0);
		if (combatLogMessage != null)
		{
			combatLogMessage.SetShotNumber(shotNumber);
			return combatLogMessage;
		}
		return combatLogMessage;
	}

	private static IEnumerable<ITooltipBrick> CollectExtraBricks(GameLogEventAttack evt, RuleDealDamage overrideDealDamage = null, bool isInfotip = false)
	{
		RulePerformAttack rule = evt.Rule;
		RuleDealDamage resultDamage = overrideDealDamage ?? evt.Rule.ResultDamageRule;
		TooltipBrickStrings s = LogThreadBase.Strings.TooltipBrickStrings;
		bool isDodge = GameLogContext.DodgeD100.Value != null && rule.ResultDodgeRule != null;
		bool isGrenade = rule.Ability.Blueprint.AbilityTag == AbilityTag.ThrowingGrenade;
		int value = GameLogContext.TotalHitChance.Value;
		yield return new TooltipBrickTextSignatureValue(s.HitChance.Text, s.HitChanceSignature.Text, "<b>" + value + "%</b>");
		if (GameLogContext.HitD100.Value != null)
		{
			int sufficientValue = rule.RollPerformAttackRule.ResultChanceRule.RerollChance ?? GameLogContext.HitChance.Value;
			int value2 = ((rule.RollPerformAttackRule.ResultChanceRule.RollHistory.Count > 1) ? rule.RollPerformAttackRule.ResultChanceRule.RollHistory.LastOrDefault() : GameLogContext.HitD100.Value.Result);
			yield return new TooltipBrickChance(s.HitRoll.Text, sufficientValue, value2, 2, isResultValue: false, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
			if (isInfotip)
			{
				RuleCalculateHitChances hitChanceRule = rule.RollPerformAttackRule.HitChanceRule;
				if (hitChanceRule.IsAutoHit && rule.InitiatorUnit != null)
				{
					List<FeatureCountableFlag.BuffList.Element> list = evt.GetAutoHitAssociatedBuffs().ToList();
					FillReasonFromModifier(list, hitChanceRule.AutoHitModifier);
					yield return new TooltipBrickTriggeredAuto(s.AutoHit.Text, list, isSuccess: true);
				}
				else if (hitChanceRule.IsAutoMiss && rule.InitiatorUnit != null)
				{
					yield return new TooltipBrickTriggeredAuto(s.AutoMiss.Text, evt.GetAutoMissAssociatedBuffs(), isSuccess: false);
				}
				else if (hitChanceRule.IsMelee)
				{
					yield return new TooltipBrickTriggeredAuto(s.AutoHit.Text, null, isSuccess: true);
					yield return new TooltipBrickTextValue(s.AutoHitMelee.Text, null, 2);
				}
				else if (!rule.Ability.IsBurstAttack && rule.Target is DestructibleEntity)
				{
					yield return new TooltipBrickTriggeredAuto(s.AutoHit.Text, null, isSuccess: true);
					yield return new TooltipBrickTextValue(s.AutoHitDestructible.Text, null, 2);
				}
				else if (hitChanceRule.IsScatter)
				{
					yield return new TooltipBrickTriggeredAuto(s.AutoHit.Text, null, isSuccess: true);
					yield return new TooltipBrickTextValue(s.AutoHitScatter.Text, null, 2);
				}
				else
				{
					if (rule.RollPerformAttackRule.ResultChanceRule.RollHistory.Count > 1)
					{
						IEnumerable<ITooltipBrick> enumerable = LogThreadBase.ShowReroll(rule.RollPerformAttackRule.ResultChanceRule, GameLogContext.HitChance.Value, isTargetHitIcon: true);
						foreach (ITooltipBrick item in enumerable)
						{
							yield return item;
						}
					}
					if (hitChanceRule.ResultBallisticSkill > 0)
					{
						yield return new TooltipBrickTextValue(s.BaseModifier.Text, "30%", 2);
						yield return new TooltipBrickTextValue(LocalizedTexts.Instance.Stats.GetText(StatType.WarhammerBallisticSkill), "+" + hitChanceRule.InitiatorBallisticSkill + "%", 2);
						if (hitChanceRule.BallisticSkillPenalty != 0)
						{
							yield return new TooltipBrickTextValue(s.BallisticSkillPenalty.Text, "-" + hitChanceRule.BallisticSkillPenalty + "%", 2);
						}
					}
					if (hitChanceRule.DistanceFactor < 1f)
					{
						yield return new TooltipBrickTextValue(s.DistanceFactor.Text, "×" + hitChanceRule.DistanceFactor.ToString(CultureInfo.InvariantCulture) + " (" + hitChanceRule.DistanceFactor * 100f + "%)", 2);
					}
					IEnumerable<ITooltipBrick> enumerable2 = LogThreadBase.CreateBrickModifiers(hitChanceRule.AllModifiersList, valueIsPercent: true, null, 2);
					foreach (ITooltipBrick item2 in enumerable2)
					{
						yield return item2;
					}
					if (hitChanceRule.OverpenetrationModifier < 1f)
					{
						yield return new TooltipBrickTextValue(evt.IsRicochetTrigger ? s.RicochetModifier.Text : s.OverpenetrationModifier.Text, "×" + hitChanceRule.OverpenetrationModifier.ToString(CultureInfo.InvariantCulture), 2);
					}
					yield return LogThreadBase.MinMaxChanceBorder(hitChanceRule.RawResult, hitChanceRule.HitChanceBorderRule.Result);
				}
				foreach (ITooltipBrick item3 in CreateHitChanceBorderBricks(hitChanceRule))
				{
					yield return item3;
				}
			}
		}
		RuleCalculateCoverHitChance coverHitChanceRule = rule.RollPerformAttackRule.ResultRollCoverHitRule?.HitChanceRule;
		if (GameLogContext.CoverHitD100.Value != null)
		{
			if (coverHitChanceRule != null && coverHitChanceRule.BaseChance > 0)
			{
				yield return new TooltipBrickChance(s.CoverHit.Text, GameLogContext.CoverHitChance.Value, GameLogContext.CoverHitD100.Value.Result, 2, isResultValue: false, null, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
				if (isInfotip)
				{
					if (coverHitChanceRule.IsAutoMiss)
					{
						yield return GetBrickTriggeredAutoFromFlagModifiers(coverHitChanceRule.AutoMissFlagModifiers, s.AutoMiss, isSuccess: false);
					}
					else if (coverHitChanceRule.IsAutoHit)
					{
						yield return GetBrickTriggeredAutoFromFlagModifiers(coverHitChanceRule.AutoHitFlagModifiers, s.AutoHit, isSuccess: true);
					}
				}
			}
		}
		RuleRollAttackRedirection redirectRule = rule.ResultAttackRedirectionRule;
		if (redirectRule?.RollChanceRule != null)
		{
			RuleCalculateAttackRedirectionChance redirectChancesRule = redirectRule.ChancesRule;
			int sufficientValue2 = redirectRule.RollChanceRule.RerollChance ?? GameLogContext.RedirectChance.Value;
			int value3 = ((redirectRule.RollChanceRule.RollHistory.Count > 1) ? redirectRule.RollChanceRule.RollHistory.LastOrDefault() : redirectRule.RollChanceRule.Result);
			yield return new TooltipBrickChance(UIStrings.Instance.RedirectStrings.Redirect, sufficientValue2, value3, 2, isResultValue: false, null, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
			if (isInfotip)
			{
				if (redirectRule.RollChanceRule.RollHistory.Count > 1)
				{
					IEnumerable<ITooltipBrick> enumerable3 = LogThreadBase.ShowReroll(redirectRule.RollChanceRule, GameLogContext.RedirectChance.Value, isTargetHitIcon: false, isProtectionIcon: true);
					foreach (ITooltipBrick item4 in enumerable3)
					{
						yield return item4;
					}
				}
				IEnumerable<ITooltipBrick> enumerable4 = LogThreadBase.CreateBrickModifiers(redirectChancesRule.RedirectionValueModifiers.List, valueIsPercent: true, null, 2);
				foreach (ITooltipBrick item5 in enumerable4)
				{
					yield return item5;
				}
				yield return LogThreadBase.MinMaxChanceBorder(redirectChancesRule.RawResult, 100);
			}
		}
		bool isDodgeSuccess = false;
		if (isDodge)
		{
			int sufficientValue3 = rule.ResultDodgeRule.ResultChanceRule.RerollChance ?? GameLogContext.DodgeChance.Value;
			int value4 = ((rule.ResultDodgeRule.ResultChanceRule.RollHistory.Count > 1) ? rule.ResultDodgeRule.ResultChanceRule.RollHistory.LastOrDefault() : GameLogContext.DodgeD100.Value.Result);
			yield return new TooltipBrickChance(s.Dodge.Text, sufficientValue3, value4, 2, isResultValue: false, null, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
			if (rule.ResultDodgeRule.ChancesRule.IsAutoDodge && rule.TargetUnit != null)
			{
				List<FeatureCountableFlag.BuffList.Element> list2 = evt.GetAutoDodgeAssociatedBuffs().ToList();
				FillReasonFromModifier(list2, rule.ResultDodgeRule.ChancesRule.AutoDodgeModifiers);
				yield return new TooltipBrickTriggeredAuto(s.AutoDodge.Text, list2, isSuccess: true);
			}
			else if (rule.ResultDodgeRule.ChancesRule.IsNeverDodge)
			{
				List<FeatureCountableFlag.BuffList.Element> list3 = evt.GetAutoHitAssociatedBuffs().ToList();
				FillReasonFromModifier(list3, rule.ResultDodgeRule.ChancesRule.NeverDodgeModifiers);
				yield return new TooltipBrickTriggeredAuto(s.AutoHit.Text, list3, isSuccess: false);
			}
			else
			{
				isDodgeSuccess = rule.ResultDodgeRule.Result;
				if (isInfotip)
				{
					if (rule.ResultDodgeRule.ResultChanceRule.RollHistory.Count > 1)
					{
						IEnumerable<ITooltipBrick> enumerable5 = LogThreadBase.ShowReroll(rule.ResultDodgeRule.ResultChanceRule, GameLogContext.DodgeChance.Value, isTargetHitIcon: false, isProtectionIcon: true);
						foreach (ITooltipBrick item6 in enumerable5)
						{
							yield return item6;
						}
					}
					yield return new TooltipBrickTextValue(s.BaseModifier.Text, rule.ResultDodgeRule.ChancesRule.BaseValue + "%", 2);
					IEnumerable<ITooltipBrick> enumerable6 = CreateDogeBrickModifiers(rule.ResultDodgeRule.ChancesRule.AllModifiersList, rule.ResultDodgeRule.ChancesRule.WeaponDodgePenetrationModifiers, valueIsPercent: true, null, 2);
					foreach (ITooltipBrick item7 in enumerable6)
					{
						yield return item7;
					}
					foreach (ITooltipBrick item8 in CreateMultiplierBricks(rule.ResultDodgeRule.ChancesRule.DodgePercentMultiplierModifier.List, isPercentMultiplier: true))
					{
						yield return item8;
					}
					yield return LogThreadBase.MinMaxChanceBorder(rule.ResultDodgeRule.ChancesRule.RawResult, BlueprintRoot.Instance.WarhammerRoot.CombatRoot.HitChanceOverkillBorder);
				}
			}
		}
		bool isParrySuccess = false;
		if (GameLogContext.ParryD100.Value != null && rule.ResultParryRule != null)
		{
			int sufficientValue4 = rule.ResultParryRule.RollChanceRule.RerollChance ?? GameLogContext.ParryChance.Value;
			int value5 = ((rule.ResultParryRule.RollChanceRule.RollHistory.Count > 1) ? rule.ResultParryRule.RollChanceRule.RollHistory.LastOrDefault() : GameLogContext.ParryD100.Value.Result);
			UnitEntity defender = rule.ResultParryRule.Defender;
			yield return new TooltipBrickChance((defender != rule.ConcreteTarget) ? (s.Parry.Text + " (" + defender.CharacterName + ")") : s.Parry.Text, sufficientValue4, value5, 2, isResultValue: false, null, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
			if (rule.ResultParryRule.ChancesRule.IsAutoParry && rule.TargetUnit != null)
			{
				List<FeatureCountableFlag.BuffList.Element> list4 = evt.GetAutoBlockAssociatedBuffs().ToList();
				FillReasonFromModifier(list4, rule.ResultParryRule.ChancesRule.AutoParryModifier);
				yield return new TooltipBrickTriggeredAuto(s.AutoParry.Text, list4, isSuccess: true);
			}
			else if (rule.ResultParryRule.ChancesRule.IsAutoHit)
			{
				List<FeatureCountableFlag.BuffList.Element> list5 = evt.GetAutoHitAssociatedBuffs().ToList();
				FillReasonFromModifier(list5, rule.ResultParryRule.ChancesRule.NeverParryModifier);
				yield return new TooltipBrickTriggeredAuto(GameLogStrings.Instance.TooltipBrickStrings.AutoHit.Text, list5, isSuccess: false);
			}
			else
			{
				isParrySuccess = rule.ResultParryRule.Result;
				if (isInfotip)
				{
					if (rule.ResultParryRule.RollChanceRule.RollHistory.Count > 1)
					{
						IEnumerable<ITooltipBrick> enumerable7 = LogThreadBase.ShowReroll(rule.ResultParryRule.RollChanceRule, GameLogContext.ParryChance.Value, isTargetHitIcon: false, isProtectionIcon: true);
						foreach (ITooltipBrick item9 in enumerable7)
						{
							yield return item9;
						}
					}
					yield return new TooltipBrickTextValue(s.DefenderWeaponSkill.Text, rule.ResultParryRule.ChancesRule.DefenderSkill + "%", 2);
					yield return new TooltipBrickTextValue(s.AttackerWeaponSkill.Text, "-" + rule.ResultParryRule.ChancesRule.AttackerWeaponSkill + "%", 2);
					if (rule.RollPerformAttackRule.HitChanceRule.ResultSuperiorityNumber > 0)
					{
						yield return new TooltipBrickTextValue(s.Superiority.Text, "-" + rule.RollPerformAttackRule.HitChanceRule.ResultSuperiorityNumber + "x" + 10, 2);
					}
					yield return new TooltipBrickTextValue(s.BaseMultiplier.Text, "+" + 20.ToString(CultureInfo.InvariantCulture) + "%", 2);
					IEnumerable<ITooltipBrick> enumerable8 = LogThreadBase.CreateBrickModifiers(rule.ResultParryRule.ChancesRule.AllModifiersList, valueIsPercent: true, null, 2);
					foreach (ITooltipBrick item10 in enumerable8)
					{
						yield return item10;
					}
					foreach (ITooltipBrick item11 in CreateMultiplierBricks(rule.ResultParryRule.ChancesRule.ParryPercentMultiplierModifier.List, isPercentMultiplier: true))
					{
						yield return item11;
					}
					foreach (ITooltipBrick item12 in CreateMultiplierBricks(rule.ResultParryRule.ChancesRule.ParryValueMultipliers.List, isPercentMultiplier: false))
					{
						yield return item12;
					}
					yield return LogThreadBase.MinMaxChanceBorder(rule.ResultParryRule.ChancesRule.RawResult, BlueprintRoot.Instance.WarhammerRoot.CombatRoot.HitChanceOverkillBorder);
				}
			}
		}
		bool isBlockSuccess = false;
		if (GameLogContext.BlockD100.Value != null && rule.ResultBlockRule != null)
		{
			isBlockSuccess = rule.ResultBlockRule.Result;
			int sufficientValue5 = rule.ResultBlockRule.RollChanceRule.RerollChance ?? GameLogContext.BlockChance.Value;
			int value6 = ((rule.ResultBlockRule.RollChanceRule.RollHistory.Count > 1) ? rule.ResultBlockRule.RollChanceRule.RollHistory.LastOrDefault() : GameLogContext.BlockD100.Value.Result);
			yield return new TooltipBrickChance(UIStrings.Instance.BlockStrings.Block, sufficientValue5, value6, 2, isResultValue: false, null, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
			if (rule.ResultBlockRule.ChancesRule.IsAutoBlock && rule.TargetUnit != null)
			{
				List<FeatureCountableFlag.BuffList.Element> list6 = evt.GetAutoBlockAssociatedBuffs().ToList();
				FillReasonFromModifier(list6, rule.ResultBlockRule.ChancesRule.AutoBlockModifier);
				yield return new TooltipBrickTriggeredAuto(UIStrings.Instance.BlockStrings.AutoBlock, list6, isSuccess: true);
			}
			else if (rule.ResultBlockRule.ChancesRule.IsAutoHit)
			{
				List<FeatureCountableFlag.BuffList.Element> list7 = evt.GetAutoHitAssociatedBuffs().ToList();
				FillReasonFromModifier(list7, rule.ResultBlockRule.ChancesRule.NeverBlockModifier);
				yield return new TooltipBrickTriggeredAuto(GameLogStrings.Instance.TooltipBrickStrings.AutoHit.Text, list7, isSuccess: false);
			}
			else if (isInfotip)
			{
				if (rule.ResultBlockRule.RollChanceRule.RollHistory.Count > 1)
				{
					IEnumerable<ITooltipBrick> enumerable9 = LogThreadBase.ShowReroll(rule.ResultBlockRule.RollChanceRule, GameLogContext.BlockChance.Value, isTargetHitIcon: false, isProtectionIcon: true);
					foreach (ITooltipBrick item13 in enumerable9)
					{
						yield return item13;
					}
				}
				yield return new TooltipBrickTextValue(UIStrings.Instance.BlockStrings.BaseBlock, UIUtilityTexts.GetPercentString(0f), 2);
				if (rule.ResultBlockRule.ChancesRule.ShieldBlockChance > 0)
				{
					int shieldBlockChance = rule.ResultBlockRule.ChancesRule.ShieldBlockChance;
					yield return new TooltipBrickTextValue(UIStrings.Instance.BlockStrings.BaseBlockChance, "+" + UIUtilityTexts.GetPercentString(shieldBlockChance), 2);
				}
				IEnumerable<ITooltipBrick> enumerable10 = LogThreadBase.CreateBrickModifiers(rule.ResultBlockRule.ChancesRule.AllModifiersList, valueIsPercent: true, null, 2);
				foreach (ITooltipBrick item14 in enumerable10)
				{
					yield return item14;
				}
				foreach (ITooltipBrick item15 in CreateMultiplierBricks(rule.ResultBlockRule.ChancesRule.BlockValueMultipliers.List, isPercentMultiplier: false))
				{
					yield return item15;
				}
				yield return LogThreadBase.MinMaxChanceBorder(rule.ResultBlockRule.ChancesRule.RawResult, BlueprintRoot.Instance.WarhammerRoot.CombatRoot.HitChanceOverkillBorder);
			}
		}
		if (resultDamage != null && !resultDamage.Damage.CalculatedValue.HasValue)
		{
			bool autoCrit = rule.RollPerformAttackRule.HitChanceRule.AutoCritModifier.Value && !rule.RollPerformAttackRule.HitChanceRule.NeverCritMofifier.Value;
			bool autoCritFail = !rule.RollPerformAttackRule.HitChanceRule.AutoCritModifier.Value && rule.RollPerformAttackRule.HitChanceRule.NeverCritMofifier.Value;
			int criticalNestedLevel = 1;
			yield return new TooltipBrickChance(s.CriticalHit.Text, Math.Clamp(autoCrit ? 100 : ((!autoCritFail) ? GameLogContext.RfChance.Value : 0), 0, 100), Math.Clamp(GameLogContext.RfD100.Value.Result, 0, 100), criticalNestedLevel, isResultValue: false, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: false, isBeigeBackground: true);
			if (isInfotip)
			{
				if (autoCrit)
				{
					List<FeatureCountableFlag.BuffList.Element> list8 = new List<FeatureCountableFlag.BuffList.Element>();
					FillReasonFromModifier(list8, rule.RollPerformAttackRule.HitChanceRule.AutoCritModifier);
					yield return new TooltipBrickTriggeredAuto(s.AutoCrit.Text, list8, isSuccess: true);
				}
				else if (autoCritFail)
				{
					List<FeatureCountableFlag.BuffList.Element> list9 = new List<FeatureCountableFlag.BuffList.Element>();
					FillReasonFromModifier(list9, rule.RollPerformAttackRule.HitChanceRule.NeverCritMofifier);
					yield return new TooltipBrickTriggeredAuto(s.AutoCritFail.Text, list9, isSuccess: false);
				}
				else if (rule.RollPerformAttackRule.HitChanceRule.IsMelee)
				{
					IEnumerable<ITooltipBrick> enumerable11 = CreateMeleeCritHitModifiers(evt.InitiatorWeaponSkillModifierValues, evt.TargetWeaponSkillModifierValues, rule.RollPerformAttackRule.HitChanceRule, criticalNestedLevel + 1);
					foreach (ITooltipBrick item16 in enumerable11)
					{
						yield return item16;
					}
				}
				else
				{
					IEnumerable<ITooltipBrick> enumerable12 = LogThreadBase.CreateBrickModifiers(rule.RollPerformAttackRule.HitChanceRule.RighteousFuryChanceRule.AllModifiersList, valueIsPercent: true, null, criticalNestedLevel, isResultValue: false, isFirstWithoutPlus: true);
					foreach (ITooltipBrick item17 in enumerable12)
					{
						yield return item17;
					}
					yield return LogThreadBase.MinMaxChanceBorder(rule.RollPerformAttackRule.HitChanceRule.RighteousFuryChanceRule.RawResult, 100, criticalNestedLevel);
				}
			}
		}
		int? assassinLethality = evt.AssassinLethality;
		if (assassinLethality.HasValue && assassinLethality.GetValueOrDefault() > 0)
		{
			yield return new TooltipBrickIconTextValue("<b>" + s.AssassinLethality.Text + "</b>", "<b>" + assassinLethality.Value + "</b>", 1, isResultValue: false, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: false, isBeigeBackground: true);
		}
		if (resultDamage != null)
		{
			DamageValue result = resultDamage.ResultValue;
			DamageData damage = resultDamage.Damage;
			yield return new TooltipBrickDamageRange(s.Damage.Text, result.FinalValue, damage.MinValue, damage.MaxValue, 1, isResultValue: false, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: false, isBeigeBackground: false, isRedBackground: true);
			yield return new TooltipBrickDamageRange(s.BaseDamage.Text, damage.BaseRolledValue, damage.MinValueBaseWithMinModifiers, damage.MaxValueBaseWithMaxModifiers, 2, isResultValue: true, "=" + damage.BaseRolledValue, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
			IEnumerable<ITooltipBrick> minMaxModifiers = LogThreadBase.GetDamageModifiers(resultDamage.Damage, 2, minMax: true, common: false);
			if (isInfotip && minMaxModifiers.Any())
			{
				yield return new TooltipBrickTextValue(s.BaseModifier.Text, damage.MinValueBase + " — " + damage.MaxValueBase, 2, isResultValue: true);
				foreach (ITooltipBrick item18 in minMaxModifiers)
				{
					yield return item18;
				}
			}
			if (!damage.CalculatedValue.HasValue && damage.IsCritical)
			{
				int num = damage.BaseRolledValue + damage.CriticalRolledValue;
				yield return new TooltipBrickIconTextValue(s.CriticalDamageModifier.Text, "<b>+" + damage.CriticalRolledValue + "</b>", 2, isResultValue: true, "=" + num, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
				if (isInfotip)
				{
					IEnumerable<ITooltipBrick> enumerable13 = LogThreadBase.CreateBrickModifiers(damage.CriticalDamageModifiers.AllModifiersList, valueIsPercent: false, null, 2, isResultValue: true);
					foreach (ITooltipBrick item19 in enumerable13)
					{
						yield return item19;
					}
				}
			}
			int criticalNestedLevel = damage.InitialRolledValue + damage.CriticalRolledValue;
			IEnumerable<ITooltipBrick> initialDamageModifiers = LogThreadBase.GetDamageModifiers(resultDamage.Damage, 2, minMax: false, common: true);
			if (initialDamageModifiers.Any())
			{
				int num2 = damage.InitialRolledValue - damage.BaseRolledValue;
				yield return new TooltipBrickIconTextValue(s.AdditionalDamage.Text, "<b>" + UIUtility.AddSign(num2) + "</b>", 2, isResultValue: true, "=" + criticalNestedLevel, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
				if (isInfotip)
				{
					foreach (ITooltipBrick item20 in initialDamageModifiers)
					{
						yield return item20;
					}
				}
			}
			if (damage.Overpenetrating && !damage.UnreducedOverpenetrationDamage)
			{
				criticalNestedLevel = Mathf.RoundToInt((float)result.RolledValue * damage.EffectiveOverpenetrationFactor);
				yield return new TooltipBrickIconTextValue(evt.RollPerformAttackRule.IsRicochet ? s.Ricochet.Text : s.Overpenetration.Text, "<b>×" + damage.EffectiveOverpenetrationFactor.ToString(CultureInfo.InvariantCulture) + "</b>", 2, isResultValue: true, "=" + criticalNestedLevel, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
			}
			int resultReflected = resultDamage.RollDamageRule.ResultReflected;
			if (resultReflected > 0)
			{
				criticalNestedLevel = Mathf.Max(0, criticalNestedLevel - resultReflected);
				yield return new TooltipBrickIconTextValue(UIStrings.Instance.CombatLog.Reflected, "<b>-" + resultReflected.ToString(CultureInfo.InvariantCulture) + "</b>", 2, isResultValue: true, "=" + criticalNestedLevel, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
				if (isInfotip)
				{
					IEnumerable<ITooltipBrick> enumerable14 = LogThreadBase.CreateBrickModifiers(resultDamage.RollDamageRule.AllReflectModifiersList, valueIsPercent: false, null, 2, isResultValue: true, isFirstWithoutPlus: true);
					foreach (ITooltipBrick item21 in enumerable14)
					{
						yield return item21;
					}
				}
			}
			if (!resultDamage.RollDamageRule.IgnoreDeflection)
			{
				int deflectionValue = damage.DeflectionValue;
				bool flag = damage.Deflection.AllModifiersList.Any((Modifier m) => m.Value != 0);
				if (deflectionValue != 0 || flag)
				{
					criticalNestedLevel = Mathf.Max(0, criticalNestedLevel - deflectionValue);
					yield return new TooltipBrickIconTextValue(s.DamageDeflection.Text, "<b>" + UIUtility.AddSign(deflectionValue) + "</b>", 2, isResultValue: true, "=" + criticalNestedLevel, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
					if (isInfotip)
					{
						IEnumerable<ITooltipBrick> enumerable15 = LogThreadBase.CreateBrickModifiers(damage.Deflection.AllModifiersList, valueIsPercent: false, null, 2, isResultValue: true, isFirstWithoutPlus: true);
						foreach (ITooltipBrick item22 in enumerable15)
						{
							yield return item22;
						}
						foreach (ITooltipBrick item23 in LogThreadBase.CreateBrickArmorLimits(damage.ArmorStatLimits, isAbsorption: false, 2, damage.DeflectionBaseValue, damage.Deflection.Value))
						{
							yield return item23;
						}
					}
				}
			}
			if (!resultDamage.RollDamageRule.IgnoreArmourAbsorption && (int)GameLogContext.Absorption > 0)
			{
				criticalNestedLevel = (int)((float)criticalNestedLevel * damage.AbsorptionFactorWithPenetration);
				yield return new TooltipBrickIconTextValue(s.EffectiveArmour.Text, "<b>×" + damage.AbsorptionFactorWithPenetration.ToString(CultureInfo.InvariantCulture) + " (" + damage.AbsorptionFactorWithPenetration * 100f + "%)</b>", 2, isResultValue: true, "=" + criticalNestedLevel, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
				if (isInfotip)
				{
					ItemEntityWeapon itemEntityWeapon = ((rule.Ability.Weapon != null) ? rule.Ability.Weapon : evt.AbilityWeaponInfo);
					bool autoCritFail = itemEntityWeapon != null || isGrenade;
					if (autoCritFail)
					{
						yield return new TooltipBrickIconTextValue("<b>" + s.BaseModifier.Text + "</b>", "<b>100%</b>", 3, isResultValue: true, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
						yield return new TooltipBrickIconTextValue("<b>" + s.Armor.Text + "</b>", "<b>-" + GameLogContext.Absorption.ToString() + "%</b>", 3, isResultValue: true, null, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
						IEnumerable<ITooltipBrick> enumerable16 = LogThreadBase.CreateBrickModifiers(damage.Absorption.AllModifiersList, valueIsPercent: true, null, 3, isResultValue: true, isFirstWithoutPlus: true);
						if (enumerable16.Count() > 1)
						{
							foreach (ITooltipBrick item24 in enumerable16)
							{
								yield return item24;
							}
						}
						foreach (ITooltipBrick item25 in LogThreadBase.CreateBrickArmorLimits(damage.ArmorStatLimits, isAbsorption: true, 3, damage.AbsorptionBaseValue, damage.Absorption.Value))
						{
							yield return item25;
						}
					}
					if (autoCritFail || GameLogContext.Penetration.Value != 0)
					{
						yield return new TooltipBrickIconTextValue("<b>" + s.Penetration.Text + "</b>", "<b>+" + GameLogContext.Penetration.ToString() + "%</b>", 3, isResultValue: true, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
						IEnumerable<ITooltipBrick> enumerable17 = LogThreadBase.CreateBrickModifiers(damage.Penetration.AllModifiersList, valueIsPercent: true, null, 3, isResultValue: true, isFirstWithoutPlus: true);
						if (enumerable17.Count() > 1)
						{
							foreach (ITooltipBrick item26 in enumerable17)
							{
								yield return item26;
							}
						}
					}
					if (autoCritFail)
					{
						int num3 = 100 - (int)GameLogContext.Absorption + (int)GameLogContext.Penetration;
						int minValue = 10;
						yield return LogThreadBase.AddMinMaxValue(num3, 3, minValue, isResultValue: true);
					}
				}
			}
		}
		NullifyInformation nullifyInformation = resultDamage?.RollDamageRule.NullifyInformation ?? null;
		if (nullifyInformation != null && nullifyInformation.HasDamageChance)
		{
			yield return LogThreadBase.ShowTooltipBrickDamageNullifier(nullifyInformation, resultDamage.ResultValue.FinalValue);
		}
		else if (resultDamage != null && resultDamage.RollDamageRule.UIMinimumDamageValue > resultDamage.ResultValue.FinalValue)
		{
			yield return new TooltipBrickMinimalAdmissibleDamage(resultDamage.RollDamageRule.UIMinimumDamageValue, resultDamage.RollDamageRule.UIMinimumDamageValue.ToString());
		}
		else if (resultDamage != null && resultDamage.Result > resultDamage.ResultValue.FinalValue && resultDamage.RollDamageRule.UIMinimumDamagePercent > 0)
		{
			yield return new TooltipBrickMinimalAdmissibleDamage(resultDamage.Result, ">" + resultDamage.RollDamageRule.UIMinimumDamagePercent + "%");
		}
		string value7;
		if (nullifyInformation != null && nullifyInformation.HasDamageNullify)
		{
			value7 = GameLogStrings.Instance.TooltipBrickStrings.NullifierResultSuccess.Text;
		}
		else if (isDodgeSuccess && isParrySuccess)
		{
			value7 = LogThreadBase.Strings.AttackResultStrings.AttackResultDodgeParried;
		}
		else if (isBlockSuccess)
		{
			value7 = UIStrings.Instance.BlockStrings.Blocked;
		}
		else
		{
			AttackResult result2 = rule.Result;
			if (rule.ResultIsCoverHit && !(rule.ConcreteTarget is DestructibleEntity))
			{
				result2 = AttackResult.Hit;
			}
			value7 = LogThreadBase.Strings.AttackResultStrings.GetAttackResultText(result2);
		}
		yield return new TooltipBrickIconTextValue(s.Result.Text, value7, 1, isResultValue: false, null, isProtectionIcon: false, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
	}

	private static IEnumerable<ITooltipBrick> CreateHitChanceBorderBricks(RuleCalculateHitChances hitChanceRule)
	{
		TooltipBrickStrings s = LogThreadBase.Strings.TooltipBrickStrings;
		if (!hitChanceRule.HitChanceBorderRule.ValueModifiers.Any || hitChanceRule.IsAutoMiss)
		{
			yield break;
		}
		yield return new TooltipBrickIconTextValue("<b>" + s.HitChanceBorder.Text + "</b>", $"<b>{hitChanceRule.HitChanceBorderRule.Result}%</b>", 2, isResultValue: false, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
		yield return new TooltipBrickTextValue(s.BaseModifier.Text, $"{hitChanceRule.HitChanceBorderRule.BaseValue}%", 2);
		IEnumerable<ITooltipBrick> enumerable = LogThreadBase.CreateBrickModifiers(hitChanceRule.HitChanceBorderRule.ValueModifiers.List, valueIsPercent: true, null, 2);
		foreach (ITooltipBrick item in enumerable)
		{
			yield return item;
		}
	}

	private static TooltipBrickTriggeredAuto GetBrickTriggeredAutoFromFlagModifiers(FlagModifiersManager flagModifiers, LocalizedString locString, bool isSuccess)
	{
		List<FeatureCountableFlag.BuffList.Element> list = new List<FeatureCountableFlag.BuffList.Element>();
		FillReasonFromModifier(list, flagModifiers);
		return new TooltipBrickTriggeredAuto(locString.Text, list, isSuccess);
	}

	private static void FillReasonFromModifier(List<FeatureCountableFlag.BuffList.Element> reason, FlagModifiersManager affectingModifier)
	{
		if (!affectingModifier.Value)
		{
			return;
		}
		foreach (Modifier item in affectingModifier.List)
		{
			if (item.Fact != null)
			{
				reason.Add(new FeatureCountableFlag.BuffList.Element(item.Fact));
			}
			else if (item.Item != null)
			{
				reason.Add(new FeatureCountableFlag.BuffList.Element(item.Item));
			}
		}
	}

	private static IEnumerable<ITooltipBrick> CreateMeleeCritHitModifiers(GameLogEventAttack.WeaponSkillModifierValues initiator, GameLogEventAttack.WeaponSkillModifierValues target, RuleCalculateHitChances rule, int nestedLevel)
	{
		bool isFirstOccurrence = true;
		foreach (Modifier modifier in rule.RighteousFuryChanceRule.AllModifiersList)
		{
			if (modifier.Stat == StatType.WarhammerWeaponSkill)
			{
				string name = "<b>" + LogThreadBase.Strings.TooltipBrickStrings.AttackerWeaponSkill.Text + "</b>";
				int resultValue = initiator.ResultValue;
				yield return new TooltipBrickIconTextValue(name, "<b>" + resultValue + "%</b>", nestedLevel, isResultValue: false, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
				bool needPlus = false;
				string item;
				foreach (Tuple<string, int> modifier2 in initiator.GetModifiers())
				{
					modifier2.Deconstruct(out item, out resultValue);
					string text = item;
					int num = resultValue;
					string value = ((num <= 0) ? "-" : (needPlus ? "+" : "")) + Mathf.Abs(num).ToString(CultureInfo.InvariantCulture) + "%";
					needPlus = true;
					yield return new TooltipBrickTextValue(text, value, nestedLevel);
				}
				if (rule.ResultWeaponSkillPenalty != 0)
				{
					yield return new TooltipBrickTextValue(LogThreadBase.Strings.TooltipBrickStrings.WeaponSkillPenalty.Text, UIUtility.AddSign(-rule.ResultWeaponSkillPenalty).ToString(CultureInfo.InvariantCulture) + "%", nestedLevel, isResultValue: true);
				}
				yield return new TooltipBrickIconTextValue("<b>" + LogThreadBase.Strings.TooltipBrickStrings.DefenderWeaponSkill.Text + "</b>", "<b>" + UIUtility.AddSign(-target.ResultValue) + "%</b>", nestedLevel, isResultValue: false, null, isProtectionIcon: true, isTargetHitIcon: false, isBorderChanceIcon: false, isGrayBackground: true);
				needPlus = false;
				foreach (Tuple<string, int> modifier3 in target.GetModifiers())
				{
					modifier3.Deconstruct(out item, out resultValue);
					string text2 = item;
					int num2 = resultValue;
					string value2 = ((num2 <= 0) ? "-" : (needPlus ? "+" : "")) + Mathf.Abs(num2).ToString(CultureInfo.InvariantCulture) + "%";
					needPlus = true;
					yield return new TooltipBrickTextValue(text2, value2, nestedLevel);
				}
				if (rule.ResultTargetSuperiorityPenalty != 0)
				{
					yield return new TooltipBrickIconTextValue("<b>" + LogThreadBase.Strings.TooltipBrickStrings.Superiority.Text + "</b>", "<b>" + UIUtility.AddSign(rule.ResultRighteousFurySuperiorityBonus).ToString(CultureInfo.InvariantCulture) + "%</b>", nestedLevel, isResultValue: false, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
				}
			}
			else
			{
				if (isFirstOccurrence)
				{
					int num3 = initiator.ResultValue - target.ResultValue + rule.ResultTargetSuperiorityPenalty;
					int num4 = rule.RighteousFuryChanceRule.RawResult - num3;
					yield return new TooltipBrickIconTextValue("<b>" + LogThreadBase.Strings.TooltipBrickStrings.FeaturesAndEquipmentsModifiers.Text + "</b>", "<b>" + UIUtility.AddSign(num4) + "%</b>", nestedLevel, isResultValue: false, null, isProtectionIcon: false, isTargetHitIcon: true, isBorderChanceIcon: false, isGrayBackground: true);
				}
				yield return LogThreadBase.CreateBrickModifier(modifier, valueIsPercent: true, null, nestedLevel, isResultValue: false, isFirstOccurrence);
				isFirstOccurrence = false;
			}
		}
		yield return LogThreadBase.AddMinMaxValue(rule.RighteousFuryChanceRule.RawResult, nestedLevel);
	}

	public static GameLogMessage GetMessage(GameLogEventAttack evt, RuleDealDamage overrideDealDamage = null)
	{
		RulePerformAttack rule = evt.Rule;
		RuleDealDamage ruleDealDamage = overrideDealDamage ?? evt.Rule.ResultDamageRule;
		bool isScatter = rule.Ability.IsScatter;
		bool resultIsRighteousFury = rule.RollPerformAttackRule.ResultIsRighteousFury;
		bool flag = rule.RollPerformAttackRule.HitChanceRule.ResultTargetSuperiorityPenalty > 0;
		bool flag2 = ruleDealDamage?.RollDamageRule.NullifyInformation.HasDamageNullify ?? false;
		if (isScatter)
		{
			if (rule.ResultIsHit)
			{
				if (ruleDealDamage == null)
				{
					return LogThreadBase.Strings.WarhammerHitNoDamage;
				}
				if (flag2)
				{
					return LogThreadBase.Strings.WarhammerDamageNegated;
				}
				if (resultIsRighteousFury)
				{
					return LogThreadBase.Strings.WarhammerRFHit;
				}
				if (!LogThreadBase.IsPreviousMessageUseSomething)
				{
					return LogThreadBase.Strings.WarhammerSourceDealDamage;
				}
				return LogThreadBase.Strings.WarhammerDealDamage;
			}
			RuleRollAttackRedirection resultAttackRedirectionRule = rule.ResultAttackRedirectionRule;
			if (resultAttackRedirectionRule != null && resultAttackRedirectionRule.Result)
			{
				return LogThreadBase.Strings.WarhammerRedirect;
			}
			RulePerformDodge resultDodgeRule = rule.ResultDodgeRule;
			if (resultDodgeRule != null && resultDodgeRule.Result)
			{
				return LogThreadBase.Strings.WarhammerDodge;
			}
			RuleRollBlock resultBlockRule = rule.ResultBlockRule;
			if (resultBlockRule != null && resultBlockRule.Result)
			{
				return LogThreadBase.Strings.WarhammerBlock;
			}
			return LogThreadBase.Strings.WarhammerMiss;
		}
		if (rule.ResultIsHit)
		{
			if (ruleDealDamage == null)
			{
				return LogThreadBase.Strings.WarhammerHitNoDamage;
			}
			if (flag2)
			{
				return LogThreadBase.Strings.WarhammerDamageNegated;
			}
			if (resultIsRighteousFury)
			{
				if (!flag)
				{
					return LogThreadBase.Strings.WarhammerRFHit;
				}
				return LogThreadBase.Strings.WarhammerMeleeRFHitSuperiority;
			}
			if (flag)
			{
				return LogThreadBase.Strings.WarhammerMeleeHitSuperiority;
			}
			if (!LogThreadBase.IsPreviousMessageUseSomething)
			{
				return LogThreadBase.Strings.WarhammerSourceDealDamage;
			}
			return LogThreadBase.Strings.WarhammerDealDamage;
		}
		RuleRollAttackRedirection resultAttackRedirectionRule2 = rule.ResultAttackRedirectionRule;
		if (resultAttackRedirectionRule2 != null && resultAttackRedirectionRule2.Result)
		{
			return LogThreadBase.Strings.WarhammerRedirect;
		}
		RulePerformDodge resultDodgeRule2 = rule.ResultDodgeRule;
		if (resultDodgeRule2 != null && resultDodgeRule2.Result)
		{
			RuleRollParry resultParryRule = rule.ResultParryRule;
			if (resultParryRule == null || !resultParryRule.Result)
			{
				return LogThreadBase.Strings.WarhammerDodge;
			}
			return LogThreadBase.Strings.WarhammerDodgeAndParry;
		}
		RuleRollParry resultParryRule2 = rule.ResultParryRule;
		if (resultParryRule2 != null && resultParryRule2.Result)
		{
			if (!flag)
			{
				return LogThreadBase.Strings.WarhammerParry;
			}
			return LogThreadBase.Strings.WarhammerParrySuperiority;
		}
		RuleRollBlock resultBlockRule2 = rule.ResultBlockRule;
		if (resultBlockRule2 != null && resultBlockRule2.Result)
		{
			return LogThreadBase.Strings.WarhammerBlock;
		}
		return LogThreadBase.Strings.WarhammerMiss;
	}

	private static IEnumerable<ITooltipBrick> CreateMultiplierBricks(IEnumerable<Modifier> modifiers, bool isPercentMultiplier, int nestedLevel = 2)
	{
		foreach (Modifier modifier in modifiers)
		{
			if (modifier.Value != 0)
			{
				string text = StatModifiersBreakdown.GetBonusSourceText(modifier);
				if (text == null || text == string.Empty)
				{
					text = LocalizedTexts.Instance.Descriptors.GetText(modifier.Descriptor);
				}
				float num = (isPercentMultiplier ? ((float)modifier.Value / 100f) : ((float)modifier.Value));
				string value = "×" + num.ToString(CultureInfo.InvariantCulture) + " (" + num * 100f + "%)";
				yield return new TooltipBrickTextValue(text, value, nestedLevel);
			}
		}
	}

	private static IEnumerable<ITooltipBrick> CreateDogeBrickModifiers(IEnumerable<Modifier> allModifiers, CompositeModifiersManager weaponModifiers, bool valueIsPercent = false, string additionText = null, int nestedLevel = 0, bool isResultValue = false, bool isFirstWithoutPlus = false)
	{
		List<Modifier> list = allModifiers.ToList();
		int num = list.FindLastIndex((Modifier o) => o.Descriptor == ModifierDescriptor.ArmorPenalty);
		int num2 = list.FindLastIndex((Modifier o) => o.Descriptor == ModifierDescriptor.Weapon);
		if (num != -1 && num2 != -1)
		{
			Modifier item = list[num2];
			Modifier item2 = list[num];
			list.RemoveAt(num);
			list.Insert(list.IndexOf(item), item2);
		}
		bool printWeaponModifiers = false;
		foreach (Modifier modifier in list)
		{
			if (modifier.Descriptor == ModifierDescriptor.Difficulty && SettingsHelper.CalculateCRModifier() < 1f)
			{
				additionText = additionText + " (" + UIStrings.Instance.Tooltips.DifficultyReduceDescription.Text + ")";
			}
			ITooltipBrick tooltipBrick = LogThreadBase.CreateBrickModifier(modifier, valueIsPercent, additionText, nestedLevel, isResultValue, isFirstWithoutPlus);
			if (tooltipBrick == null)
			{
				continue;
			}
			isFirstWithoutPlus = false;
			yield return tooltipBrick;
			if (modifier.Descriptor != ModifierDescriptor.Weapon || printWeaponModifiers)
			{
				continue;
			}
			printWeaponModifiers = true;
			if (weaponModifiers == null)
			{
				continue;
			}
			isFirstWithoutPlus = true;
			foreach (Modifier valueModifiers in weaponModifiers.ValueModifiersList)
			{
				ITooltipBrick tooltipBrick2 = LogThreadBase.CreateBrickModifier(valueModifiers, valueIsPercent, additionText, nestedLevel + 1, isResultValue, isFirstWithoutPlus);
				if (tooltipBrick2 != null)
				{
					isFirstWithoutPlus = false;
					yield return tooltipBrick2;
				}
			}
		}
	}
}
