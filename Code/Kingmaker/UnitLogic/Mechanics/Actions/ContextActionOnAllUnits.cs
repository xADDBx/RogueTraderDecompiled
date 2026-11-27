using System.Linq;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("a288564ea9957de4e8c9589f1b562f92")]
public class ContextActionOnAllUnits : ContextAction
{
	[SerializeField]
	private RestrictionCalculator m_Restrictions = new RestrictionCalculator();

	public bool IncludeNotInGame;

	public bool IncludeDead;

	public ActionList Actions;

	public override string GetCaption()
	{
		return "Run actions on all units (filtered by restrictions)";
	}

	protected override void RunAction()
	{
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		if (maybeCaster != null && maybeCaster.IsPreview)
		{
			return;
		}
		foreach (BaseUnitEntity item in (from unit in Game.Instance.State.AllBaseUnits.All.Concat(Game.Instance.State.UnitsAwaitingSpawn<BaseUnitEntity>())
			where !unit.IsPreviewUnit && (IncludeNotInGame || unit.IsInGame) && (IncludeDead || !unit.LifeState.IsDeadOrUnconscious) && m_Restrictions.IsPassed(base.Context, unit)
			select unit).ToList())
		{
			using (base.Context.GetDataScope(item.ToITargetWrapper()))
			{
				Actions.Run();
			}
		}
	}
}
