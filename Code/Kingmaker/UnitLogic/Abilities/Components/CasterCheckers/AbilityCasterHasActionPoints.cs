using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;

namespace Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;

[AllowedOn(typeof(BlueprintAbility))]
[AllowMultipleComponents]
[TypeId("945c0bd6c504f9e4eb185b08887701da")]
public class AbilityCasterHasActionPoints : BlueprintComponent, IAbilityCasterRestriction
{
	public int MinimumActionPoints = 1;

	public bool IsCasterRestrictionPassed(MechanicEntity caster)
	{
		PartUnitCombatState combatStateOptional = caster.GetCombatStateOptional();
		if (combatStateOptional != null && combatStateOptional.IsInCombat)
		{
			return combatStateOptional.ActionPointsYellow >= MinimumActionPoints;
		}
		return true;
	}

	public string GetAbilityCasterRestrictionUIText(MechanicEntity caster)
	{
		return LocalizedTexts.Instance.Reasons.NotEnoughActionPoints;
	}
}
