using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;

namespace Kingmaker.EntitySystem.Properties.Getters;

[TypeId("110c704b2cf4b6a4b887b61b61663724")]
public class IsCounterattackGetter : PropertyGetter, PropertyContextAccessor.IRule, PropertyContextAccessor.IRequired, PropertyContextAccessor.IBase
{
	protected override int GetBaseValue()
	{
		if (this.GetRule().InitiatorUnit?.Commands.Current is UnitAttackOfOpportunity { Reason: { } reason } && reason.GetComponent<CounterAttack>() != null)
		{
			return 1;
		}
		return 0;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Check if Counterattack";
	}
}
