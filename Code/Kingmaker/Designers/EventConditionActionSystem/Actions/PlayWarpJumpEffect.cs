using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints.Root.Fx;
using Kingmaker.Code.Globalmap;
using Kingmaker.ElementsSystem;
using Kingmaker.Sound.Base;
using Kingmaker.View;
using Kingmaker.Visual.Particles;
using Owlcat.Runtime.Visual.Lighting;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[AllowMultipleComponents]
[TypeId("a61f6961043390f438db8fc8ef3b69ef")]
public class PlayWarpJumpEffect : GameAction
{
	private const LightLayerEnum AlarmLightLayers = LightLayerEnum.LightLayerDefault | LightLayerEnum.LightLayer1 | LightLayerEnum.LightLayer3;

	private const float AlarmLightInnerRadius = 0.127f;

	protected override void RunAction()
	{
		FxRoot fxRoot = BlueprintRoot.Instance.FxRoot;
		GameObject gameObject = fxRoot.WarpMoveEffect?.Load();
		CameraRig instance = CameraRig.Instance;
		if (gameObject == null || instance == null)
		{
			PFLog.TechArt.Error("PlayWarpJumpEffect: FxRoot.WarpMoveEffect or CameraRig is missing");
			return;
		}
		Transform transform = instance.transform;
		GameObject gameObject2 = Object.Instantiate(gameObject, transform.position, transform.rotation, FxHelper.FxRoot);
		WarpMoveEffect component = gameObject2.GetComponent<WarpMoveEffect>();
		component.WarpTravelStarted();
		ApplyAlarmLightSettings(component.SpawnedLight1);
		ApplyAlarmLightSettings(component.SpawnedLight2);
		if (!string.IsNullOrEmpty(fxRoot.WarpSoundBeforeStart))
		{
			component.SoundToStopOnDestroy = SoundEventsManager.PostEvent(fxRoot.WarpSoundBeforeStart, gameObject2);
		}
	}

	private static void ApplyAlarmLightSettings(GameObject lightObject)
	{
		Light light = ((lightObject != null) ? lightObject.GetComponent<Light>() : null);
		if (!(light == null))
		{
			light.renderingLayerMask = 11;
			OwlcatAdditionalLightData owlcatAdditionalLightData = light.GetOwlcatAdditionalLightData();
			if (!(owlcatAdditionalLightData == null))
			{
				owlcatAdditionalLightData.LightLayerMask = LightLayerEnum.LightLayerDefault | LightLayerEnum.LightLayer1 | LightLayerEnum.LightLayer3;
				owlcatAdditionalLightData.InnerRadius = 0.127f;
			}
		}
	}

	public override string GetDescription()
	{
		return "Запускает экранный эффект варп-прыжка с глобальной карты: виньетка, вращающиеся красные огни, тряска камеры и звук начала прыжка. Эффект держится до выгрузки зоны (загрузка следующей локации его убирает). Повторный запуск наложит второй эффект поверх первого.";
	}

	public override string GetCaption()
	{
		return "Play warp jump screen effect";
	}
}
