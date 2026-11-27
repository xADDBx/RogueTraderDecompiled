using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[TypeId("f8dd84cd2cfca0b4f91be0231af18fb8")]
[KDB("Перемещает корабль Процессии на объект карты с указанным блюпринтом. Из наземки (карта Процессии выгружена) перенос откладывается и применяется при следующем входе на карту; на самой карте — сразу. Перенос — полноценное прибытие: узел помечается посещённым, открывает соседей и запускает свои VisitTriggers. Блюпринт должен быть персональным (при нескольких совпадениях берётся первый), узел не должен быть Hidden. Отложенный перенос сейвится (Player.ProcessionalMapState).")]
public class MoveProcessionalMapShip : GameAction
{
	[SerializeField]
	private BlueprintProcessionalMapObject.Reference m_Node;

	private BlueprintProcessionalMapObject MapObject => m_Node?.Get();

	public override string GetCaption()
	{
		return "Move Processional Map ship to " + ((MapObject != null) ? MapObject.name : "<map object not set>");
	}

	public override string GetDescription()
	{
		return "Перемещает корабль Процессии на объект карты с блюпринтом '" + MapObject?.name + "' (полноценное прибытие с VisitTriggers). Вне карты Процессии перенос применяется при следующем входе на неё.";
	}

	protected override void RunAction()
	{
		BlueprintProcessionalMapObject mapObject = MapObject;
		if (mapObject == null)
		{
			Element.LogWarning("MoveProcessionalMapShip: map object blueprint is not set");
			return;
		}
		Game.Instance.Player.ProcessionalMapState.PendingMoveTarget = mapObject;
		Game.Instance.ProcessionalMapController.TryApplyPendingMove();
	}
}
