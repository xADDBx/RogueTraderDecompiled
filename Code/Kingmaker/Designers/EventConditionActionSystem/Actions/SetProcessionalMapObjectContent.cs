using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Persistence.Versioning;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.Utility.Attributes;
using Owlcat.QA.Validation;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[TypeId("d55f1ce46eb06df45b827ced3bdaae5f")]
[PlayerUpgraderAllowed(false)]
[KDB("Меняет содержимое (Content) объектов карты Процессии по блюпринту — от него зависит иконка точки на карте. Действует на ВСЕ объекты с этим блюпринтом, поэтому объекту, которым управляют из этюдов, нужен персональный блюпринт (не шареный дефолтный). RestoreDefault возвращает Content из блюпринта. Значение сейвится на Player, поэтому экшен работает и когда карта не загружена — иконка обновится при входе на карту. Непосещённая и непросканированная точка всё равно показывает «?», а неподобранный лут — иконку лута.")]
public class SetProcessionalMapObjectContent : GameAction
{
	[SerializeField]
	[ValidateNotNull]
	private BlueprintProcessionalMapObject.Reference m_MapObject;

	[HideIf("RestoreDefault")]
	public ProcessionalMapObjectContent Content;

	public bool RestoreDefault;

	private BlueprintProcessionalMapObject MapObject => m_MapObject?.Get();

	public override string GetCaption()
	{
		string text = ((MapObject != null) ? MapObject.name : "<map object not set>");
		if (!RestoreDefault)
		{
			return $"Set content of {text} to {Content}";
		}
		return "Restore default content of " + text;
	}

	public override string GetDescription()
	{
		if (!RestoreDefault)
		{
			return $"Выставляет объектам карты Процессии с блюпринтом '{MapObject?.name}' Content {Content}";
		}
		return "Возвращает объектам карты Процессии с блюпринтом '" + MapObject?.name + "' Content из блюпринта";
	}

	protected override void RunAction()
	{
		BlueprintProcessionalMapObject mapObject = MapObject;
		if (mapObject == null)
		{
			Element.LogWarning("SetProcessionalMapObjectContent: map object blueprint is not set");
			return;
		}
		ProcessionalMapObjectContent? content = (RestoreDefault ? null : new ProcessionalMapObjectContent?(Content));
		Game.Instance.Player.ProcessionalMapState.SetContentOverride(mapObject, content);
		foreach (ProcessionalMapObjectEntity item in Game.Instance.State.ProcessionalMapObjects.All)
		{
			if (item.Blueprint == mapObject)
			{
				item.RefreshContent();
			}
		}
	}
}
