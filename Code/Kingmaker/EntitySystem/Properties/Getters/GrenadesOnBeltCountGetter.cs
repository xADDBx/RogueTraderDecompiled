using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.Items;

namespace Kingmaker.EntitySystem.Properties.Getters;

[TypeId("2792e2bd548ff8340932abf4f7247a20")]
[KDB("Сколько гранат стоит на поясе (в быстрых слотах) существа.")]
public class GrenadesOnBeltCountGetter : UnitPropertyGetter
{
	protected override int GetBaseValue()
	{
		return GrenadeBeltHelper.GetGrenadesCount(base.CurrentEntity);
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Grenades on " + FormulaTargetScope.Current + "'s belt";
	}
}
