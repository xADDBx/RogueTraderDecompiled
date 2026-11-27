using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.RuleSystem.Rules.Modifiers;
using Kingmaker.UnitLogic.Abilities;

namespace Kingmaker.RuleSystem.Rules.AttackRedirection;

public class RuleCalculateAttackRedirectionChance : RulebookOptionalTargetEvent<UnitEntity, MechanicEntity>
{
	public const int MaxRedirectionChance = 100;

	public readonly ValueModifiersManager RedirectionValueModifiers = new ValueModifiersManager();

	public readonly FlagModifiersManager OnlyEnemiesModifier = new FlagModifiersManager();

	public readonly FlagModifiersManager AutoRedirectModifier = new FlagModifiersManager();

	public readonly FlagModifiersManager NeverRedirectModifier = new FlagModifiersManager();

	[NotNull]
	public readonly List<MechanicEntity> Candidates = new List<MechanicEntity>();

	[CanBeNull]
	public AbilityData Ability { get; }

	public bool IsAutoRedirect { get; private set; }

	[CanBeNull]
	public HashSet<MechanicEntity> ExcludedCandidates { get; set; }

	[CanBeNull]
	public MechanicEntity MaybeAttacker => base.MaybeTarget;

	[NotNull]
	public UnitEntity Defender => base.Initiator;

	public new NotImplementedException Initiator
	{
		get
		{
			throw new NotImplementedException();
		}
	}

	public NotImplementedException Target
	{
		get
		{
			throw new NotImplementedException();
		}
	}

	public bool OnlyEnemies => OnlyEnemiesModifier.Value;

	public int Result { get; private set; }

	public int RawResult { get; private set; }

	public RuleCalculateAttackRedirectionChance([NotNull] UnitEntity defender, [CanBeNull] MechanicEntity attacker = null, [CanBeNull] AbilityData ability = null, bool isAutoRedirect = false)
		: base(defender, attacker)
	{
		Ability = ability;
		IsAutoRedirect = isAutoRedirect;
	}

	public override void OnTrigger(RulebookEventContext context)
	{
		RawResult = RedirectionValueModifiers.Value;
		Result = Math.Clamp(RawResult, 0, 100);
		if (NeverRedirectModifier.Value)
		{
			IsAutoRedirect = false;
			RawResult = 0;
			Result = 0;
		}
		else if (IsAutoRedirect || AutoRedirectModifier.Value)
		{
			IsAutoRedirect = true;
			RawResult = 100;
			Result = 100;
		}
		if (Result > 0)
		{
			AttackRedirectionHelper.CollectCandidates(this, Candidates);
		}
	}
}
