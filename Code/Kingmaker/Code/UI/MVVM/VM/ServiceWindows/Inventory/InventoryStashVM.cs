using System;
using Kingmaker.Code.UI.MVVM.VM.Loot;
using Kingmaker.Code.UI.MVVM.VM.Slots;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameCommands;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.Common;
using Kingmaker.UI.MVVM.VM.ServiceWindows.Inventory;
using Kingmaker.UnitLogic;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UniRx;
using UniRx;
using Warhammer.SpaceCombat.Blueprints;

namespace Kingmaker.Code.UI.MVVM.VM.ServiceWindows.Inventory;

public class InventoryStashVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IPartyEncumbranceHandler, ISubscriber, ISetInventorySorterHandler, IForceSortHandler, IWeaponSetChangedTooltipUpdateHandler
{
	public readonly SlotsGroupVM<ItemSlotVM> ItemSlotsGroup;

	public readonly SlotsGroupVM<InsertableLootSlotVM> InsertableSlotsGroup;

	public readonly IReadOnlyReactiveProperty<BaseUnitEntity> Unit;

	public readonly ItemsFilterVM ItemsFilter;

	public readonly EncumbranceVM EncumbranceVM;

	public readonly IReactiveProperty<long> Money = new ReactiveProperty<long>();

	public readonly InventoryDropZoneVM DropZoneVM;

	private ItemsCollection ItemsCollection => Game.Instance.Player.Inventory;

	public ReactiveProperty<ItemsSorterType> CurrentSorter => ItemsFilter.CurrentSorter;

	public ReactiveProperty<ItemsFilterType> CurrentFilter => ItemsFilter.CurrentFilter;

	public ItemSlotVM FirstEmptySlot => ItemSlotsGroup.VisibleCollection.FirstOrDefault((ItemSlotVM x) => !x.HasItem);

	public InventoryStashVM(bool inventory, Func<ItemEntity, bool> canInsertItem = null, IReadOnlyReactiveProperty<BaseUnitEntity> unit = null)
	{
		Unit = unit;
		if (canInsertItem == null)
		{
			AddDisposable(ItemSlotsGroup = new ItemSlotsGroupVM(ItemsCollection, inventory ? 6 : 9, inventory ? 120 : 81, sorter: Game.Instance.Player.UISettings.InventorySorter, filter: Game.Instance.Player.UISettings.InventoryFilter, showUnavailableItems: Game.Instance.Player.UISettings.ShowUnavailableItems, showSlotHoldItemsInSlots: false, type: ItemSlotsGroupType.Inventory, needMaximumLimit: false, maxSlots: 0, availabilityPredicate: null, showPredicate: (unit != null) ? new Func<ItemEntity, bool>(IsShownInCharacterInventory) : null));
			AddDisposable(ItemsFilter = new ItemsFilterVM(ItemSlotsGroup));
			if (Game.Instance.Player.UISettings.InventorySorter != 0)
			{
				ItemSlotsGroup.SortItems();
			}
			AddDisposable(ObservableExtensions.Subscribe(ItemSlotsGroup.CollectionChangedCommand, delegate
			{
				UpdateValues();
			}));
		}
		else
		{
			AddDisposable(InsertableSlotsGroup = new InsertableLootSlotsGroupVM(ItemsCollection, canInsertItem, 9, 81, sorter: Game.Instance.Player.UISettings.InventorySorter, filter: Game.Instance.Player.UISettings.InventoryFilter, showUnavailableItems: Game.Instance.Player.UISettings.ShowUnavailableItems));
			AddDisposable(ItemsFilter = new ItemsFilterVM(InsertableSlotsGroup));
			AddDisposable(ObservableExtensions.Subscribe(InsertableSlotsGroup.CollectionChangedCommand, delegate
			{
				UpdateValues();
			}));
		}
		AddDisposable(EncumbranceVM = new EncumbranceVM(EncumbranceHelper.GetPartyCarryingCapacity()));
		UpdateValues();
		AddDisposable(CurrentSorter.Subscribe(delegate(ItemsSorterType value)
		{
			if (Game.Instance.Player.UISettings.InventorySorter != value)
			{
				Game.Instance.GameCommandQueue.SetInventorySorter(value);
			}
		}));
		AddDisposable(ItemsFilter.ShowUnavailable.Subscribe(delegate(bool value)
		{
			Game.Instance.Player.UISettings.ShowUnavailableItems = value;
		}));
		AddDisposable(CurrentFilter.Subscribe(delegate(ItemsFilterType value)
		{
			Game.Instance.Player.UISettings.InventoryFilter = value;
		}));
		AddDisposable(DropZoneVM = new InventoryDropZoneVM(null));
		AddDisposable(EventBus.Subscribe(this));
	}

	protected override void DisposeImplementation()
	{
	}

	public void CollectionChanged()
	{
		ItemSlotsGroup?.UpdateVisibleCollection();
		InsertableSlotsGroup?.UpdateVisibleCollection();
	}

	public void ResetFilter()
	{
		ItemsFilter.ResetFilter();
	}

	private bool IsShownInCharacterInventory(ItemEntity item)
	{
		ItemsFilterType itemsFilterType = ItemSlotsGroup?.FilterType.Value ?? Game.Instance.Player.UISettings.InventoryFilter;
		if (item.Blueprint is BlueprintStarshipItem)
		{
			return itemsFilterType == ItemsFilterType.ShipNoFilter;
		}
		return true;
	}

	private void UpdateValues()
	{
		UpdateCapacity();
		UpdateGoldCoins();
	}

	private void UpdateCapacity()
	{
		EncumbranceVM.SetCapacity(EncumbranceHelper.GetPartyCarryingCapacity());
	}

	private void UpdateGoldCoins()
	{
		Money.Value = Game.Instance.Player.Money;
	}

	public void ChangePartyEncumbrance(Encumbrance prevEncumbrance)
	{
		UpdateCapacity();
	}

	void ISetInventorySorterHandler.HandleSetInventorySorter(ItemsSorterType sorterType)
	{
		if (CurrentSorter.Value != sorterType)
		{
			CurrentSorter.Value = sorterType;
		}
	}

	public void OnWeaponChangeTooltipUpdate()
	{
		DelayedInvoker.InvokeInFrames(delegate
		{
			ItemSlotsGroup.VisibleCollection.ForEach(delegate(ItemSlotVM s)
			{
				s.UpdateTooltips(force: true);
			});
		}, 2);
	}

	public void HandleForceSort()
	{
		ItemSlotsGroup.SortItems();
	}
}
