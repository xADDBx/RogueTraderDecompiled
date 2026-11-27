using System;
using Kingmaker.Localization;
using Kingmaker.RuleSystem.Rules;
using Owlcat.Runtime.Core.Utility.EditorAttributes;

namespace Kingmaker.Blueprints.Root.Strings.GameLog;

[Serializable]
public class TooltipBrickAttackResultStrings
{
	public LocalizedString AttackResultUnknown;

	public LocalizedString AttackResultHit;

	public LocalizedString AttackResultCoverHit;

	public LocalizedString AttackResultMiss;

	public LocalizedString AttackResultDodge;

	public LocalizedString AttackResultRighteousFury;

	public LocalizedString AttackResultParried;

	[InfoBox("Value of the \"Result:\" row in the attack breakdown when a projectile redirection fired.")]
	public LocalizedString AttackResultRedirected;

	public LocalizedString AttackResultDodgeParried;

	public string GetAttackResultText(AttackResult result)
	{
		return result switch
		{
			AttackResult.Unknown => AttackResultUnknown, 
			AttackResult.Hit => AttackResultHit, 
			AttackResult.CoverHit => AttackResultCoverHit, 
			AttackResult.Miss => AttackResultMiss, 
			AttackResult.Dodge => AttackResultDodge, 
			AttackResult.RighteousFury => AttackResultRighteousFury, 
			AttackResult.Parried => AttackResultParried, 
			AttackResult.Redirected => AttackResultRedirected, 
			_ => AttackResultUnknown, 
		};
	}
}
