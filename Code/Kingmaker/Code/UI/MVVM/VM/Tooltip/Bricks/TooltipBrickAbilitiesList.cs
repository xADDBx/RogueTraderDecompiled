using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Owlcat.Runtime.UI.Tooltips;

namespace Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;

public class TooltipBrickAbilitiesList : ITooltipBrick
{
	private readonly List<BlueprintAbility> m_Abilities;

	private readonly MechanicEntity m_Caster;

	public TooltipBrickAbilitiesList(List<BlueprintAbility> abilities, MechanicEntity caster = null)
	{
		m_Abilities = abilities;
		m_Caster = caster;
	}

	public TooltipBaseBrickVM GetVM()
	{
		return new TooltipBrickAbilitiesListVM(m_Abilities, m_Caster);
	}
}
