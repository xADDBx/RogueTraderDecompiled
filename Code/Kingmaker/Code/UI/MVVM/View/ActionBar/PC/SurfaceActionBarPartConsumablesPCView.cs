using System.Collections.Generic;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.ActionBar.Surface;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.Code.View.UI;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UI.Common;
using Kingmaker.UI.Common.Animations;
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

public class SurfaceActionBarPartConsumablesPCView : ViewBase<SurfaceActionBarPartConsumablesVM>
{
	[SerializeField]
	private OwlcatButton m_InventoryButton;

	[SerializeField]
	private WidgetListMVVM m_WidgetList;

	[SerializeField]
	private SurfaceActionBarSlotConsumablePCView m_SlotPCView;

	[SerializeField]
	private RectTransform m_LeftSideTooltipPlace;

	[Header("GrenadeReload")]
	[SerializeField]
	private MoveAnimator m_GrenadeReloadMoveAnimator;

	[SerializeField]
	private FadeAnimator m_GrenadeReloadFadeAnimator;

	[SerializeField]
	private SurfaceActionBarReloadGrenadesPCView m_ReloadGrenadesView;

	[SerializeField]
	private BlinkWidget m_NoGrenadesBlink;

	private List<Vector2> m_LeftSideTooltipPivots { get; } = new List<Vector2>
	{
		new Vector2(1f, 0f),
		new Vector2(0.9f, 0f),
		new Vector2(0.8f, 0f),
		new Vector2(0.7f, 0f),
		new Vector2(0.6f, 0f)
	};


	public void Initialize()
	{
	}

	protected override void BindViewImplementation()
	{
		UISounds.Instance.SetClickAndHoverSound(m_InventoryButton, UISounds.ButtonSoundsEnum.PlastickSound);
		AddDisposable(UniRxExtensionMethods.Subscribe(m_InventoryButton.OnLeftClickAsObservable(), delegate
		{
			EventBus.RaiseEvent(delegate(INewServiceWindowUIHandler h)
			{
				h.HandleOpenInventory();
			});
		}));
		CheckServiceWindowsBlocked();
		AddDisposable(UniRxExtensionMethods.Subscribe(base.ViewModel.UnitChanged, delegate
		{
			DrawEntries();
		}));
		AddDisposable(base.ViewModel.CheckServiceWindowsBlocked.Subscribe(CheckServiceWindowsBlocked));
		AddDisposable(base.ViewModel.IsGrenadeReloadExpanded.Subscribe(SwitchGrenadeReloadPinnedState));
		AddDisposable(UniRxExtensionMethods.Subscribe(base.ViewModel.ReloadGrenades.CloseRequested, delegate
		{
			base.ViewModel.IsGrenadeReloadExpanded.Value = false;
		}));
		AddDisposable(ObservableExtensions.Subscribe(base.ViewModel.NoGrenadesAlert, delegate
		{
			m_NoGrenadesBlink.Or(null)?.Blink();
		}));
		DrawEntries();
	}

	private void SwitchGrenadeReloadPinnedState(bool value)
	{
		if (value)
		{
			m_ReloadGrenadesView.Or(null)?.Bind(base.ViewModel.ReloadGrenades);
			m_GrenadeReloadMoveAnimator.AppearAnimation();
			m_GrenadeReloadFadeAnimator.Or(null)?.AppearAnimation();
			UISounds.Instance.Sounds.ActionBar.WeaponListOpen.Play();
		}
		else
		{
			HideGrenadeReloadContainer();
			UISounds.Instance.Sounds.ActionBar.WeaponListClose.Play();
		}
	}

	private void HideGrenadeReloadContainer()
	{
		m_ReloadGrenadesView.Or(null)?.Unbind();
		m_GrenadeReloadMoveAnimator.DisappearAnimation();
		m_GrenadeReloadFadeAnimator.Or(null)?.DisappearAnimation();
	}

	private void DrawEntries()
	{
		AddDisposable(m_WidgetList.DrawEntries(base.ViewModel.Slots.ToArray(), m_SlotPCView));
		SetActionBarSlotsTooltipCustomPosition();
		SetBindings();
	}

	private void SetActionBarSlotsTooltipCustomPosition()
	{
		foreach (IWidgetView visibleEntry in m_WidgetList.VisibleEntries)
		{
			if (visibleEntry is SurfaceActionBarSlotConsumablePCView surfaceActionBarSlotConsumablePCView)
			{
				surfaceActionBarSlotConsumablePCView.SetTooltipCustomPosition(m_LeftSideTooltipPlace, m_LeftSideTooltipPivots);
			}
		}
	}

	private void SetBindings()
	{
		for (int i = 0; i < m_WidgetList.Entries?.Count; i++)
		{
			(m_WidgetList.Entries[i] as SurfaceActionBarSlotConsumablePCView).Or(null)?.SetKeyBinding(i);
		}
	}

	protected override void DestroyViewImplementation()
	{
		if (base.ViewModel != null)
		{
			base.ViewModel.IsGrenadeReloadExpanded.Value = false;
		}
		HideGrenadeReloadContainer();
		m_WidgetList.VisibleEntries.ForEach(delegate(IWidgetView s)
		{
			s.BindWidgetVM(null);
		});
		m_WidgetList.Clear();
	}

	private void CheckServiceWindowsBlocked()
	{
		bool flag = (bool)Game.Instance.Player.ServiceWindowsBlocked || (bool)Game.Instance.Player.InventoryWindowBlocked;
		m_InventoryButton.SetInteractable(!flag);
		AddDisposable(flag ? m_InventoryButton.SetHint(UIStrings.Instance.ExplorationTexts.ExploNotInteractable, "NotInteractable") : m_InventoryButton.SetHint(UIStrings.Instance.MainMenu.Inventory, "OpenInventory"));
	}
}
