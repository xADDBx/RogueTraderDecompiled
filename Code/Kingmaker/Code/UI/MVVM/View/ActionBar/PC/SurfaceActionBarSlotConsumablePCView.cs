using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.View.ServiceWindows.CargoManagement.Components;
using Kingmaker.Code.UI.MVVM.VM.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UI.Common;
using Owlcat.Runtime.UniRx;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Kingmaker.Code.UI.MVVM.View.ActionBar.PC;

public class SurfaceActionBarSlotConsumablePCView : SurfaceActionBarSlotConsumableView, IItemDropZone
{
	[Header("PCSlot")]
	[SerializeField]
	private ActionBarSlotPCView m_SlotPCView;

	public bool Interactable
	{
		get
		{
			if (base.ViewModel != null && base.ViewModel.IsEmpty.Value)
			{
				return QuickSlotReloadHelper.IsReloadAllowed(base.ViewModel.MechanicActionBarSlot?.Unit);
			}
			return false;
		}
	}

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		m_SlotPCView.Bind(base.ViewModel);
		AddDisposable(this.OnDropAsObservable().Subscribe(delegate(PointerEventData eventData)
		{
			EventBus.RaiseEvent(delegate(IDragDropEventUIHandler h)
			{
				h.OnDrop(eventData, base.gameObject);
			});
		}));
	}

	public void TryDropItem(ItemSlotVM itemVM)
	{
		QuickSlotReloadHelper.TryPutToQuickSlot(base.ViewModel.MechanicActionBarSlot?.Unit, base.ViewModel.Index, itemVM?.ItemEntity);
	}

	public void SetKeyBinding(int index)
	{
		m_SlotPCView.SetKeyBinding(index);
	}

	public override void SetTooltipCustomPosition(RectTransform rectTransform, List<Vector2> pivots = null)
	{
		m_SlotPCView.SetTooltipCustomPosition(rectTransform, pivots);
	}
}
