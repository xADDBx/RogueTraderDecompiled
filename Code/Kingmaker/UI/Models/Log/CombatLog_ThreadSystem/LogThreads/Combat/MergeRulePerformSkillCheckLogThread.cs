using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Common;
using Kingmaker.UI.Models.Log.CombatLog_ThreadSystem.LogThreads.Base;
using Kingmaker.UI.Models.Log.Events;
using Kingmaker.UI.Models.Log.GameLogCntxt;
using Kingmaker.UI.Models.Log.GameLogEventInsertPatterns.MergeEvent;
using Kingmaker.UI.MVVM.VM.Tooltip.Bricks.CombatLog;
using Kingmaker.UI.MVVM.VM.Tooltip.Templates;
using Owlcat.Runtime.UI.Tooltips;

namespace Kingmaker.UI.Models.Log.CombatLog_ThreadSystem.LogThreads.Combat;

public class MergeRulePerformSkillCheckLogThread : LogThreadBase, IGameLogEventHandler<MergeGameLogEvent<GameLogRuleEvent<RulePerformSkillCheck>>>
{
	public void HandleEvent(MergeGameLogEvent<GameLogRuleEvent<RulePerformSkillCheck>> evt)
	{
		RulePerformSkillCheck[] array = (from i in evt.GetEvents()
			select i.Rule into i
			where !RollSkillCheckLogThread.IsHiddenInLog(i)
			select i).ToArray();
		if (array.Length == 0)
		{
			return;
		}
		if (array.Length == 1)
		{
			AddMessage(BaseRollSkillCheckLogThread.CreateCombatLogMessage(array[0]));
			return;
		}
		MechanicEntity caster = array[0].Reason.Caster;
		GameLogContext.Text = UIUtility.GetStatText(array[0].StatType);
		GameLogContext.SourceEntity = (GameLogContext.Property<IMechanicEntity>)(IMechanicEntity)caster;
		CombatLogMessage combatLogMessage = LogThreadBase.Strings.SavingThrowGroup.CreateCombatLogMessage(null, null, isPerformAttackMessage: false, caster);
		if (combatLogMessage?.Tooltip is TooltipTemplateCombatLogMessage tooltipTemplateCombatLogMessage)
		{
			tooltipTemplateCombatLogMessage.ExtraInfoBricks = (tooltipTemplateCombatLogMessage.ExtraTooltipBricks = CollectExtraBricks(array).ToArray());
		}
		AddMessage(combatLogMessage);
	}

	private static IEnumerable<ITooltipBrick> CollectExtraBricks(IEnumerable<RulePerformSkillCheck> rules)
	{
		foreach (RulePerformSkillCheck rule in rules)
		{
			CombatLogMessage combatLogMessage = BaseRollSkillCheckLogThread.CreateCombatLogMessage(rule);
			if (combatLogMessage != null)
			{
				yield return new TooltipBrickNestedMessage(combatLogMessage);
			}
		}
	}
}
