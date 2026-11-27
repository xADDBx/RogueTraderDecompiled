using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using UnityEngine;

namespace Kingmaker.View.Mechanics.Destructible;

[DisallowMultipleComponent]
[KnowledgeDatabaseID("e7abeeaaf54fcf04a8c4f2f33dd0a255")]
[KDB("Вне пошагового боя при наведении на объект сразу выбирается атака оружием ближайшего выделенного персонажа (одиночная дальняя, если её нет — ближняя), и клик по объекту атакует. Вешается на объект с DestructibleEntityView. Пока на объекте доступно взаимодействие, клик выполняет его, а не атаку. Если у персонажа в руках нет оружия, ничего не меняется. С галкой RangedOnly ближняя атака не предлагается: атакует ближайший выделенный персонаж с дальним оружием в руках, а если такого нет, клик показывает предупреждение «нужно дальнобойное оружие».")]
public class DestructibleAttackOnClick : MonoBehaviour
{
	[Tooltip("Only a ranged attack is offered; with no ranged weapon among the selected units a click warns")]
	public bool RangedOnly;
}
