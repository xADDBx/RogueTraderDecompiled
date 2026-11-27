using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.Random;

namespace Kingmaker.RuleSystem.Rules.AttackRedirection;

public class RuleRollAttackRedirection : RulebookTargetEvent<UnitEntity, MechanicEntity>
{
	public RuleCalculateAttackRedirectionChance ChancesRule { get; }

	public RuleRollChance RollChanceRule { get; private set; }

	public bool Result { get; private set; }

	[CanBeNull]
	public MechanicEntity RedirectionTarget { get; private set; }

	public MechanicEntity Attacker => base.Target;

	public UnitEntity Defender => base.Initiator;

	public new NotImplementedException Initiator
	{
		get
		{
			throw new NotImplementedException();
		}
	}

	public new NotImplementedException Target
	{
		get
		{
			throw new NotImplementedException();
		}
	}

	public RuleRollAttackRedirection([NotNull] UnitEntity initiator, MechanicEntity target, [NotNull] AbilityData ability, bool isAutoRedirect, [CanBeNull] HashSet<MechanicEntity> excludedCandidates = null)
		: base(initiator, target)
	{
		ChancesRule = new RuleCalculateAttackRedirectionChance(initiator, target, ability, isAutoRedirect)
		{
			ExcludedCandidates = excludedCandidates
		};
	}

	public override void OnTrigger(RulebookEventContext context)
	{
		Rulebook.Trigger(ChancesRule);
		if (ChancesRule.Result > 0)
		{
			RollChanceRule = Rulebook.Trigger(new RuleRollChance(Defender, ChancesRule.Result, null, RollChanceType.Untyped, null, Attacker));
			Result = RollChanceRule.Success;
			if (Result)
			{
				RedirectionTarget = ChancesRule.Candidates.Random(PFStatefulRandom.RuleSystem);
			}
		}
	}
}
