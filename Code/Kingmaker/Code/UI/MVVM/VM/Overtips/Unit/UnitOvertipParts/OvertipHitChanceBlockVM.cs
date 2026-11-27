using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.Common.UnitState;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.Common;
using Kingmaker.UI.SurfaceCombatHUD;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.StatefulRandom;
using Kingmaker.View.Mechanics.Entities;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Utility;
using Owlcat.Runtime.UniRx;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.Overtips.Unit.UnitOvertipParts;

public class OvertipHitChanceBlockVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, ICellAbilityHandler, ISubscriber, IUnitEquipmentHandler, ISubscriber<IMechanicEntity>, IUnitDirectHoverUIHandler, IAbilityTargetHoverUIHandler
{
	public readonly UnitState UnitState;

	public readonly ReactiveProperty<bool> HasHit = new ReactiveProperty<bool>(initialValue: false);

	public readonly ReactiveProperty<bool> IsCaster = new ReactiveProperty<bool>(initialValue: false);

	public readonly ReactiveProperty<float> HitChance = new ReactiveProperty<float>(0f);

	public readonly ReactiveProperty<bool> HitAlways = new ReactiveProperty<bool>(initialValue: false);

	public readonly ReactiveProperty<float> InitialHitChance = new ReactiveProperty<float>(0f);

	public readonly ReactiveProperty<int> BurstIndex = new ReactiveProperty<int>(0);

	public readonly AutoDisposingReactiveCollection<HitChanceEntityVM> BurstHitChancesCollection = new AutoDisposingReactiveCollection<HitChanceEntityVM>();

	public readonly ReactiveProperty<int> MinDamage = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<int> MaxDamage = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<bool> DamageHidden = new ReactiveProperty<bool>(initialValue: false);

	public bool CanDie;

	public readonly ReactiveProperty<bool> CanPush = new ReactiveProperty<bool>(initialValue: false);

	public readonly ReactiveProperty<float> DodgeChance = new ReactiveProperty<float>(0f);

	public readonly ReactiveProperty<float> ParryChance = new ReactiveProperty<float>(0f);

	public readonly ReactiveProperty<float> CoverChance = new ReactiveProperty<float>(0f);

	public readonly ReactiveProperty<float> EvasionChance = new ReactiveProperty<float>(0f);

	public readonly ReactiveProperty<float> BlockChance = new ReactiveProperty<float>(0f);

	public readonly ReactiveProperty<float> ProjectileRedirectionChance = new ReactiveProperty<float>(0f);

	public readonly ReactiveProperty<bool> ShieldEquipped = new ReactiveProperty<bool>(initialValue: false);

	public readonly ReactiveProperty<bool> HasWoundsCost = new ReactiveProperty<bool>(initialValue: false);

	public readonly BoolReactiveProperty IsVisibleTrigger = new BoolReactiveProperty();

	private ReactiveProperty<AbilityTargetUIData> m_AbilityTargetUIData = new ReactiveProperty<AbilityTargetUIData>();

	private MechanicEntity Unit => UnitState.Unit.MechanicEntity;

	private MechanicEntityUIWrapper UnitUIWrapper => UnitState.Unit;

	public OvertipHitChanceBlockVM(UnitState unitState)
	{
		UnitState = unitState;
		AddDisposable(EventBus.Subscribe(this));
		AddDisposable(UnitState.IsInCombat.CombineLatest(UnitState.IsVisibleForPlayer, UnitState.IsDeadOrUnconsciousIsDead, UnitState.Ability, UnitState.IsMouseOverUnit, UnitState.IsAoETarget, (bool isInCombat, bool isVisibleForPlayer, bool isDead, AbilityData ability, bool isHover, bool isAoETarget) => isInCombat && isVisibleForPlayer && !isDead && ability != null && (isHover || (isAoETarget && !UnitState.IsStarshipAttack.Value))).ObserveLastValueOnLateUpdate().Subscribe(delegate(bool value)
		{
			IsVisibleTrigger.Value = value;
		}));
		AddDisposable(IsVisibleTrigger.CombineLatest(m_AbilityTargetUIData, (bool visible, AbilityTargetUIData uiData) => visible).ObserveLastValueOnLateUpdate().Subscribe(OnVisibilityChanged));
		if (unitState.Unit.MechanicEntity.CanBeAttackedDirectly || unitState.Unit.IsDestructible)
		{
			AddDisposable(UnitState.Ability.Subscribe(delegate
			{
				UpdateSingleSelectedAbilityProperty();
			}));
		}
	}

	protected override void DisposeImplementation()
	{
		ClearProperties();
	}

	public void HandleCellAbility(List<AbilityTargetUIData> abilityTargets)
	{
		AbilityTargetUIData abilityTargetUIData = abilityTargets.FirstOrDefault((AbilityTargetUIData t) => t.Target == Unit);
		if (!(abilityTargetUIData == default(AbilityTargetUIData)) && !m_AbilityTargetUIData.Value.Equals(abilityTargetUIData))
		{
			m_AbilityTargetUIData.SetValueAndForceNotify(abilityTargetUIData);
		}
	}

	private void UpdateSingleSelectedAbilityProperty()
	{
		if (UnitState.IsInCombat.Value && !UnitState.IsDeadOrUnconsciousIsDead.Value && !(UnitState.Ability.Value == null) && (UnitState.Ability.Value.TargetAnchor == AbilityTargetAnchor.Unit || (UnitState.Ability.Value.TargetAnchor == AbilityTargetAnchor.Point && Unit.IsTargetableCover(UnitState.Ability.Value))) && !UnitState.Ability.Value.IsChainLighting() && !UnitState.Ability.Value.CanRedirect)
		{
			AbilityTargetUIData orCreate = AbilityTargetUIDataCache.Instance.GetOrCreate(UnitState.Ability.Value, Unit, Game.Instance.VirtualPositionController.GetDesiredPosition(UnitState.Ability.Value.Caster));
			m_AbilityTargetUIData.SetValueAndForceNotify(orCreate);
		}
	}

	private void OnVisibilityChanged(bool state)
	{
		if (!state)
		{
			ClearProperties();
			return;
		}
		bool flag = Unit.IsCoverUnderCursor(UnitState.Ability.Value, Game.Instance.ClickEventsController.WorldPosition);
		if ((UnitState.Unit.IsCover && !flag) || UnitState.Unit.IsDead)
		{
			ClearProperties();
		}
		else
		{
			UpdateProperties();
		}
	}

	private void UpdateProperties()
	{
		if (UnitState.Ability.Value == null || UnitState.Ability.Value?.Blueprint != m_AbilityTargetUIData.Value.Ability?.Blueprint)
		{
			ClearProperties();
			return;
		}
		ClearBurstHitChances();
		HasHit.Value = CalculateCanHit();
		IsCaster.Value = UnitState.IsCaster.Value;
		if (!HasHit.Value)
		{
			return;
		}
		HitAlways.Value = m_AbilityTargetUIData.Value.HitAlways;
		bool flag = m_AbilityTargetUIData.Value.MaxDamage > 0 && UIConfig.Instance.IsDamagePredictionHidden(Unit);
		CanDie = !flag && m_AbilityTargetUIData.Value.MaxDamage >= UnitUIWrapper.Health.HitPointsLeft + UnitUIWrapper.Health.TemporaryHitPoints;
		BurstIndex.Value = m_AbilityTargetUIData.Value.BurstIndex;
		HitChance.SetValueAndForceNotify(m_AbilityTargetUIData.Value.HitWithAvoidanceChance);
		InitialHitChance.Value = m_AbilityTargetUIData.Value.InitialHitChance;
		bool flag2 = m_AbilityTargetUIData.Value.IsAbilityRedirected || (UnitPredictionManager.Instance?.IsUnitIndirectPreviewTarget(Unit) ?? false);
		DamageHidden.Value = flag && !flag2;
		MinDamage.Value = ((!(flag2 || flag)) ? m_AbilityTargetUIData.Value.MinDamage : 0);
		MaxDamage.Value = ((!(flag2 || flag)) ? m_AbilityTargetUIData.Value.MaxDamage : 0);
		DodgeChance.Value = m_AbilityTargetUIData.Value.DodgeChance;
		ParryChance.Value = m_AbilityTargetUIData.Value.ParryChance;
		CoverChance.Value = m_AbilityTargetUIData.Value.CoverChance;
		EvasionChance.Value = m_AbilityTargetUIData.Value.EvasionChance;
		BlockChance.Value = m_AbilityTargetUIData.Value.BlockChance;
		ProjectileRedirectionChance.Value = m_AbilityTargetUIData.Value.ProjectileRedirectionChance;
		CanPush.Value = m_AbilityTargetUIData.Value.CanPush;
		if (m_AbilityTargetUIData.Value.BurstHitChances != null)
		{
			for (int i = 0; i < m_AbilityTargetUIData.Value.BurstHitChances.Count; i++)
			{
				HitChanceEntityVM hitChanceEntityVM = new HitChanceEntityVM(i, m_AbilityTargetUIData.Value.BurstHitChances[i], i == m_AbilityTargetUIData.Value.BurstHitChances.Count - 1);
				AddDisposable(hitChanceEntityVM);
				BurstHitChancesCollection.Add(hitChanceEntityVM);
			}
		}
	}

	private bool CalculateCanHit()
	{
		if (m_AbilityTargetUIData.Value.IsContourTarget)
		{
			return true;
		}
		bool flag = Unit.IsTargetableCover(UnitState.Ability.Value);
		if (!CanAoETarget(UnitState.Ability.Value.Blueprint.AoETargets) && !flag)
		{
			return false;
		}
		if (UnitState.Ability.Value.TargetAnchor == AbilityTargetAnchor.Owner)
		{
			return true;
		}
		ClickWithSelectedAbilityHandler selectedAbilityHandler = Game.Instance.SelectedAbilityHandler;
		TargetWrapper targetWrapper = ((selectedAbilityHandler.Ability != null) ? selectedAbilityHandler.GetTargetForDesiredPosition(Unit.View.gameObject, Game.Instance.ClickEventsController.WorldPosition) : ((TargetWrapper)Unit));
		bool flag2 = UnitPredictionManager.Instance?.IsUnitIndirectPreviewTarget(UnitState.Unit.MechanicEntity) ?? false;
		if (targetWrapper != null)
		{
			if (!flag2)
			{
				return UnitState.Ability.Value.CanTargetFromDesiredPosition(targetWrapper);
			}
			return true;
		}
		return false;
	}

	private void ClearProperties()
	{
		if (HasHit.Value)
		{
			HitAlways.Value = false;
			HitChance.Value = 0f;
			InitialHitChance.Value = 0f;
			BurstIndex.Value = 0;
			CanDie = false;
			MinDamage.Value = 0;
			MaxDamage.Value = 0;
			DamageHidden.Value = false;
			DodgeChance.Value = 0f;
			ParryChance.Value = 0f;
			CoverChance.Value = 0f;
			EvasionChance.Value = 0f;
			BlockChance.Value = 0f;
			ProjectileRedirectionChance.Value = 0f;
			CanPush.Value = false;
			HasHit.Value = false;
			ClearBurstHitChances();
		}
	}

	private void ClearBurstHitChances()
	{
		BurstHitChancesCollection.Clear();
	}

	private bool CanAoETarget(TargetType targetType)
	{
		switch (targetType)
		{
		case TargetType.Enemy:
			return UnitUIWrapper.IsPlayerEnemy;
		case TargetType.Ally:
			if (!UnitUIWrapper.IsPlayer)
			{
				return UnitUIWrapper.IsPlayerFaction;
			}
			return true;
		case TargetType.Any:
			return true;
		default:
			return false;
		}
	}

	public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
	{
		if (slot.Owner == Unit)
		{
			if (slot.HasItem && slot.Item.Blueprint.ItemType == ItemsItemType.Shield)
			{
				ShieldEquipped.Value = true;
			}
			else if (previousItem != null && previousItem.Blueprint.ItemType == ItemsItemType.Shield && ((slot.HasItem && slot.Item.Blueprint.ItemType != ItemsItemType.Shield) || !slot.HasItem))
			{
				ShieldEquipped.Value = false;
			}
		}
	}

	public void HandleHoverChange(AbstractUnitEntityView unitEntityView, bool isHover)
	{
		if (unitEntityView.GetSubscribingEntity().ToEntity() != Unit || !Unit.IsPlayerEnemy)
		{
			return;
		}
		PartInventory inventoryOptional = Unit.GetInventoryOptional();
		if (inventoryOptional == null)
		{
			return;
		}
		if (isHover)
		{
			if (inventoryOptional.Items.HasItem((ItemEntity i) => i.Blueprint.ItemType == ItemsItemType.Shield))
			{
				ShieldEquipped.Value = true;
			}
		}
		else
		{
			ShieldEquipped.Value = false;
		}
	}

	public void HandleAbilityTargetHover(AbilityData ability, bool hover)
	{
		if (!hover || ability.Caster != Unit || !(ability.ResourceLogic is AbilityResourceWounds abilityResourceWounds) || Unit.Facts.Contains((BlueprintUnitFact)abilityResourceWounds.HealInsteadOfDamageFact))
		{
			HasWoundsCost.Value = false;
			return;
		}
		using (ContextData<DisableStatefulRandomContext>.Request())
		{
			HasWoundsCost.Value = abilityResourceWounds.CalculateCost(ability) > 0;
		}
	}
}
