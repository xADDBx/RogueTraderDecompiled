using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic.Abilities;

namespace Kingmaker.EntitySystem.Properties.Getters;

[KDB("Возвращает 1, если текущий каст абилки был явно помечен, как бесплатный (FreeAction). Вне процесса каста абилки всегда возвращает 0.")]
[TypeId("4aaaf0a2d991d1f43be01e2de53956e6")]
public class CheckAbilityIsForcedFreeCastGetter : PropertyGetter, PropertyContextAccessor.IOptionalAbility, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase
{
	protected override int GetBaseValue()
	{
		AbilityExecutionContext abilityExecutionContext = ContextData<AbilityData.ExecutingCast>.Current?.Context;
		if (abilityExecutionContext == null)
		{
			return 0;
		}
		AbilityData ability = this.GetAbility();
		if (ability != null && ability != abilityExecutionContext.Ability)
		{
			AbilityExecutionContext parentCast = abilityExecutionContext.ParentCast;
			abilityExecutionContext = ((parentCast != null && parentCast.Ability == ability) ? parentCast : null);
		}
		if (abilityExecutionContext == null || !abilityExecutionContext.IsForcedFreeCast)
		{
			return 0;
		}
		return 1;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Executing ability cast is set as free action";
	}
}
