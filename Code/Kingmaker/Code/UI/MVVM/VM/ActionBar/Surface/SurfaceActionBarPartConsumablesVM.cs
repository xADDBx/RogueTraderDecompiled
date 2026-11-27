using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.Slots;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.Common;
using Kingmaker.UI.Models.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Visual.Critters;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.ActionBar.Surface;

public class SurfaceActionBarPartConsumablesVM : SurfaceActionBarBasePartVM, IActionBarPartConsumablesHandler, ISubscriber, IUnitEquipmentHandler, ISubscriber<IMechanicEntity>, ICanAccessServiceWindowsHandler, ICanAccessSelectedWindowsHandler, IInventoryChangedHandler, ITransferItemHandler, IPartyCombatHandler, ITurnStartHandler, ITurnEndHandler, IContinueTurnHandler, IInterruptTurnStartHandler, IInterruptTurnEndHandler, IInterruptTurnContinueHandler, ITurnBasedModeHandler, IUnitCommandStartHandler, IUnitActiveEquipmentSetHandler, ISubscriber<IBaseUnitEntity>
{
	public readonly List<ActionBarSlotVM> Slots = new List<ActionBarSlotVM>();

	public readonly ReactiveCommand CheckServiceWindowsBlocked = new ReactiveCommand();

	public readonly BoolReactiveProperty CanReloadGrenades = new BoolReactiveProperty();

	public readonly BoolReactiveProperty IsGrenadeReloadExpanded = new BoolReactiveProperty();

	public readonly SurfaceActionBarReloadGrenadesVM ReloadGrenades;

	public readonly ReactiveCommand NoGrenadesAlert = new ReactiveCommand();

	private const int MaxQuickSlotCount = 4;

	private EntityRef<BaseUnitEntity> m_ReloadWindowOwner;

	private bool m_WindowShouldBeShown;

	public SurfaceActionBarPartConsumablesVM()
	{
		AddDisposable(ReloadGrenades = new SurfaceActionBarReloadGrenadesVM());
		AddDisposable(IsGrenadeReloadExpanded.Subscribe(ReloadGrenades.SetShown));
		AddDisposable(IsGrenadeReloadExpanded.Subscribe(delegate(bool isExpanded)
		{
			if (!isExpanded && m_WindowShouldBeShown)
			{
				m_ReloadWindowOwner = default(EntityRef<BaseUnitEntity>);
			}
		}));
		AddDisposable(EventBus.Subscribe(this));
	}

	protected override void OnUnitChanged()
	{
		ClearSlots();
		if (Unit.Entity == null)
		{
			return;
		}
		for (int i = 0; i < 4; i++)
		{
			UsableSlot quickSlot = Unit.Entity.Body.QuickSlots.ElementAtOrDefault(i);
			if (quickSlot == null)
			{
				continue;
			}
			if (!quickSlot.HasItem)
			{
				Slots.Add(new ActionBarSlotVM(new MechanicActionBarSlotEmpty
				{
					Unit = Unit
				}, i));
				continue;
			}
			if (quickSlot.Item.IsFamiliarItem())
			{
				Slots.Add(new ActionBarSlotVM(new MechanicActionBarSlotItem
				{
					Item = quickSlot.Item,
					Unit = Unit
				}, i));
				continue;
			}
			Ability ability = Unit.Entity.Abilities.Enumerable.FirstOrDefault((Ability a) => a.SourceItem == quickSlot.Item);
			if (ability != null)
			{
				Slots.Add(new ActionBarSlotVM(new MechanicActionBarSlotItem
				{
					Item = quickSlot.Item,
					Ability = ability,
					Unit = Unit
				}, i));
			}
			else
			{
				Slots.Add(new ActionBarSlotVM(new MechanicActionBarSlotEmpty
				{
					Unit = Unit
				}, i));
			}
		}
		ReloadGrenades.SetUnit(Unit);
		RefreshCanReloadGrenades();
	}

	protected override void ClearSlots()
	{
		Slots.ForEach(delegate(ActionBarSlotVM slot)
		{
			slot.Dispose();
		});
		Slots.Clear();
		RefreshCanReloadGrenades();
	}

	private void RefreshCanReloadGrenades()
	{
		BaseUnitEntity entity = Unit.Entity;
		CanReloadGrenades.Value = QuickSlotReloadHelper.CanReload(entity);
		BaseUnitEntity entity2 = m_ReloadWindowOwner.Entity;
		if (entity2 != null && !QuickSlotReloadHelper.HasSomethingToReload(entity2))
		{
			CloseReloadWindow();
		}
		else
		{
			RefreshReloadWindowShown();
		}
	}

	private void CloseReloadWindow()
	{
		m_ReloadWindowOwner = default(EntityRef<BaseUnitEntity>);
		RefreshReloadWindowShown();
	}

	private void RefreshReloadWindowShown()
	{
		BaseUnitEntity entity = m_ReloadWindowOwner.Entity;
		m_WindowShouldBeShown = entity != null && entity == Unit.Entity && QuickSlotReloadHelper.IsReloadAllowed(entity);
		IsGrenadeReloadExpanded.Value = m_WindowShouldBeShown;
	}

	public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
	{
		if (LoadingProcess.Instance.IsLoadingInProcess)
		{
			return;
		}
		if (slot.Owner != Unit.Entity)
		{
			if (slot.Owner == m_ReloadWindowOwner.Entity)
			{
				RefreshCanReloadGrenades();
			}
		}
		else
		{
			OnUnitChanged();
			UnitChanged.Execute();
		}
	}

	public void HandleSetItem(ItemEntity item, int oldIndex)
	{
		RefreshCanReloadGrenadesOnStashChange();
	}

	public void HandleUpdateItem(ItemEntity item, ItemsCollection collection, int index)
	{
		RefreshCanReloadGrenadesOnStashChange();
	}

	public void HandleRemoveItem(ItemEntity item, ItemsCollection from, int oldIndex)
	{
		RefreshCanReloadGrenadesOnStashChange();
	}

	public void HandleTransferItem(ItemsCollection from, ItemsCollection to)
	{
		RefreshCanReloadGrenadesOnStashChange();
	}

	public void HandleOpenGrenadeReload(BaseUnitEntity unit)
	{
		if (unit != null && QuickSlotReloadHelper.CanReload(unit))
		{
			m_ReloadWindowOwner = unit;
			RefreshReloadWindowShown();
		}
	}

	public void HandleOfferGrenadeReload(BaseUnitEntity unit)
	{
		BaseUnitEntity entity = m_ReloadWindowOwner.Entity;
		if (entity == null || entity == unit || !QuickSlotReloadHelper.HasSomethingToReload(entity))
		{
			HandleOpenGrenadeReload(unit);
		}
	}

	public void HandleNoGrenadesOnBelt(BaseUnitEntity unit)
	{
		if (unit != null && unit == Unit.Entity)
		{
			NoGrenadesAlert.Execute();
		}
	}

	public void HandleUnitCommandDidStart(AbstractUnitCommand command)
	{
		if (command.Executor != m_ReloadWindowOwner.Entity)
		{
			return;
		}
		UnitUseAbility unitUseAbility = command as UnitUseAbility;
		AbilityData abilityData = unitUseAbility?.Ability ?? (command as UnitAttackOfOpportunity)?.Ability;
		if (!(abilityData == null) && abilityData.Blueprint != UIConfig.Instance.GrenadeLauncherReloadAbility)
		{
			bool flag = QuickSlotReloadHelper.FeedsFromBelt(abilityData.Weapon) || GrenadeBeltHelper.IsGrenade(abilityData.SourceItem);
			if ((unitUseAbility != null) ? (abilityData.Blueprint.IsWeaponAbility || abilityData.Weapon != null || flag) : flag)
			{
				CloseReloadWindow();
			}
		}
	}

	public void HandleUnitChangeActiveEquipmentSet()
	{
		RefreshCanReloadGrenades();
	}

	public void HandlePartyCombatStateChanged(bool inCombat)
	{
		EndReloadOnCombatBoundary();
	}

	public void HandleUnitStartTurn(bool isTurnBased)
	{
		RefreshCanReloadGrenades();
	}

	public void HandleUnitEndTurn(bool isTurnBased)
	{
		EndReloadIfOwnersTurnIsOver();
	}

	public void HandleUnitStartInterruptTurn(InterruptionData interruptionData)
	{
		RefreshCanReloadGrenades();
	}

	public void HandleUnitContinueTurn(bool isTurnBased)
	{
		RefreshCanReloadGrenades();
	}

	public void HandleUnitContinueInterruptTurn()
	{
		RefreshCanReloadGrenades();
	}

	public void HandleUnitEndInterruptTurn()
	{
		EndReloadIfOwnersTurnIsOver();
	}

	private void EndReloadIfOwnersTurnIsOver()
	{
		BaseUnitEntity entity = m_ReloadWindowOwner.Entity;
		if (entity != null && Game.Instance.TurnController.CurrentUnit == entity)
		{
			m_ReloadWindowOwner = default(EntityRef<BaseUnitEntity>);
		}
		RefreshCanReloadGrenades();
	}

	public void HandleTurnBasedModeSwitched(bool isTurnBased)
	{
		EndReloadOnCombatBoundary();
	}

	private void EndReloadOnCombatBoundary()
	{
		m_ReloadWindowOwner = default(EntityRef<BaseUnitEntity>);
		RefreshCanReloadGrenades();
	}

	private void RefreshCanReloadGrenadesOnStashChange()
	{
		if (!LoadingProcess.Instance.IsLoadingInProcess)
		{
			RefreshCanReloadGrenades();
		}
	}

	public void HandleServiceWindowsBlocked()
	{
		CheckServiceWindowsBlocked.Execute();
	}

	public void HandleSelectedWindowsBlocked()
	{
		CheckServiceWindowsBlocked.Execute();
	}
}
