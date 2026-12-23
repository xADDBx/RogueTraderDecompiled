using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.ProjectileAttack;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("a88aca1f99c04b5abe76a4f8ff634e37")]
public class CheckAbilityIsAoEGetter : PropertyGetter, PropertyContextAccessor.IOptionalAbility, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase
{
	public bool IncludeAreaEffects;

	public bool DoNotIncludeScatter;

	protected override int GetBaseValue()
	{
		AbilityData ability = this.GetAbility();
		if (ability == null)
		{
			return 0;
		}
		IAbilityAoEPatternProvider abilityAoEPatternProvider = ability.Blueprint.PatternSettings ?? ability.Blueprint.PatternProviderPerCast?.GetPatternProvider(ability);
		if ((abilityAoEPatternProvider == null || (DoNotIncludeScatter && abilityAoEPatternProvider is ScatterPattern)) && !ability.CountAsAoE && (!IncludeAreaEffects || !ability.IsAOE) && (!ability.Caster.Features.AllAttacksCountAsAoe || (ability.Blueprint.GetComponent<WarhammerAbilityAttackDelivery>() == null && ability.Blueprint.GetComponent<AbilityMeleeBurst>() == null)))
		{
			return 0;
		}
		return 1;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Check if ability has pattern";
	}
}
