using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace Kingmaker.UnitLogic.Abilities.Components.AreaEffects;

[AllowedOn(typeof(BlueprintAbilityAreaEffect))]
[TypeId("5371427b3bf0d254a8d7823137184aca")]
[KDB("Прячет визуал (FX) зоны на время катсцен и диалогов и возвращает его после, если он был виден до них. Механика зоны продолжает работать.")]
public class HideFxInCutscenesAndDialogs : BlueprintComponent
{
	[KDB("Возвращать ли визуал, только если отряд в бою. Используется для боевых аур: если бой закончился прямо перед или во время катсцены или диалога, то при установленной галочке визуал не вернётся.")]
	public bool RestoreOnlyInCombat;
}
