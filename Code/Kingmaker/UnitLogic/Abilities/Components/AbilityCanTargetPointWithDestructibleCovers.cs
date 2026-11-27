using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace Kingmaker.UnitLogic.Abilities.Components;

[AllowedOn(typeof(BlueprintAbility))]
[TypeId("60c52ee3116619d448ee34732b03cdc5")]
[KDB("Позволяет целиться в клетки разрушаемых каверов: точка прицеливания остается на клетке объекта вместо ближайшей проходимой. Кастер при этом все равно должен уметь в них заходить - фича CanPassThroughDestructibleCovers. У абилок, которые сами наводятся на разрушаемый объект (в бою и с предиктом урона), точка прицеливания лежит на клетке объекта.")]
public class AbilityCanTargetPointWithDestructibleCovers : BlueprintComponent
{
}
