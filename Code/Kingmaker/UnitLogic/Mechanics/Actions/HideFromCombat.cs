using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands.Base;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("01c44210679e6bf4e8894b6c97576f9f")]
public class HideFromCombat : ContextAction
{
	public override string GetCaption()
	{
		return "Hide target unit from combat";
	}

	protected override void RunAction()
	{
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		if ((maybeCaster == null || !maybeCaster.IsPreview) && base.Target.Entity is BaseUnitEntity { IsInGame: not false } baseUnitEntity && !baseUnitEntity.LifeState.IsDeadOrUnconscious)
		{
			baseUnitEntity.IsInGame = false;
			baseUnitEntity.Commands.InterruptAll((AbstractUnitCommand _) => true);
		}
	}
}
