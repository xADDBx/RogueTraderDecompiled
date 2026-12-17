using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;

namespace Kingmaker.UnitLogic.Parts;

public static class PartUntargetableByAbilityGroupsExtension
{
	public static bool IsUntargetableByAbilityGroups(this MechanicEntity entity, IEnumerable<BlueprintAbilityGroup> groups)
	{
		return entity.GetOptional<PartUntargetableByAbilityGroups>()?.IsBlocked(groups) ?? false;
	}
}
