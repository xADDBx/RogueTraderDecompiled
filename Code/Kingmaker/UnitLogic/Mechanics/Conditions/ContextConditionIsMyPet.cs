using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;

namespace Kingmaker.UnitLogic.Mechanics.Conditions;

[TypeId("70a0a20368a64726a77d12fbc6abb1e1")]
public class ContextConditionIsMyPet : ContextCondition
{
	protected override string GetConditionCaption()
	{
		return "Target is my pet?";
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
		if (baseUnitEntity2.IsPet)
		{
			return baseUnitEntity2.Master == baseUnitEntity;
		}
		return false;
	}
}
