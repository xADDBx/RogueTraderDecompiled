using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Models.Log.Events;

namespace Kingmaker.UI.Models.Log.GameLogEventInsertPatterns.MergeEvent.Comparers;

public class PerformSkillCheckComparer : IMergeEventComparer
{
	public static IMergeEventComparer Create()
	{
		return new PerformSkillCheckComparer();
	}

	private PerformSkillCheckComparer()
	{
	}

	public bool Compare(GameLogEvent evn1, GameLogEvent evn2)
	{
		if (evn1.ParentEvent is GameLogEventAbility { IsScatter: false } && evn1.ParentEvent == evn2.ParentEvent && evn1 is GameLogRuleEvent<RulePerformSkillCheck> gameLogRuleEvent && evn2 is GameLogRuleEvent<RulePerformSkillCheck> gameLogRuleEvent2)
		{
			return gameLogRuleEvent.Rule.StatType == gameLogRuleEvent2.Rule.StatType;
		}
		return false;
	}
}
