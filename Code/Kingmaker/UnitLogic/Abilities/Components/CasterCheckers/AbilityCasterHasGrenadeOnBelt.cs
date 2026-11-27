using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;

namespace Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;

[AllowedOn(typeof(BlueprintAbility))]
[KDB("Абилка неприменима, если на поясе (в быстрых слотах) нет ни одной гранаты. Причина в UI —\r\n«не хватает патронов».")]
[TypeId("ed3f3fffcd3f2264aa900b6cc0c359ff")]
public class AbilityCasterHasGrenadeOnBelt : BlueprintComponent, IAbilityCasterRestriction
{
	public bool IsCasterRestrictionPassed(MechanicEntity caster)
	{
		return GrenadeBeltHelper.GetFirstGrenade(caster as BaseUnitEntity) != null;
	}

	public string GetAbilityCasterRestrictionUIText(MechanicEntity caster)
	{
		return LocalizedTexts.Instance.Reasons.NoGrenadesOnBelt;
	}
}
