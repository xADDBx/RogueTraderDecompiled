using Kingmaker.Blueprints;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Designers.WarhammerSurfaceCombatPrototype;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Mechanics.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Groups;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.View.Mechanics.Entities;
using Kingmaker.Visual.Particles;
using Kingmaker.Visual.Sound;

namespace Kingmaker.Controllers;

public class PsychicPhenomenaController : IController, IAbilityExecutionProcessHandler, ISubscriber<IMechanicEntity>, ISubscriber
{
	public void HandleExecutionProcessStart(AbilityExecutionContext context)
	{
	}

	public void HandleExecutionProcessEnd(AbilityExecutionContext context)
	{
		if (context.Ability.Blueprint.IsPsykerAbility && context.MaybeCaster?.GetPsykerOptional() != null)
		{
			RuleCalculatePsychicPhenomenaEffect rule = new RuleCalculatePsychicPhenomenaEffect(context.Caster, context);
			Rulebook.Trigger(rule);
			Ability fact = context.Ability.Fact;
			MechanicEntity target = rule.OverrideTarget?.Entity ?? context.Caster;
			BlueprintAbilityReference resultPerilsEffect = rule.ResultPerilsEffect;
			BlueprintPsychicPhenomenaRoot.PsychicPhenomenaData resultPsychicPhenomena = rule.ResultPsychicPhenomena;
			RuleReason reason = ((fact != null) ? new RuleReason(fact) : default(RuleReason));
			RunPsychicPhenomenaEffectOnTarget(target, context, resultPerilsEffect, resultPsychicPhenomena, in reason);
			EventBus.RaiseEvent(delegate(IPsychicPhenomenaHandler h)
			{
				h.HandlePsychicPhenomena(rule);
			});
		}
	}

	public static void TriggerFakePsychicPhenomenaEffectOnTarget(MechanicEntity target, MechanicsContext context, BlueprintAbilityReference abilityReference, BlueprintPsychicPhenomenaRoot.PsychicPhenomenaData psychicPhenomenaData)
	{
		RuleFakeCalculatePsychicPhenomenaEffect ruleFakeCalculatePsychicPhenomenaEffect = new RuleFakeCalculatePsychicPhenomenaEffect(target, abilityReference, psychicPhenomenaData);
		Rulebook.Trigger(ruleFakeCalculatePsychicPhenomenaEffect);
		RuleReason reason = ((context != null && psychicPhenomenaData != null) ? new RuleReason(context) : default(RuleReason));
		RunPsychicPhenomenaEffectOnTarget(ruleFakeCalculatePsychicPhenomenaEffect.OverrideTarget?.Entity ?? target, context, abilityReference, psychicPhenomenaData, in reason);
	}

	private static void RunPsychicPhenomenaEffectOnTarget(MechanicEntity target, MechanicsContext context, BlueprintAbilityReference abilityReference, BlueprintPsychicPhenomenaRoot.PsychicPhenomenaData psychicPhenomenaData, in RuleReason reason)
	{
		if (target == null)
		{
			return;
		}
		if (abilityReference != null)
		{
			RulePerformAbility rulePerformAbility = new RulePerformAbility(new AbilityData(abilityReference, target), target);
			rulePerformAbility.IgnoreCooldown = true;
			rulePerformAbility.ForceFreeAction = true;
			rulePerformAbility.Context.ExecutionFromPsychicPhenomena = true;
			Rulebook.Trigger(rulePerformAbility);
			rulePerformAbility.Context.RewindActionIndex();
		}
		if (psychicPhenomenaData == null)
		{
			return;
		}
		if (psychicPhenomenaData.OptionalMinorFX != null)
		{
			FxHelper.SpawnFxOnEntity(psychicPhenomenaData.OptionalMinorFX, target.View);
		}
		if (psychicPhenomenaData.Bark != null)
		{
			psychicPhenomenaData.Bark.Chance = 1f;
			psychicPhenomenaData.Bark.ShowOnScreen = true;
			AbstractUnitEntityView abstractUnitEntityView = (target as AbstractUnitEntity)?.View;
			if (abstractUnitEntityView != null)
			{
				if (abstractUnitEntityView.Asks == null)
				{
					abstractUnitEntityView.UpdateAsks();
				}
				if (abstractUnitEntityView.Asks != null)
				{
					new BarkWrapper(psychicPhenomenaData.Bark, abstractUnitEntityView.Asks).Schedule();
				}
			}
		}
		bool flag = false;
		if (psychicPhenomenaData.CheckConditionOnAllPartyMembers)
		{
			UnitGroupEnumerator enumerator = target.GetCombatGroupOptional().GetEnumerator();
			while (enumerator.MoveNext())
			{
				BaseUnitEntity current = enumerator.Current;
				using (context.GetDataScope(current.ToITargetWrapper()))
				{
					if (psychicPhenomenaData.ConditionsChecker.Check())
					{
						flag = true;
						break;
					}
				}
			}
		}
		else if (context != null)
		{
			using (context.GetDataScope(target.ToITargetWrapper()))
			{
				if (psychicPhenomenaData.ConditionsChecker.Check())
				{
					flag = true;
				}
			}
		}
		if (flag)
		{
			Rulebook.Trigger(RulePerformMomentumChange.CreatePsychicPhenomena(target, psychicPhenomenaData.MomentumPenalty, in reason));
		}
		else
		{
			Rulebook.Trigger(RulePerformMomentumChange.CreatePsychicPhenomena(target, psychicPhenomenaData.DefaultMomentumPenalty, in reason));
		}
	}
}
