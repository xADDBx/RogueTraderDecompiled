using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;

namespace Kingmaker.UnitLogic.Abilities.Components.AreaEffects;

[AllowedOn(typeof(BlueprintAbilityAreaEffect))]
[AllowMultipleComponents]
[TypeId("c0613767df33305449746e6d937f11c6")]
[KDB("Запускает списки экшнов на событиях жизни самой арии: когда она появилась, когда её эффективный радиус встал на новое значение, когда она закончилась. Сама ария доступна экшнам через контекст, Target — её кастер, поэтому условия вида «у кастера есть факт» читают того, кто её создал. ВАЖНО для кооп-режима: экшны выполняются на всех клиентах, поэтому в списках не должно быть действий, результат которых зависит от локального (несинхронного) состояния — это рассинхрон.")]
public class AreaEffectLifecycleTrigger : AreaEffectSpawnLogic
{
	[KDB("Выполняется при появлении арии.")]
	public ActionList OnSpawnActions;

	[KDB("Выполняется, когда эффективный радиус (радиус блюпринта плюс бонус от IncreaseAreaEffectSize) встал на новое значение. Промежуточные значения сюда не попадают: перепримение фактов роняет бонус в 0 и возвращает обратно внутри одного кадра, такие скачки отсеиваются.")]
	public ActionList OnRadiusChangedActions;

	[KDB("Выполняется, когда ария заканчивается. FX самой арии гасить отсюда не нужно — это делает вьюха. Список может выполниться больше одного раза: конец арии обрабатывается на каждом тике, пока сущность ждёт отложенного уничтожения, поэтому действия здесь должны быть идемпотентными.")]
	public ActionList OnDestroyActions;

	protected override void OnAreaEffectSpawn(MechanicsContext context, AreaEffectEntity areaEffect)
	{
		AreaEffectActions.Run(OnSpawnActions, context, areaEffect);
	}

	public void HandleRadiusChanged(MechanicsContext context, AreaEffectEntity areaEffect)
	{
		AreaEffectActions.Run(OnRadiusChangedActions, context, areaEffect);
	}

	public void HandleDestroy(MechanicsContext context, AreaEffectEntity areaEffect)
	{
		AreaEffectActions.Run(OnDestroyActions, context, areaEffect);
	}
}
