using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[KDB("Применяет эффект указанной абилки к цели этого действия через тот же шаг «эффект лёг по попаданию», что и в\r\nпайплайне каста, но БЕЗ самого каста. В отличие от ContextActionCastSpell не поднимает RulePerformAbility и не\r\nзапускает процесс исполнения абилки: вызывает только IApplyAbilityEffectHandler, без FX/анимации/триггеров\r\nкаста/AP/кулдауна. Эффект исполняется в собственном контексте абилки, поэтому нанесённый урон несёт identity этой\r\nабилки. Удобно прогонять эффект (напр. урон) повторно без повторного входа в обработчики процесса исполнения.")]
[TypeId("ae21c5b6450fa634a9ae58efd3fc12b0")]
public class ContextActionDeliverAbilityEffect : ContextAction
{
	[KDB("Абилка, эффект которой применяется к цели (без каста).")]
	[SerializeField]
	private BlueprintAbilityReference m_Ability;

	public BlueprintAbility Ability => m_Ability?.Get();

	public override string GetCaption()
	{
		return $"Deliver ability effect (no cast): {Ability}";
	}

	protected override void RunAction()
	{
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		if (maybeCaster == null)
		{
			Element.LogError(this, "Caster is missing");
		}
		else if (Ability != null && base.Target?.Entity != null)
		{
			AbilityExecutionProcess.ApplyEffectHit(maybeCaster, Ability, base.Target);
		}
	}
}
