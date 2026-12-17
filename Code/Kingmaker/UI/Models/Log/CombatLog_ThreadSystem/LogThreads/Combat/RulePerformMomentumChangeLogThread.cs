using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.TextTools;
using Kingmaker.UI.Models.Log.Events;
using Kingmaker.UI.Models.Log.GameLogCntxt;
using Kingmaker.UI.MVVM.VM.Tooltip.Templates;
using Kingmaker.Utility.UnityExtensions;

namespace Kingmaker.UI.Models.Log.CombatLog_ThreadSystem.LogThreads.Combat;

public class RulePerformMomentumChangeLogThread : LogThreadBase, IGameLogRuleHandler<RulePerformMomentumChange>
{
	public void HandleEvent(RulePerformMomentumChange evt)
	{
		if (evt.ResultGroup != null && evt.ResultGroup.IsParty)
		{
			GameLogContext.MomentumDelta = evt.ResultDeltaValue;
			GameLogContext.MomentumValue = evt.ResultCurrentValue;
			string text = "<b>" + GetChangeReasonText(evt) + "</b>";
			GameLogContext.Text = text;
			GameLogContext.SourceEntity = (GameLogContext.Property<IMechanicEntity>)(IMechanicEntity)evt.ConcreteInitiator;
			GameLogContext.TargetEntity = (GameLogContext.Property<IMechanicEntity>)(IMechanicEntity)evt.MaybeTarget;
			string initiatorName = TextTemplateEngine.Instance.Process("{source}");
			string targetName = TextTemplateEngine.Instance.Process("{target}");
			TooltipTemplateMomentumLog template = new TooltipTemplateMomentumLog(evt, initiatorName, targetName, text);
			MechanicEntity unit = ((evt.ChangeReason == MomentumChangeReason.StartTurn) ? evt.ConcreteInitiator : null);
			AddMessage(new CombatLogMessage(LogThreadBase.Strings.MomentumValueChanged.CreateCombatLogMessage(), template, hasTooltip: true, unit));
		}
	}

	private static string GetChangeReasonText(RulePerformMomentumChange evt)
	{
		UICombatLogTexts combatLog = UIStrings.Instance.CombatLog;
		switch (evt.ChangeReason)
		{
		case MomentumChangeReason.FallDeadOrUnconscious:
			return combatLog.MomentumTypeFallDeadOrUnconscious.Text;
		case MomentumChangeReason.KillEnemy:
			return combatLog.MomentumTypeKillEnemy.Text;
		case MomentumChangeReason.StartTurn:
			return combatLog.MomentumTypeStartTurn.Text;
		case MomentumChangeReason.AbilityCost:
			return combatLog.MomentumTypeAbilityCost.Text;
		case MomentumChangeReason.Wound:
			return combatLog.MomentumTypeWound.Text;
		case MomentumChangeReason.Trauma:
			return combatLog.MomentumTypeTrauma.Text;
		case MomentumChangeReason.PsychicPhenomena:
		{
			string text = combatLog.MomentumTypePsychicPhenomena.Text;
			string name2 = evt.Reason.Name;
			if (!name2.IsNullOrEmpty())
			{
				return text + " (" + name2 + ")";
			}
			return text;
		}
		case MomentumChangeReason.Custom:
		{
			string name = evt.Reason.Name;
			if (!name.IsNullOrEmpty())
			{
				return name;
			}
			return combatLog.MomentumTypeCustom.Text;
		}
		default:
			return combatLog.MomentumTypeCustom.Text;
		}
	}
}
