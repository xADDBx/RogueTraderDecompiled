using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Code.UI.MVVM.VM.ActionBar.Surface;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("cc1703f284a371341a10dc5d4f585c9e")]
public class ContextActionOpenGrenadeReloadWindow : ContextAction
{
	public override string GetCaption()
	{
		return "Open the grenade reload window";
	}

	protected override void RunAction()
	{
		MechanicEntity mechanicEntity = base.Target?.Entity;
		BaseUnitEntity unit = mechanicEntity as BaseUnitEntity;
		if (unit != null && !unit.IsPreview)
		{
			EventBus.RaiseEvent(delegate(IActionBarPartConsumablesHandler h)
			{
				h.HandleOfferGrenadeReload(unit);
			});
		}
	}
}
