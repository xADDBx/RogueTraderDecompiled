using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[TypeId("28cafd8eefd281b489178207020d21dd")]
public class SetVeilThickness : GameAction
{
	[Min(0f)]
	public int Value;

	public override string GetCaption()
	{
		return $"Set veil thickness to {Value}";
	}

	public override string GetDescription()
	{
		return $"Выставляет толщину Завесы в текущей зоне ровно в {Value}. " + "Вне боя значение держится до следующего входа в бой или выхода из него.";
	}

	protected override void RunAction()
	{
		Game.Instance.TurnController.VeilThicknessCounter.Value = Value;
	}
}
