using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Abilities;

namespace Kingmaker.RuleSystem.Rules;

public class RuleCalculatePatternContour : RulebookEvent
{
	public int Range = 1;

	public bool IncludeDiagonal;

	public bool IncludeCorePattern;

	public bool AffectsCaster;

	[CanBeNull]
	public AbilityData Ability { get; }

	public RuleCalculatePatternContour([NotNull] MechanicEntity initiator, [CanBeNull] AbilityData ability = null)
		: base(initiator)
	{
		Ability = ability;
	}

	public static RuleCalculatePatternContour Calculate([NotNull] MechanicEntity initiator, [CanBeNull] AbilityData ability = null)
	{
		return Rulebook.Trigger(new RuleCalculatePatternContour(initiator, ability));
	}

	public override void OnTrigger(RulebookEventContext context)
	{
	}
}
