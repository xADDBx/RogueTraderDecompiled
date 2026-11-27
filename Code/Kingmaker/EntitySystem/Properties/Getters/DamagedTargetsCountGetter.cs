using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic.Abilities;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("3a77dd79da347c940bccc26081d77e7a")]
[KDB("Сколько разных целей получили урон за каст")]
public class DamagedTargetsCountGetter : PropertyGetter
{
	protected override int GetBaseValue()
	{
		if (base.PropertyContext.MechanicContext is AbilityExecutionContext abilityExecutionContext)
		{
			return abilityExecutionContext.HandedCast?.DamagedTargetsCount ?? abilityExecutionContext.DamagedTargetsCount;
		}
		throw new ElementLogicException(this);
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Damaged Targets Count";
	}
}
