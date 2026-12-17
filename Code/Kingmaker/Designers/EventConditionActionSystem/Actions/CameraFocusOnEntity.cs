using System;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Owlcat.QA.Validation;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[Group("Actions")]
[TypeId("a7044835217caf04bb4c583abc409a4b")]
[KDB("В пошаговом бою наводит камеру на сущность (юнит, разрушаемый объект, мапобжект): камера летит к ней\r\nFlyTime секунд, держится ObserveTime секунд, затем возвращается к тому, чей сейчас ход. Управление у игрока не отбирается.\r\nНесколько экшенов подряд показывают сущности по очереди. Вне пошагового боя, для скрытой или уже уничтоженной\r\nсущности ничего не делает.")]
public class CameraFocusOnEntity : GameAction
{
	[ValidateNotNull]
	[SerializeReference]
	public MechanicEntityEvaluator Entity;

	[Tooltip("Seconds the camera takes to fly to the entity.")]
	public float FlyTime = 1f;

	[Tooltip("Seconds the camera stays on the entity before moving on.")]
	public float ObserveTime = 2f;

	public override string GetCaption()
	{
		return "Camera focus on " + Entity?.GetCaption();
	}

	protected override void RunAction()
	{
		if (Entity.TryGetValue(out var value) && value.IsInGame && !value.IsDead && (!(value is DestructibleEntity destructibleEntity) || destructibleEntity.DestructionStages.Stage != DestructionStage.Destroyed))
		{
			EventBus.RaiseEvent((IMechanicEntity)value, (Action<ICameraFocusOnEntityHandler>)delegate(ICameraFocusOnEntityHandler h)
			{
				h.HandleCameraFocusOnEntity(FlyTime, ObserveTime);
			}, isCheckRuntime: true);
		}
	}
}
