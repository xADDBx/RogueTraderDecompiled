using System.Text;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.Utility.Attributes;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[TypeId("e238c5cb65f615344b4eb69b0a5c1ee0")]
[KDB("Выставляет состояние объектов карты Процессии по блюпринту: Hidden (спрятан, убран с карты) и/или Revealed (найден). Действует на ВСЕ объекты с этим блюпринтом, поэтому объекту, которым управляют из этюдов, нужен персональный блюпринт (не шареный дефолтный). Видимость на карте = !Hidden && Revealed: Hidden=false не ревилит объект, Hidden=true не сбрасывает найденность. Состояние сейвится на энтити объекта карты.")]
public class SetProcessionalMapObjectState : GameAction
{
	[SerializeField]
	private BlueprintProcessionalMapObject.Reference m_Node;

	public bool ChangeHidden;

	[ShowIf("ChangeHidden")]
	public bool Hidden;

	public bool ChangeRevealed;

	[ShowIf("ChangeRevealed")]
	public bool Revealed;

	private BlueprintProcessionalMapObject MapObject => m_Node?.Get();

	public override string GetCaption()
	{
		StringBuilder stringBuilder = new StringBuilder("Set state of ");
		stringBuilder.Append((MapObject != null) ? MapObject.name : "<map object not set>");
		if (ChangeHidden)
		{
			stringBuilder.Append(": Hidden=").Append(Hidden);
		}
		if (ChangeRevealed)
		{
			stringBuilder.Append(ChangeHidden ? ", " : ": ").Append("Revealed=").Append(Revealed);
		}
		return stringBuilder.ToString();
	}

	public override string GetDescription()
	{
		return "Выставляет состояние объектов карты Процессии с блюпринтом '" + MapObject?.name + "': " + (ChangeHidden ? $"Hidden={Hidden} " : "") + (ChangeRevealed ? $"Revealed={Revealed}" : "");
	}

	protected override void RunAction()
	{
		BlueprintProcessionalMapObject mapObject = MapObject;
		if (mapObject == null)
		{
			Element.LogWarning("SetProcessionalMapObjectState: map object blueprint is not set");
			return;
		}
		if (!ChangeHidden && !ChangeRevealed)
		{
			Element.LogWarning("SetProcessionalMapObjectState: neither Hidden nor Revealed is set to change, the action does nothing");
			return;
		}
		int num = 0;
		foreach (ProcessionalMapObjectEntity item in Game.Instance.State.ProcessionalMapObjects.All)
		{
			if (item.Blueprint == mapObject)
			{
				bool? flag = (ChangeHidden ? new bool?(Hidden) : null);
				if (flag == true && Game.Instance.ProcessionalMapController.CurrentMapObject == item)
				{
					Element.LogWarning("SetProcessionalMapObjectState: refusing to hide '" + item.View?.name + "' — the ship is standing on it");
					flag = null;
				}
				bool? revealed = (ChangeRevealed ? new bool?(Revealed) : null);
				if (flag.HasValue || revealed.HasValue)
				{
					item.SetState(flag, revealed);
					num++;
				}
			}
		}
		if (num == 0)
		{
			Element.LogWarning("SetProcessionalMapObjectState: no loaded map object has blueprint '" + mapObject.name + "'");
		}
	}
}
