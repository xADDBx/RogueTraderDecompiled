using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace Kingmaker.AI.Blueprints.Components;

[AllowedOn(typeof(BlueprintAbility))]
[TypeId("5e8c406d83e8b8c41bdac3a01da37389")]
[KDB("Помечает абилку, что ИИ может использовать ее для прыжков")]
public class AiJumpMovement : BlueprintComponent
{
}
