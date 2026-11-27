using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Owlcat.Runtime.UI.Tooltips;
using Owlcat.Runtime.UI.Utility;

namespace Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;

public class TooltipBrickAbilitiesListVM : TooltipBaseBrickVM
{
	public readonly AutoDisposingList<TooltipBrickAbilityEntryVM> Abilities = new AutoDisposingList<TooltipBrickAbilityEntryVM>();

	public TooltipBrickAbilitiesListVM(List<BlueprintAbility> abilities, MechanicEntity caster)
	{
		if (abilities == null)
		{
			return;
		}
		foreach (BlueprintAbility ability in abilities)
		{
			if (ability != null)
			{
				TooltipBrickAbilityEntryVM tooltipBrickAbilityEntryVM = new TooltipBrickAbilityEntryVM(ability, caster);
				Abilities.Add(tooltipBrickAbilityEntryVM);
				AddDisposable(tooltipBrickAbilityEntryVM);
			}
		}
	}

	protected override void DisposeImplementation()
	{
		base.DisposeImplementation();
		Abilities.Clear();
	}
}
