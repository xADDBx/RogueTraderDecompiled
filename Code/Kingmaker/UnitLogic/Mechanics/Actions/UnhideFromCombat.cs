using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands.Base;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("fef8c9d8c229517489c739e3b22b0cf1")]
public class UnhideFromCombat : ContextAction
{
	public override string GetCaption()
	{
		return "Unhide target unit from combat";
	}

	protected override void RunAction()
	{
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		if ((maybeCaster != null && maybeCaster.IsPreview) || !(base.Target.Entity is BaseUnitEntity baseUnitEntity))
		{
			return;
		}
		bool flag = !baseUnitEntity.IsInGame;
		if (flag)
		{
			baseUnitEntity.IsInGame = true;
			baseUnitEntity.Commands.InterruptAll((AbstractUnitCommand _) => true);
		}
		bool isDeadOrUnconscious = baseUnitEntity.LifeState.IsDeadOrUnconscious;
		bool flag2 = false;
		if (Game.Instance.TurnController.TurnBasedModeActive && !baseUnitEntity.IsInCombat && !isDeadOrUnconscious)
		{
			baseUnitEntity.CombatState.JoinCombat();
			flag2 = true;
		}
		if (!flag2 && flag && !isDeadOrUnconscious)
		{
			baseUnitEntity.SnapToGrid();
		}
	}
}
