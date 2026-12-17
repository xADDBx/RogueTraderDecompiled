using Kingmaker.EntitySystem.Stats.Base;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.Models.Log.CombatLog_ThreadSystem.LogThreads.Base;

namespace Kingmaker.UI.Models.Log.CombatLog_ThreadSystem.LogThreads.Combat;

public class RollSkillCheckLogThread : BaseRollSkillCheckLogThread
{
	public override void HandleEvent(RulePerformPartySkillCheck check)
	{
		if (check.SkinningTarget == null)
		{
			base.HandleEvent(check);
		}
	}

	public override void HandleEvent(RulePerformSkillCheck check)
	{
		if (!IsHiddenInLog(check))
		{
			base.HandleEvent(check);
		}
	}

	public static bool IsHiddenInLog(RulePerformSkillCheck check)
	{
		if (check.Silent || check.SkinningTarget != null)
		{
			return true;
		}
		if (check.StatType == StatType.SkillAwareness && !check.ResultIsSuccess && !Game.Instance.Player.UISettings.ShowFailedPerceptionChecks)
		{
			return !check.ShowAnyway;
		}
		return false;
	}
}
