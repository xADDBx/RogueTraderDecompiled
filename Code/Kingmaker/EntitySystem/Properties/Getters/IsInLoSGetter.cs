using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Properties.BaseGetter;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("d6ead7270d43165418de06a4ba5ddbed")]
public class IsInLoSGetter : MechanicEntityPropertyGetter, PropertyContextAccessor.IOptionalTargetByType, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase
{
	public PropertyTargetType Target = PropertyTargetType.CurrentTarget;

	public bool HasLos = true;

	protected override int GetBaseValue()
	{
		if (!(this.GetTargetByType(Target) is MechanicEntity entity))
		{
			return 0;
		}
		if (base.CurrentEntity.HasLOS(entity) != HasLos)
		{
			return 0;
		}
		return 1;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return FormulaTargetScope.Current + " " + (HasLos ? "has" : "has no") + " LoS to " + Target.Colorized();
	}
}
