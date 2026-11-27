using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;

namespace Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;

[AllowedOn(typeof(BlueprintAbility))]
[AllowMultipleComponents]
[TypeId("98b5ee4683164fdb93c73d95591ad900")]
public class AbilityCasterIsNearOtherUnits : BlueprintComponent, IPositionDependentAbilityCasterRestriction, IAbilityCasterRestriction
{
	public bool IsCasterRestrictionPassed(MechanicEntity caster)
	{
		bool targetOnlyEnemies = base.OwnerBlueprint.GetComponent<AbilityCustomBladeDance>()?.TargetOnlyEnemies ?? false;
		if (!Game.Instance.State.AllBaseUnits.Any((BaseUnitEntity p) => AbilityCustomBladeDance.CheckEntityTargetable(caster, p, targetOnlyEnemies)))
		{
			return Game.Instance.State.MechanicEntities.Any((MechanicEntity p) => AbilityCustomBladeDance.CheckEntityTargetable(caster, p, targetOnlyEnemies));
		}
		return true;
	}

	public string GetAbilityCasterRestrictionUIText(MechanicEntity caster)
	{
		return LocalizedTexts.Instance.Reasons.TargetsAroundRequired;
	}
}
