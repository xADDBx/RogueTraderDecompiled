using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.View.Loot.PC;
using Kingmaker.Code.UI.MVVM.View.Slots;
using Kingmaker.Code.UI.MVVM.VM.ActionBar.Surface;
using Kingmaker.Code.UI.MVVM.VM.Slots;
using Kingmaker.UI.Common;
using Kingmaker.UI.InputSystems;
using Kingmaker.UI.Sound;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Utility;
using Owlcat.Runtime.UniRx;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ActionBar.PC;

public class SurfaceActionBarReloadGrenadesPCView : ViewBase<SurfaceActionBarReloadGrenadesVM>
{
	[SerializeField]
	private WidgetListMVVM m_WidgetList;

	[SerializeField]
	private LootInventorySlotPCView m_SlotPrefab;

	[SerializeField]
	private OwlcatButton m_CloseButton;

	protected override void BindViewImplementation()
	{
		AddDisposable(base.ViewModel.SlotsUpdated.Subscribe(DrawEntries));
		UISounds.Instance.SetClickAndHoverSound(m_CloseButton, UISounds.ButtonSoundsEnum.PlastickSound);
		AddDisposable(ObservableExtensions.Subscribe(m_CloseButton.OnLeftClickAsObservable(), delegate
		{
			base.ViewModel.CloseRequested.Execute();
		}));
		AddDisposable(EscHotkeyManager.Instance.Subscribe(delegate
		{
			base.ViewModel.CloseRequested.Execute();
		}));
		DrawEntries();
	}

	protected override void DestroyViewImplementation()
	{
		m_WidgetList.VisibleEntries.ForEach(delegate(IWidgetView s)
		{
			s.BindWidgetVM(null);
		});
		m_WidgetList.Clear();
	}

	private void DrawEntries()
	{
		AddDisposable(m_WidgetList.DrawEntries(base.ViewModel.Slots.ToArray(), m_SlotPrefab));
		SubscribeDoubleClick();
	}

	private void SubscribeDoubleClick()
	{
		List<IWidgetView> visibleEntries = m_WidgetList.VisibleEntries;
		for (int i = 0; i < visibleEntries.Count && i < base.ViewModel.Slots.Count; i++)
		{
			ItemSlotVM slot = base.ViewModel.Slots[i];
			ItemSlotPCView itemSlotPCView = (visibleEntries[i] as MonoBehaviour).Or(null)?.GetComponentInChildren<ItemSlotPCView>();
			if (!(itemSlotPCView == null))
			{
				AddDisposable(ObservableExtensions.Subscribe(itemSlotPCView.OnDoubleClickAsObservable, delegate
				{
					base.ViewModel.TryPutToFirstFreeQuickSlot(slot.ItemEntity);
				}));
			}
		}
	}
}
