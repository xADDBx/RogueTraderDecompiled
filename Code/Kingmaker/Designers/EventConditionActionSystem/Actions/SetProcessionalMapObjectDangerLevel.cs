using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.Utility.Attributes;
using Owlcat.QA.Validation;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[TypeId("8c0468f12ae5ac3458ec89940315e1d0")]
[KDB("Меняет степень опасности объектов карты Процессии по блюпринту — цветную метку под названием и строку описания в тултипе точки. Действует на ВСЕ объекты с этим блюпринтом, поэтому объекту, которым управляют из этюдов, нужен персональный блюпринт (не шареный дефолтный). Работает только при загруженной карте Процессии, иначе ничего не делает. RestoreDefault возвращает уровень из блюпринта; None убирает метку. Уровень сохраняется в сейве.")]
public class SetProcessionalMapObjectDangerLevel : GameAction
{
	[SerializeField]
	[ValidateNotNull]
	private BlueprintProcessionalMapObject.Reference m_MapObject;

	[HideIf("RestoreDefault")]
	public ProcessionalMapDangerLevel DangerLevel;

	public bool RestoreDefault;

	private BlueprintProcessionalMapObject MapObject => m_MapObject?.Get();

	public override string GetCaption()
	{
		string text = ((MapObject != null) ? MapObject.name : "<map object not set>");
		if (!RestoreDefault)
		{
			return $"Set danger level of {text} to {DangerLevel}";
		}
		return "Restore default danger level of " + text;
	}

	public override string GetDescription()
	{
		if (!RestoreDefault)
		{
			return $"Выставляет объектам карты Процессии с блюпринтом '{MapObject?.name}' степень опасности {DangerLevel}";
		}
		return "Возвращает объектам карты Процессии с блюпринтом '" + MapObject?.name + "' степень опасности из блюпринта";
	}

	protected override void RunAction()
	{
		BlueprintProcessionalMapObject mapObject = MapObject;
		if (mapObject == null)
		{
			Element.LogWarning("SetProcessionalMapObjectDangerLevel: map object blueprint is not set");
			return;
		}
		ProcessionalMapDangerLevel? dangerLevel = (RestoreDefault ? null : new ProcessionalMapDangerLevel?(DangerLevel));
		int num = 0;
		foreach (ProcessionalMapObjectEntity item in Game.Instance.State.ProcessionalMapObjects.All)
		{
			if (item.Blueprint == mapObject)
			{
				item.SetDangerLevel(dangerLevel);
				num++;
			}
		}
		if (num == 0)
		{
			Element.LogWarning("SetProcessionalMapObjectDangerLevel: no loaded map object has blueprint '" + mapObject.name + "'");
		}
	}
}
