using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Persistence.Versioning;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.Localization;
using Kingmaker.Utility.Attributes;
using Owlcat.QA.Validation;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[TypeId("bec9c8c9e7b672c4bb19b572d825bfed")]
[PlayerUpgraderAllowed(false)]
[KDB("Меняет отображаемое имя объектов карты Процессии по блюпринту: лейбл на карте и заголовок экрана сканирования. Действует на ВСЕ объекты с этим блюпринтом, поэтому объекту, которым управляют из этюдов, нужен персональный блюпринт (не шареный дефолтный). RestoreDefaultName возвращает имя из блюпринта. Имя сейвится на Player, поэтому экшен работает и когда карта не загружена — новое имя появится при входе на карту. Имя переводится вместе со сменой языка игры.")]
public class SetProcessionalMapObjectName : GameAction
{
	[SerializeField]
	[ValidateNotNull]
	private BlueprintProcessionalMapObject.Reference m_MapObject;

	[HideIf("RestoreDefaultName")]
	public LocalizedString NewName;

	public bool RestoreDefaultName;

	private BlueprintProcessionalMapObject MapObject => m_MapObject?.Get();

	public override string GetCaption()
	{
		string text = ((MapObject != null) ? MapObject.name : "<map object not set>");
		if (!RestoreDefaultName)
		{
			return $"Set name of {text} to {NewName}";
		}
		return "Restore default name of " + text;
	}

	public override string GetDescription()
	{
		if (!RestoreDefaultName)
		{
			return $"Меняет имя объектов карты Процессии с блюпринтом '{MapObject?.name}' на '{NewName}'";
		}
		return "Возвращает объектам карты Процессии с блюпринтом '" + MapObject?.name + "' авторское имя";
	}

	protected override void RunAction()
	{
		BlueprintProcessionalMapObject mapObject = MapObject;
		if (mapObject == null)
		{
			Element.LogWarning("SetProcessionalMapObjectName: map object blueprint is not set");
			return;
		}
		LocalizedString localizedString = (RestoreDefaultName ? null : NewName);
		if (!RestoreDefaultName && string.IsNullOrEmpty(localizedString?.Text))
		{
			Element.LogWarning("SetProcessionalMapObjectName: NewName is empty for '" + mapObject.name + "' — refusing to blank the name; tick RestoreDefaultName to bring the authored one back");
			return;
		}
		Game.Instance.Player.ProcessionalMapState.SetNameOverride(mapObject, localizedString);
		foreach (ProcessionalMapObjectEntity item in Game.Instance.State.ProcessionalMapObjects.All)
		{
			if (item.Blueprint == mapObject)
			{
				item.RefreshName();
			}
		}
	}
}
