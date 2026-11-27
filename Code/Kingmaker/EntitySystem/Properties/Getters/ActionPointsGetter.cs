using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Properties.BaseGetter;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("5606d68499dc531408ff0740d91ff772")]
public class ActionPointsGetter : UnitPropertyGetter
{
	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "AP of " + FormulaTargetScope.Current;
	}

	protected override int GetBaseValue()
	{
		return base.CurrentEntity.CombatState.ActionPointsYellow;
	}
}
