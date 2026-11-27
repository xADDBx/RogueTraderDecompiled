using JetBrains.Annotations;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[KDB("Стреляет следующей гранатой с пояса (быстрые слоты) в цель этого действия и тратит её. Паттерн, урон\r\nи эффекты у выстрела гранатные; дальность и стоимость задаёт абилка гранатомёта, а собственные дальность, цена\r\nи трата синих очков гранаты не применяются. ВНИМАНИЕ: граната, настроенная завершать ход, завершит его и при\r\nвыстреле из ствола. Если гранат на поясе нет, действие ничего не делает.")]
[TypeId("68b0cd43392f0a3469bce48f6c48da62")]
public class ContextActionShootGrenadeFromBelt : ContextAction, IDamagePredictingAction
{
	public override string GetCaption()
	{
		return "Shoot the next grenade from the caster's belt";
	}

	protected override void RunAction()
	{
		if (!(base.Caster is BaseUnitEntity caster))
		{
			PFLog.Actions.Log(this, "Caster is not a unit");
			return;
		}
		AbilityData abilityData = CreateGrenadeShot(caster, base.AbilityContext?.Ability.Weapon);
		if (!(abilityData == null))
		{
			RulePerformAbility rulePerformAbility = new RulePerformAbility(abilityData, base.Target)
			{
				IgnoreCooldown = true,
				ForceFreeAction = true,
				IsCutscene = true
			};
			if (base.AbilityContext != null)
			{
				rulePerformAbility.Context.AttachToParentCast(base.AbilityContext);
			}
			rulePerformAbility.Context.DoNotClearMovementPoints = true;
			Rulebook.Trigger(rulePerformAbility);
			rulePerformAbility.Context.RewindActionIndex();
			if (rulePerformAbility.Result != null)
			{
				abilityData.RollAndTrySpend();
			}
		}
	}

	public DamagePredictionData GetDamagePrediction([NotNull] AbilityExecutionContext context, [CanBeNull] MechanicEntity target, Vector3 casterPosition)
	{
		if (!(context.Caster is BaseUnitEntity caster))
		{
			return null;
		}
		return CreateGrenadeShot(caster, context.Ability.Weapon)?.GetDamagePrediction(target, casterPosition);
	}

	[CanBeNull]
	private static AbilityData CreateGrenadeShot([NotNull] BaseUnitEntity caster, [CanBeNull] ItemEntityWeapon launcher)
	{
		ItemEntityUsable firstGrenade = GrenadeBeltHelper.GetFirstGrenade(caster);
		BlueprintAbility grenadeAbility = GrenadeBeltHelper.GetGrenadeAbility(firstGrenade);
		if (grenadeAbility == null)
		{
			return null;
		}
		return new AbilityData(grenadeAbility, caster)
		{
			OverrideSourceItem = firstGrenade,
			LaunchedFromWeapon = launcher
		};
	}
}
