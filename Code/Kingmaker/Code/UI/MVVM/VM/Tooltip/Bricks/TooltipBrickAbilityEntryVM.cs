using System;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Templates;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.UI.MVVM;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;

public class TooltipBrickAbilityEntryVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable
{
	public readonly Sprite Icon;

	public readonly string Name;

	public readonly TooltipTemplateAbility Tooltip;

	public TooltipBrickAbilityEntryVM(BlueprintAbility ability, MechanicEntity caster)
	{
		Icon = ability.Icon.Or(UIConfig.Instance.UIIcons.DefaultAbilityIcon);
		Name = ability.Name;
		Tooltip = new TooltipTemplateAbility(ability, null, caster);
	}

	protected override void DisposeImplementation()
	{
	}
}
