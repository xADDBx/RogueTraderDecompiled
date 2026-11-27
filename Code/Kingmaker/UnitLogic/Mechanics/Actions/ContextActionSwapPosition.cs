using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Visual.Particles;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("54c93b3c4523d6249bd6547edd822d22")]
[KDB("Мгновенно меняет местами кастера и цель. Направление взгляда у каждого остаётся своим. Если после обмена юнит не влезает на новое место (разный размер), он встаёт на ближайшую подходящую клетку; юнит, ограниченный зоной, возвращается в неё.")]
public class ContextActionSwapPosition : ContextAction
{
	[KDB("Фх в точках, откуда ушли оба юнита. Спавнится до обмена.")]
	public PrefabLink DisappearFx;

	[KDB("Фх на обоих юнитах на новых местах. Спавнится после обмена.")]
	public PrefabLink AppearFx;

	public override string GetCaption()
	{
		return "Swap positions of caster and target";
	}

	protected override void RunAction()
	{
		if ((bool)ContextData<UnitHelper.PreviewUnit>.Current || base.Context.MaybeCaster.IsPreview())
		{
			return;
		}
		if (!(base.Context.MaybeCaster is BaseUnitEntity baseUnitEntity) || !(base.Target?.Entity is BaseUnitEntity baseUnitEntity2))
		{
			Element.LogError(this, "Caster or target is missing or not a BaseUnitEntity!");
		}
		else
		{
			if (baseUnitEntity == baseUnitEntity2)
			{
				return;
			}
			if (baseUnitEntity.MaybeMovementAgent == null || baseUnitEntity2.MaybeMovementAgent == null)
			{
				Element.LogError(this, "Caster or target has no movement agent!");
				return;
			}
			Vector3 position = baseUnitEntity.Position;
			Vector3 position2 = baseUnitEntity2.Position;
			if (!base.Context.DisableFx)
			{
				GameObject prefab = DisappearFx?.Load();
				FxHelper.SpawnFxOnPoint(prefab, position);
				FxHelper.SpawnFxOnPoint(prefab, position2);
			}
			baseUnitEntity.View.StopMoving();
			baseUnitEntity2.View.StopMoving();
			baseUnitEntity.Position = position2;
			baseUnitEntity2.Position = position;
			new BaseUnitEntity[2] { baseUnitEntity, baseUnitEntity2 }.SnapToGrid();
			baseUnitEntity.GetOptional<UnitPartRestrictedToArea>()?.ReturnToZoneIfOutside();
			baseUnitEntity2.GetOptional<UnitPartRestrictedToArea>()?.ReturnToZoneIfOutside();
			if (!base.Context.DisableFx)
			{
				GameObject prefab2 = AppearFx?.Load();
				FxHelper.SpawnFxOnEntity(prefab2, baseUnitEntity.View);
				FxHelper.SpawnFxOnEntity(prefab2, baseUnitEntity2.View);
			}
		}
	}
}
