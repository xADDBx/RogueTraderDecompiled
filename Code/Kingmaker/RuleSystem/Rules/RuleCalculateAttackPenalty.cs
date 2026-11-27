using JetBrains.Annotations;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Parts;

namespace Kingmaker.RuleSystem.Rules;

public class RuleCalculateAttackPenalty : RulebookEvent
{
	private const int TwoWeaponFightingPenalty = 20;

	[CanBeNull]
	private readonly AbilityData m_Ability;

	public AbilityData AbilityData => m_Ability;

	public bool NoTwoWeaponFightingPenalty { get; set; }

	public int ResultBallisticSkillPenalty { get; private set; }

	public int ResultWeaponSkillPenalty { get; private set; }

	public RuleCalculateAttackPenalty([NotNull] MechanicEntity initiator, AbilityData ability)
		: base(initiator)
	{
		m_Ability = ability;
	}

	public override void OnTrigger(RulebookEventContext context)
	{
		AbilityExecutionContext abilityExecutionContext = ContextData<AbilityData.ExecutingCast>.Current?.Context;
		if (abilityExecutionContext?.MaybeCaster != base.ConcreteInitiator)
		{
			abilityExecutionContext = null;
		}
		if (!(m_Ability == null) && !m_Ability.IsAttackOfOpportunity && !NoTwoWeaponFightingPenalty && (abilityExecutionContext == null || !abilityExecutionContext.IsBonusOrFreeCast) && IsPairedWeaponAttack(abilityExecutionContext))
		{
			ResultWeaponSkillPenalty = 20;
			ResultBallisticSkillPenalty = 20;
		}
	}

	private bool IsPairedWeaponAttack([CanBeNull] AbilityExecutionContext cast)
	{
		return base.ConcreteInitiator.GetTwoWeaponFightingOptional()?.IsPairedWeaponAttack(m_Ability, cast) ?? false;
	}
}
