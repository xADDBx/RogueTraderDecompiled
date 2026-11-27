using System;
using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.VM.Slots;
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
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.ActionBar.Surface;

public class SurfaceActionBarReloadGrenadesVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IUnitEquipmentHandler, ISubscriber<IMechanicEntity>, ISubscriber, IInventoryChangedHandler, ITransferItemHandler
{
	public readonly List<ItemSlotVM> Slots = new List<ItemSlotVM>();

	public readonly ReactiveCommand SlotsUpdated = new ReactiveCommand();

	public readonly ReactiveCommand CloseRequested = new ReactiveCommand();

	public EntityRef<BaseUnitEntity> Unit;

	private bool m_IsShown;

	public SurfaceActionBarReloadGrenadesVM()
	{
		AddDisposable(EventBus.Subscribe(this));
	}

	protected override void DisposeImplementation()
	{
		ClearSlots();
	}

	public void SetUnit(EntityRef<BaseUnitEntity> unit)
	{
		Unit = unit;
		Refresh();
	}

	public void SetShown(bool value)
	{
		if (m_IsShown != value)
		{
			m_IsShown = value;
			if (m_IsShown)
			{
				Refresh();
			}
			else
			{
				ClearSlots();
			}
		}
	}

	public void Refresh()
	{
		if (!m_IsShown)
		{
			return;
		}
		ClearSlots();
		int num = 0;
		foreach (ItemEntity stashGrenade in GrenadeBeltHelper.GetStashGrenades(Unit.Entity))
		{
			Slots.Add(new ItemSlotVM(stashGrenade, num, null, compareEnabled: false));
			num++;
		}
		SlotsUpdated.Execute();
	}

	public bool TryPutToFirstFreeQuickSlot(ItemEntity item)
	{
		return QuickSlotReloadHelper.TryPutToFirstFreeQuickSlot(Unit.Entity, item);
	}

	private void ClearSlots()
	{
		Slots.ForEach(delegate(ItemSlotVM slot)
		{
			slot.Dispose();
		});
		Slots.Clear();
	}

	private void RefreshOnMechanicsChange()
	{
		if (!LoadingProcess.Instance.IsLoadingInProcess)
		{
			Refresh();
		}
	}

	public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
	{
		if (slot.Owner == Unit.Entity)
		{
			RefreshOnMechanicsChange();
		}
	}

	public void HandleSetItem(ItemEntity item, int oldIndex)
	{
		RefreshOnMechanicsChange();
	}

	public void HandleUpdateItem(ItemEntity item, ItemsCollection collection, int index)
	{
		RefreshOnMechanicsChange();
	}

	public void HandleRemoveItem(ItemEntity item, ItemsCollection from, int oldIndex)
	{
		RefreshOnMechanicsChange();
	}

	public void HandleTransferItem(ItemsCollection from, ItemsCollection to)
	{
		RefreshOnMechanicsChange();
	}
}
