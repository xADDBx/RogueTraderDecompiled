using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic.Mechanics;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("8ed29858816bd8d4c9e46c78558d7d4a")]
[KDB("True, если source абилка - Heroic Act")]
public class CheckSourceAbilityIsHeroicGetter : PropertyGetter, PropertyContextAccessor.IOptionalMechanicContext, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase
{
	protected override int GetBaseValue()
	{
		MechanicsContext mechanicContext = this.GetMechanicContext();
		if (mechanicContext == null || mechanicContext.SourceAbility?.IsHeroicAct != true)
		{
			return 0;
		}
		return 1;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Source ability is Heroic Act";
	}
}
