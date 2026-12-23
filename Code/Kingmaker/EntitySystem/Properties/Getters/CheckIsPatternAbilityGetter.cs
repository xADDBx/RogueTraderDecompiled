using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic.Abilities;

namespace Kingmaker.EntitySystem.Properties.Getters;

[TypeId("c5a786c9fded44539e30d02dfc94a08b")]
public class CheckIsPatternAbilityGetter : PropertyGetter, PropertyContextAccessor.IOptionalAbility, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase
{
	protected override int GetBaseValue()
	{
		AbilityData ability = this.GetAbility();
		if (ability == null)
		{
			return 0;
		}
		if (!ability.CountAsAoE && ability.GetPatternSettings() == null)
		{
			return 0;
		}
		return 1;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Is Pattern Ability";
	}
}
