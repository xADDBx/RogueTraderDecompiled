using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("33091142f9c453d489ea705bd5861482")]
[KDB("1, если текущий юнит спровоцирован целью Target: она добавлена ему в hated targets через AiAddHatedTarget или WarhammerContextActionAddHatedTarget. HatedTargetConditions брейна не учитываются.")]
public class IsTauntedGetter : MechanicEntityPropertyGetter, PropertyContextAccessor.IOptionalTargetByType, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase
{
	public PropertyTargetType Target = PropertyTargetType.CurrentTarget;

	protected override int GetBaseValue()
	{
		if (!(this.GetTargetByType(Target) is MechanicEntity target))
		{
			return 0;
		}
		PartUnitBrain brainOptional = base.CurrentEntity.GetBrainOptional();
		if (brainOptional == null || !brainOptional.IsCustomHatedTarget(target))
		{
			return 0;
		}
		return 1;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return FormulaTargetScope.Current + " is taunted by " + Target.Colorized();
	}
}
