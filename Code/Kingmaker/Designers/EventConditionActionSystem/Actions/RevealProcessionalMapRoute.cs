using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.ProcessionalMap;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[TypeId("b1d4a7484cc3cca40ac8a7f9a4f7a913")]
[KDB("Открывает скрытые пути карты Процессии. Скрытый путь — тот, у которого в сцене стоит галка HiddenAtStart: до этого экшена он не рисуется и по нему нельзя лететь. Путь задаётся парой объектов карты на его концах; пунктир прорисовывается от первого объекта пары ко второму. Обоим объектам нужны персональные блюпринты (не шареный дефолтный). Работает и когда карта не загружена — путь прорисуется при следующем входе на карту. Сами объекты карты экшен не открывает: если конец пути ещё не найден, откройте его через SetProcessionalMapObjectState. Открытые пути сейвятся; закрыть путь обратно нельзя.")]
public class RevealProcessionalMapRoute : GameAction
{
	[Serializable]
	public class RouteEntry
	{
		[SerializeField]
		private BlueprintProcessionalMapObject.Reference m_NodeA;

		[SerializeField]
		private BlueprintProcessionalMapObject.Reference m_NodeB;

		public BlueprintProcessionalMapObject NodeA => m_NodeA?.Get();

		public BlueprintProcessionalMapObject NodeB => m_NodeB?.Get();

		public override string ToString()
		{
			return "'" + ((NodeA != null) ? NodeA.name : "<not set>") + "' <--> '" + ((NodeB != null) ? NodeB.name : "<not set>") + "'";
		}
	}

	public RouteEntry[] Routes = Array.Empty<RouteEntry>();

	public override string GetCaption()
	{
		RouteEntry[] routes = Routes;
		int num = ((routes != null) ? routes.Length : 0);
		if (num != 1)
		{
			return $"Reveal {num} Processional Map routes";
		}
		return $"Reveal Processional Map route {Routes[0]}";
	}

	public override string GetDescription()
	{
		RouteEntry[] routes = Routes;
		return "Открывает скрытые пути карты Процессии: " + ((routes != null && routes.Length > 0) ? string.Join(", ", Routes.Select((RouteEntry r) => r?.ToString())) : "<не заданы>");
	}

	protected override void RunAction()
	{
		if (Routes == null || Routes.Length == 0)
		{
			Element.LogWarning("RevealProcessionalMapRoute: no routes are set, the action does nothing");
			return;
		}
		ProcessionalMapState processionalMapState = Game.Instance.Player.ProcessionalMapState;
		List<ProcessionalMapRouteEntity> list = Game.Instance.State.Entities.OfType<ProcessionalMapRouteEntity>().ToList();
		bool flag = false;
		RouteEntry[] routes = Routes;
		foreach (RouteEntry routeEntry in routes)
		{
			BlueprintProcessionalMapObject nodeA = routeEntry?.NodeA;
			BlueprintProcessionalMapObject nodeB = routeEntry?.NodeB;
			if (nodeA == null || nodeB == null || nodeA == nodeB)
			{
				Element.LogWarning("RevealProcessionalMapRoute: a route needs two different map object " + $"blueprints, got {routeEntry}");
				continue;
			}
			if (list.Count > 0 && !list.Any((ProcessionalMapRouteEntity r) => IsHiddenRouteBetween(r, nodeA, nodeB)))
			{
				Element.LogWarning("RevealProcessionalMapRoute: the loaded map has no HiddenAtStart route " + $"between {routeEntry}");
			}
			if (processionalMapState.RevealRoute(nodeA, nodeB))
			{
				processionalMapState.AddPendingRouteDraw(nodeA, nodeB);
				flag = true;
			}
		}
		if (flag)
		{
			Game.Instance.ProcessionalMapController.RefreshRoutes();
		}
	}

	private static bool IsHiddenRouteBetween(ProcessionalMapRouteEntity route, BlueprintProcessionalMapObject nodeA, BlueprintProcessionalMapObject nodeB)
	{
		ProcessionalMapRouteView view = route.View;
		if (view == null || !view.HiddenAtStart || !view.IsValid)
		{
			return false;
		}
		BlueprintProcessionalMapObject blueprint = view.NodeA.Blueprint;
		BlueprintProcessionalMapObject blueprint2 = view.NodeB.Blueprint;
		if (blueprint != nodeA || blueprint2 != nodeB)
		{
			if (blueprint == nodeB)
			{
				return blueprint2 == nodeA;
			}
			return false;
		}
		return true;
	}
}
