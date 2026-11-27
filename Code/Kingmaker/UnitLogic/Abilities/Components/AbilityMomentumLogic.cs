using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Units;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Mechanics.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility.Attributes;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components;

[AllowedOn(typeof(BlueprintAbility))]
[TypeId("6c38aa4927ed44e7acde5844e8c777bb")]
public class AbilityMomentumLogic : BlueprintComponent, IAbilityOnCastLogic, IAbilityCasterRestriction
{
	private const int HeroicActBaseCost = 75;

	private const int HeroicActCostStep = 25;

	public bool HeroicAct;

	[HideIf("HeroicAct")]
	public int Cost;

	[HideIf("HeroicAct")]
	public bool HasCostReducingFact;

	[SerializeField]
	[ShowIf("HasCostReducingFact")]
	private BlueprintUnitFactReference m_CostReducingFact;

	[ShowIf("HasCostReducingFact")]
	public int CostReduction;

	[SerializeField]
	public ConditionsChecker ConditionsOnAdditionCost;

	[SerializeField]
	public ContextValue AdditionalCost;

	public BlueprintUnitFact CostReducingFact => m_CostReducingFact.Get();

	public void OnCast(AbilityExecutionContext context)
	{
		MechanicEntity maybeCaster = context.MaybeCaster;
		if (maybeCaster == null)
		{
			return;
		}
		MomentumGroup group = Game.Instance.TurnController.MomentumController.GetGroup(maybeCaster);
		if (group == null)
		{
			return;
		}
		int num = GetAbilityCost(maybeCaster, group);
		ConditionsChecker conditionsOnAdditionCost = ConditionsOnAdditionCost;
		if (conditionsOnAdditionCost != null && conditionsOnAdditionCost.HasConditions)
		{
			using (context.GetDataScope(maybeCaster.ToITargetWrapper()))
			{
				if (ConditionsOnAdditionCost.Check())
				{
					num += AdditionalCost.Calculate(context);
				}
			}
		}
		int cost = num;
		RuleReason reason = context;
		Rulebook.Trigger(RulePerformMomentumChange.CreateAbilityCost(maybeCaster, cost, in reason));
	}

	public bool IsCasterRestrictionPassed(MechanicEntity caster)
	{
		MomentumGroup group = Game.Instance.TurnController.MomentumController.GetGroup(caster);
		if (group != null)
		{
			return group.Momentum >= GetAbilityCost(caster, group);
		}
		return false;
	}

	private int GetAbilityCost(MechanicEntity caster, MomentumGroup momentumGroup)
	{
		if (!HeroicAct)
		{
			if (!HasCostReducingFact || !caster.Facts.Contains(CostReducingFact))
			{
				return Cost;
			}
			return Cost - CostReduction;
		}
		if (caster.Facts.GetComponents((WarhammerFreeUltimateBuff buff) => buff.NoMomentumCost).Any())
		{
			return 0;
		}
		BlueprintBuff counter = Game.Instance.BlueprintRoot.WarhammerRoot.MomentumRoot.HeroicActBuffCounter;
		int num = momentumGroup.Units.Sum((EntityRef<MechanicEntity> r) => (r.Entity?.Facts.Get(counter)?.GetRank()).GetValueOrDefault());
		return 75 + num * 25;
	}

	public string GetAbilityCasterRestrictionUIText(MechanicEntity caster)
	{
		return LocalizedTexts.Instance.Reasons.NotEnoughMorale;
	}
}
