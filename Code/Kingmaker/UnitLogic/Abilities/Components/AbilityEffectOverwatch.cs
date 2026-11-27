using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.EntitySystem.Properties;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.QA;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.Attributes;
using Kingmaker.View.Covers;
using Kingmaker.Visual.Animation.Kingmaker;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components;

[AllowedOn(typeof(BlueprintBuff))]
[KDB("Режим овервотча: пока бафф висит, владелец стреляет по врагам, которые двигаются в зоне или применяют в ней абилку. Ранги баффа — это запас выстрелов: каждый выстрел снимает ранг, последний снимает бафф и заканчивает режим.\nЗону компонент спавнит сам на касте, из ареа-эффекта, объявленного компонентом AbilityAoEPatternFromAreaEffect на абилке, и гасит её вместе с баффом. Форму зоне задаёт тот же паттерн, что рисовал прицел: от владельца, а не от точки клика. Радиус зоны рантаймовый — дальность оружия владельца, авторский радиус в блюпринте зоны игнорируется. Зона ещё и обрезается по этой дальности (галка ClipPatternToAbilityRange на зоне): у конуса углы дальше его длины, и по такой клетке выстрел уже невозможен.\nРежим также заканчивается сам: на старте хода владельца, при любой его команде в его ход кроме реакций, при его перемещении вне его хода (уворот от атаки по площади тоже считается), при потере сознания, при принудительном смещении с клетки и при выходе из пошагового режима. Атака, которую игра сама ставит владельцу вне его хода (например, дополнительная атака таланта за убийство), режим не снимает.\nНа юните может быть только один овервотч-режим. Если второй бафф вешается на юнита, у которого режим уже включён, второй бафф снимается сам и пишет ошибку в лог: зона у юнита хранится одна, и второй режим затёр бы зону первого.")]
[TypeId("0966a95df3bfa574e855a652cc54afa2")]
public class AbilityEffectOverwatch : UnitBuffComponentDelegate, IUnitCommandStartHandler, ISubscriber<IMechanicEntity>, ISubscriber, ITurnStartHandler, ITurnBasedModeHandler, IUnitLifeStateChanged, ISubscriber<IAbstractUnitEntity>, IEntityPositionChangedHandler, ISubscriber<IEntity>, IHashable
{
	[KDB("Чем именно стреляет овервотч. Абилка ищется на владельце в момент выстрела.")]
	[SerializeField]
	[HideIf("UseFirstWeaponAbility")]
	private BlueprintAbilityReference m_AbilityOnTrigger;

	[KDB("Стрелять первой абилкой оружия в основной руке вместо указанной.")]
	public bool UseFirstWeaponAbility;

	[KDB("Дополнительные условия на цель выстрела, поверх «враг и находится в зоне».")]
	public RestrictionCalculator TargetRestrictions = new RestrictionCalculator();

	[CanBeNull]
	public BlueprintAbility AbilityOnTrigger => m_AbilityOnTrigger?.Get();

	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<PartOverwatch>().Register(this);
	}

	protected override void OnActivate()
	{
		if (base.IsReapplying)
		{
			return;
		}
		if (!base.Owner.GetOrCreate<PartOverwatch>().Register(this))
		{
			PFLog.Default.ErrorWithReport($"Unit '{base.Owner}' is already in an overwatch mode, and only one per unit is supported.");
			base.Buff?.Remove();
			return;
		}
		AbilityExecutionContext abilityExecutionContext = base.Fact.MaybeContext?.SourceAbilityContext;
		if (abilityExecutionContext?.Ability == null)
		{
			PFLog.Default.Error("Ability for overwatch is missing");
			base.Buff?.Remove();
			return;
		}
		if (((!UseFirstWeaponAbility) ? base.Owner.Facts.Get<Ability>(AbilityOnTrigger) : base.Owner.GetFirstWeapon()?.Abilities.FirstOrDefault()) == null)
		{
			PFLog.Default.ErrorWithReport("Ability for overwatch trigger is missing");
			base.Buff?.Remove();
			return;
		}
		BlueprintAbilityAreaEffect zoneAreaEffect = GetZoneAreaEffect(abilityExecutionContext.Ability.Blueprint);
		if (zoneAreaEffect == null)
		{
			PFLog.Default.ErrorWithReport($"Overwatch ability '{abilityExecutionContext.Ability}' declares no area effect, so the mode has no geometry. " + "An AbilityAoEPatternFromAreaEffect component with an area effect in it is expected.");
			base.Buff?.Remove();
			return;
		}
		OrientedPatternData pattern = abilityExecutionContext.Pattern;
		if (pattern.IsEmpty || pattern.ApplicationNode == null)
		{
			PFLog.Default.ErrorWithReport($"Overwatch ability '{abilityExecutionContext.Ability}' produced an empty pattern, so the mode has no geometry.");
			base.Buff?.Remove();
			return;
		}
		AreaEffectEntity areaEffectEntity = AreaEffectsController.Spawn(abilityExecutionContext, zoneAreaEffect, pattern.ApplicationNode.Vector3Position, null, new OverrideAreaEffectPatternData(pattern, overridePatternWithAttackPattern: true));
		if (areaEffectEntity == null)
		{
			PFLog.Default.ErrorWithReport("Failed to spawn the overwatch zone '" + zoneAreaEffect.name + "'");
			base.Buff?.Remove();
		}
		else
		{
			base.Owner.GetOrCreate<PartOverwatch>().SetZone(areaEffectEntity);
		}
	}

	protected override void OnDeactivate()
	{
		if (base.IsReapplying)
		{
			return;
		}
		PartOverwatch optional = base.Owner.GetOptional<PartOverwatch>();
		if (optional != null && optional.Unregister(this))
		{
			AreaEffectEntity zone = optional.Zone;
			if (zone != null && !zone.IsDisposed)
			{
				zone.ForceEnd();
			}
			base.Owner.Remove<PartOverwatch>();
		}
	}

	public bool IsTargetAllowed([NotNull] AreaEffectEntity zone, [NotNull] BaseUnitEntity target)
	{
		AbilityData abilityData = zone.Context?.SourceAbilityContext?.Ability;
		if (!(abilityData == null))
		{
			return TargetRestrictions.IsPassed(new PropertyContext(abilityData, target));
		}
		return true;
	}

	[CanBeNull]
	public AbilityData GetAbilityOnTrigger([NotNull] BaseUnitEntity owner)
	{
		if (!UseFirstWeaponAbility)
		{
			return owner.Facts.Get<Ability>(AbilityOnTrigger)?.Data;
		}
		return owner.GetFirstWeapon()?.Abilities.FirstOrDefault()?.Data;
	}

	public bool TrySpendStoredShot([NotNull] BaseUnitEntity owner)
	{
		if (base.OwnerBlueprint is BlueprintBuff blueprint)
		{
			Buff buff = owner.Buffs.GetBuff(blueprint);
			if (buff != null && buff.Rank > 0)
			{
				buff.RemoveRank();
				return true;
			}
		}
		return false;
	}

	public void ReconcileAimPose([NotNull] BaseUnitEntity owner)
	{
		if (!(base.OwnerBlueprint is BlueprintBuff blueprint))
		{
			return;
		}
		Buff buff = owner.Buffs.GetBuff(blueprint);
		if (buff == null || buff.GetComponent<PlayLoopAnimationByBuff>() == null)
		{
			return;
		}
		UnitAnimationManager manager = owner.MaybeAnimationManager;
		if (manager == null)
		{
			return;
		}
		bool num = manager.CoverType == LosCalculations.CoverType.None;
		bool hasLiveBuffLoopAction = manager.HasLiveBuffLoopAction;
		if (num)
		{
			if (!hasLiveBuffLoopAction && manager.CanRunIdleAction())
			{
				buff.CallComponents(delegate(PlayLoopAnimationByBuff playLoop)
				{
					playLoop.TryRequeueAction(manager);
				});
			}
		}
		else if (hasLiveBuffLoopAction)
		{
			buff.CallComponents(delegate(PlayLoopAnimationByBuff playLoop)
			{
				playLoop.TryResetAction(manager);
			});
		}
	}

	public void HandleUnitCommandDidStart(AbstractUnitCommand command)
	{
		if (command.Executor == base.Owner && !(command is UnitOverwatchAttack) && !(command is UnitAttackOfOpportunity) && (Game.Instance.TurnController.CurrentUnit == base.Owner || command.IsMoveUnit))
		{
			base.Buff?.Remove();
		}
	}

	public void HandleUnitStartTurn(bool isTurnBased)
	{
		if (EventInvokerExtensions.MechanicEntity == base.Owner)
		{
			base.Buff?.Remove();
		}
	}

	public void HandleTurnBasedModeSwitched(bool isTurnBased)
	{
		if (!isTurnBased)
		{
			base.Buff?.Remove();
		}
	}

	public void HandleUnitLifeStateChanged(UnitLifeState prevLifeState)
	{
		if (EventInvokerExtensions.MechanicEntity == base.Owner && !base.Owner.LifeState.IsConscious)
		{
			base.Buff?.Remove();
		}
	}

	public void HandleEntityPositionChanged()
	{
		if (EventInvokerExtensions.Entity == base.Owner && IsForcedOutOfItsCell(base.Owner))
		{
			base.Buff?.Remove();
		}
	}

	private static bool IsForcedOutOfItsCell(BaseUnitEntity unit)
	{
		if (unit.GetOptional<UnitPartForceMove>()?.Active == null)
		{
			return unit.GetOptional<UnitPartJump>()?.Active != null;
		}
		return true;
	}

	[CanBeNull]
	public static BlueprintAbilityAreaEffect GetZoneAreaEffect([CanBeNull] BlueprintAbility ability)
	{
		return ability?.GetComponent<AbilityAoEPatternFromAreaEffect>()?.AreaEffect;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
