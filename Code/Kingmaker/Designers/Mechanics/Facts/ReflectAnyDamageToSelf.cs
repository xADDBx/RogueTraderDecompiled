using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.RuleSystem.Rules.Modifiers;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Damage;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[TypeId("4977f892de9e4a85a9c65b3cb21cc976")]
public class ReflectAnyDamageToSelf : UnitFactComponentDelegate, IGlobalRulebookHandler<RuleRollDamage>, IRulebookHandler<RuleRollDamage>, ISubscriber, IGlobalRulebookSubscriber, IGlobalRulebookHandler<RuleDealDamage>, IRulebookHandler<RuleDealDamage>, IHashable
{
	public bool ReflectDot;

	public RestrictionCalculator Restrictions = new RestrictionCalculator();

	public ContextValueModifier FlatDamageModifier = new ContextValueModifier();

	public ContextValueModifier PercentDamageModifier = new ContextValueModifier();

	public void OnEventAboutToTrigger(RuleRollDamage evt)
	{
		if (evt.TargetUnit != null && evt.TargetUnit != base.Owner && (ReflectDot || !(evt.Reason.Context?.AssociatedBlueprint is BlueprintBuff)) && !evt.ReflectFlatDamageModifiers.HasModifier((Modifier o) => o.Fact == base.Fact) && !evt.ReflectPercentDamageModifiers.HasModifier((Modifier o) => o.Fact == base.Fact) && Restrictions.IsPassed(base.Fact, evt))
		{
			if (PercentDamageModifier.Enabled)
			{
				evt.ReflectPercentDamageModifiers.Add(PercentDamageModifier.Calculate(base.Context), base.Fact);
			}
			if (FlatDamageModifier.Enabled)
			{
				evt.ReflectFlatDamageModifiers.Add(FlatDamageModifier.Calculate(base.Context), base.Fact);
			}
		}
	}

	public void OnEventDidTrigger(RuleRollDamage evt)
	{
	}

	public void OnEventAboutToTrigger(RuleDealDamage evt)
	{
	}

	public void OnEventDidTrigger(RuleDealDamage evt)
	{
		if (evt.RollDamageRule.ResultReflected != 0 && !base.Owner.IsDeadOrUnconscious && ShouldDealReflectedDamageToOwner(evt.RollDamageRule))
		{
			RuleCalculateStatsArmor ruleCalculateStatsArmor = new RuleCalculateStatsArmor(base.Owner);
			Rulebook.Trigger(ruleCalculateStatsArmor);
			DamageData damageData = evt.Damage.Copy();
			damageData.MarkCalculated();
			damageData.CalculatedValue = evt.RollDamageRule.ResultReflected;
			damageData.Absorption.RemoveAll((Modifier x) => true);
			damageData.Deflection.RemoveAll((Modifier x) => true);
			if (damageData.Type != DamageType.Direct)
			{
				damageData.Absorption.Add(ModifierType.ValAdd, ruleCalculateStatsArmor.ResultBaseAbsorption, (RulebookEvent)null, ModifierDescriptor.ArmorAbsorption);
				damageData.Deflection.Add(ModifierType.ValAdd, ruleCalculateStatsArmor.ResultBaseDeflection, (RulebookEvent)null, ModifierDescriptor.ArmorDeflection);
				damageData.Absorption.CopyFrom(ruleCalculateStatsArmor.AbsorptionCompositeModifiers);
				damageData.Deflection.CopyFrom(ruleCalculateStatsArmor.DeflectionCompositeModifiers);
			}
			RuleRollDamage ruleRollDamage = new RuleRollDamage(evt.ConcreteInitiator, base.Owner, damageData);
			Rulebook.Trigger(ruleRollDamage);
			Rulebook.Trigger(new RuleDealDamage(evt.ConcreteInitiator, base.Owner, ruleRollDamage));
		}
	}

	private bool ShouldDealReflectedDamageToOwner(RuleRollDamage roll)
	{
		foreach (Modifier item in roll.ReflectPercentDamageModifiers.List)
		{
			if (item.Fact?.Owner == base.Owner)
			{
				return item.Fact == base.Fact;
			}
		}
		foreach (Modifier item2 in roll.ReflectFlatDamageModifiers.List)
		{
			if (item2.Fact?.Owner == base.Owner)
			{
				return item2.Fact == base.Fact;
			}
		}
		return false;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
