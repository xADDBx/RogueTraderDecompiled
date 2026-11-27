using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;

namespace Kingmaker.UnitLogic.Mechanics.Conditions;

[TypeId("2eacb938afe24a7bae3179c8a0718b46")]
public class ContextConditionIsMyMaster : ContextCondition
{
	protected override string GetConditionCaption()
	{
		return "Target is my master?";
	}

	protected override bool CheckCondition()
	{
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		if (maybeCaster == null)
		{
			PFLog.Default.Error("Caster is missing");
			return false;
		}
		MechanicEntity entity = base.Target.Entity;
		if (entity == null)
		{
			PFLog.Default.Error("Target is missing");
			return false;
		}
		if (!(maybeCaster is BaseUnitEntity baseUnitEntity) || !(entity is BaseUnitEntity baseUnitEntity2))
		{
			return false;
		}
		if (baseUnitEntity.IsPet)
		{
			return baseUnitEntity.Master == baseUnitEntity2;
		}
		return false;
	}
}
