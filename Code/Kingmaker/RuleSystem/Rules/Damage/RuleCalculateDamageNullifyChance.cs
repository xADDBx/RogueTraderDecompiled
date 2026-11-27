using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Mechanics.Damage;

namespace Kingmaker.RuleSystem.Rules.Damage;

public class RuleCalculateDamageNullifyChance : RulebookTargetEvent, IDamageHolderRule
{
	public DamageData Damage { get; }

	[CanBeNull]
	public AbilityData Ability { get; }

	[NotNull]
	public NullifyInformation NullifyInformation { get; }

	public bool IsNullifyGuaranteed
	{
		get
		{
			if (NullifyInformation.HasDamageChance)
			{
				return NullifyInformation.DamageChance >= 100;
			}
			return false;
		}
	}

	public RuleCalculateDamageNullifyChance([NotNull] MechanicEntity initiator, [NotNull] MechanicEntity target, [NotNull] DamageData damage, [CanBeNull] AbilityData ability, [CanBeNull] NullifyInformation nullifyInformation = null)
		: base(initiator, target)
	{
		Damage = damage;
		Ability = ability;
		NullifyInformation = nullifyInformation ?? NullifyInformation.Create();
	}

	public override void OnTrigger(RulebookEventContext context)
	{
	}
}
