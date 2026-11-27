using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("71215231c9644775bd7120d21371ff31")]
public class DealtDamageGetter : PropertyGetter, PropertyContextAccessor.IRule, PropertyContextAccessor.IRequired, PropertyContextAccessor.IBase
{
	protected override int GetBaseValue()
	{
		if (base.PropertyContext.Rule == null)
		{
			return GetDamageFromContext();
		}
		RulebookEvent rule = this.GetRule();
		return GetDamageFromRule(rule);
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Damage";
	}

	private int GetDamageFromContext()
	{
		if (base.PropertyContext.MechanicContext is AbilityExecutionContext abilityExecutionContext)
		{
			return abilityExecutionContext.HandedCast?.DealtDamage ?? abilityExecutionContext.DealtDamage;
		}
		throw new ElementLogicException(this);
	}

	private int GetDamageFromRule(RulebookEvent rule)
	{
		if (rule is RulePerformAttack rulePerformAttack)
		{
			return rulePerformAttack.ResultDamageValue;
		}
		if (rule is RuleDealDamage ruleDealDamage)
		{
			return ruleDealDamage.Result;
		}
		if (rule is RuleRollDamage ruleRollDamage)
		{
			return ruleRollDamage.ResultValue;
		}
		throw new ElementLogicException(this);
	}
}
