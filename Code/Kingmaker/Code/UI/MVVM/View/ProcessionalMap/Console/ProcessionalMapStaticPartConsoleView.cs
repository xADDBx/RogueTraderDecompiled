using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.View.Credits;
using Kingmaker.Code.UI.MVVM.View.Dialog.Dialog.Console;
using Kingmaker.Code.UI.MVVM.View.GameOver;
using Kingmaker.Code.UI.MVVM.View.IngameMenu.Console;
using Kingmaker.Code.UI.MVVM.View.Inspect;
using Kingmaker.Code.UI.MVVM.View.Loot.Console;
using Kingmaker.Code.UI.MVVM.View.Notification;
using Kingmaker.Code.UI.MVVM.View.Party.Console;
using Kingmaker.Code.UI.MVVM.View.ServiceWindows;
using Kingmaker.Code.UI.MVVM.View.Transition.Console;
using Kingmaker.Code.UI.MVVM.View.UIVisibility;
using Kingmaker.Code.UI.MVVM.View.Vendor;
using Kingmaker.Code.UI.MVVM.View.Vendor.Console;
using Kingmaker.Code.UI.MVVM.VM.Credits;
using Kingmaker.Code.UI.MVVM.VM.IngameMenu;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.Code.UI.MVVM.VM.Transition;
using Kingmaker.Code.UI.MVVM.VM.Vendor;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.ResourceLinks;
using Kingmaker.UI.Models;
using Kingmaker.UI.MVVM.View.Bark.Console;
using Kingmaker.UI.MVVM.View.CombatLog.Console;
using Kingmaker.UI.MVVM.View.GroupChanger.Console;
using Kingmaker.UI.MVVM.View.SystemMapNotification.Console;
using Kingmaker.UI.Workarounds;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.ConsoleTools.HintTool;
using Owlcat.Runtime.UI.MVVM;
using Rewired;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.Console;

public class ProcessionalMapStaticPartConsoleView : ViewBase<ProcessionalMapStaticPartVM>, IPartySelectorAugmentationHintsAndInputHandler, ISubscriber
{
	[SerializeField]
	private UIVisibilityView m_UIVisibilityView;

	[Space]
	[Header("General")]
	[SerializeField]
	private CanvasScalerWorkaround m_CanvasScalerWorkaround;

	[SerializeField]
	private ServiceWindowsConsoleView m_ServiceWindowsConsoleView;

	[SerializeField]
	private LootContextConsoleView m_LootContextConsoleView;

	[SerializeField]
	private DialogContextConsoleView m_DialogContextConsoleView;

	[SerializeField]
	private GroupChangerContextConsoleView m_GroupChangerContextConsoleView;

	[SerializeField]
	private InspectConsoleView m_InspectConsoleView;

	[SerializeField]
	private IngameMenuConsoleView m_IngameMenuConsoleView;

	[SerializeField]
	private GameOverConsoleView m_GameOverConsoleView;

	[SerializeField]
	private CombatLogConsoleView m_CombatLogConsoleView;

	[SerializeField]
	private StarSystemSpaceBarksHolderConsoleView m_BarksHolderConsoleView;

	[SerializeField]
	private ProcessionalMapBottomHUDConsoleView m_BottomHUDConsoleView;

	[SerializeField]
	private PartyConsoleView m_PartyConsoleView;

	[SerializeField]
	private PartySelectorConsoleView m_PartySelectorConsoleView;

	[Header("Full screen windows")]
	[SerializeField]
	private UIDestroyViewLink<TransitionConsoleView, TransitionVM> m_TransitionConsoleViewLink;

	[SerializeField]
	private UIDestroyViewLink<VendorConsoleView, VendorVM> m_VendorConsoleViewLink;

	[SerializeField]
	private UIDestroyViewLink<VendorSelectingWindowConsoleView, VendorSelectingWindowVM> m_VendorSelectingWindowContextConsoleView;

	[SerializeField]
	private UIDestroyViewLink<CreditsConsoleView, CreditsVM> m_CreditsConsoleView;

	[SerializeField]
	private UIDestroyViewLink<ProcessionalScanConsoleView, ProcessionalScanVM> m_ScanConsoleViewLink;

	[Header("Notifications")]
	[SerializeField]
	private ExperienceNotificationPCView m_ExperienceNotificationPCView;

	[SerializeField]
	private EncyclopediaNotificationConsoleView m_EncyclopediaNotificationConsoleView;

	[Header("Console Input")]
	[SerializeField]
	private ConsoleHint m_CoopRolesHint;

	[SerializeField]
	private Image m_NetRolesAttentionMark;

	[SerializeField]
	private ConsoleHint m_MenuHint;

	[SerializeField]
	private ConsoleHint m_EscMenuHint;

	private bool IsIngameMenuAllowed
	{
		get
		{
			if (!Game.Instance.IsModeActive(GameModeType.Dialog) && !Game.Instance.Vendor.IsTrading && !RootUIContext.Instance.IsProcessionalMapScanShown)
			{
				return !RootUIContext.Instance.IsCharInfoAbilitiesChooseMode;
			}
			return false;
		}
	}

	public void Initialize()
	{
		m_UIVisibilityView.Initialize();
		m_ServiceWindowsConsoleView.Initialize();
		m_GroupChangerContextConsoleView.Initialize();
		m_InspectConsoleView.Initialize();
		m_IngameMenuConsoleView.Initialize();
		m_GameOverConsoleView.Initialize();
		m_CombatLogConsoleView.Initialize();
		m_BottomHUDConsoleView.Initialize();
		m_PartyConsoleView.Initialize();
		m_PartySelectorConsoleView.Initialize();
		m_ExperienceNotificationPCView.Initialize();
		m_EncyclopediaNotificationConsoleView.Initialize();
	}

	protected override void BindViewImplementation()
	{
		m_UIVisibilityView.Bind(base.ViewModel.UIVisibilityVM);
		m_ServiceWindowsConsoleView.Bind(base.ViewModel.ServiceWindowsVM);
		m_LootContextConsoleView.Bind(base.ViewModel.LootContextVM);
		m_DialogContextConsoleView.Bind(base.ViewModel.DialogContextVM);
		m_GroupChangerContextConsoleView.Bind(base.ViewModel.GroupChangerContextVM);
		m_InspectConsoleView.Bind(base.ViewModel.InspectVM);
		m_CombatLogConsoleView.Bind(base.ViewModel.CombatLogVM);
		m_BarksHolderConsoleView.Bind(base.ViewModel.BarksHolderVM);
		m_BottomHUDConsoleView.Bind(base.ViewModel.BottomHUDVM);
		m_PartyConsoleView.Bind(base.ViewModel.PartyVM);
		m_ExperienceNotificationPCView.Bind(base.ViewModel.ExperienceNotificationVM);
		m_EncyclopediaNotificationConsoleView.Bind(base.ViewModel.EncyclopediaNotificationVM);
		AddDisposable(base.ViewModel.TransitionVM.Subscribe(m_TransitionConsoleViewLink.Bind));
		AddDisposable(base.ViewModel.VendorVM.Subscribe(m_VendorConsoleViewLink.Bind));
		AddDisposable(base.ViewModel.VendorSelectingWindowVM.Subscribe(m_VendorSelectingWindowContextConsoleView.Bind));
		AddDisposable(base.ViewModel.CreditsVM.Subscribe(m_CreditsConsoleView.Bind));
		AddDisposable(base.ViewModel.GameOverVM.Subscribe(m_GameOverConsoleView.Bind));
		AddDisposable(base.ViewModel.ScanVM.Subscribe(m_ScanConsoleViewLink.Bind));
		IngameMenuSettingsButtonVM ingameMenuSettingsButtonVM = base.ViewModel.IngameMenuSettingsButtonVM;
		AddDisposable(ingameMenuSettingsButtonVM.PlayerHaveRoles.CombineLatest(ingameMenuSettingsButtonVM.NetFirstLoadState, (bool haveRoles, bool netFirstLoadState) => new { haveRoles, netFirstLoadState }).Subscribe(value =>
		{
			m_NetRolesAttentionMark.gameObject.SetActive(value.netFirstLoadState && !value.haveRoles);
		}));
		AddDisposable(EventBus.Subscribe(this));
	}

	protected override void DestroyViewImplementation()
	{
	}

	public void AddBaseInput(InputLayer baseInputLayer)
	{
		AddDisposable(baseInputLayer.AddButton(delegate
		{
			SwitchIngameMenu(IsIngameMenuAllowed);
		}, 13, InputActionEventType.ButtonJustPressed, enableDefaultSound: false));
		AddDisposable(baseInputLayer.AddButton(delegate
		{
			SwitchIngameMenu(isEnabled: false);
		}, 13, InputActionEventType.ButtonJustReleased, enableDefaultSound: false));
		AddDisposable(baseInputLayer.AddButton(delegate
		{
			SwitchIngameMenu(isEnabled: false);
		}, 13, InputActionEventType.ButtonLongPressJustReleased, enableDefaultSound: false));
		AddDisposable(baseInputLayer.AddButton(delegate
		{
			SwitchPartySelectorIfNeeded(isEnabled: true);
		}, 12, InputActionEventType.ButtonJustPressed, enableDefaultSound: false));
		AddDisposable(baseInputLayer.AddButton(delegate
		{
			SwitchPartySelectorIfNeeded(isEnabled: false);
		}, 12, InputActionEventType.ButtonJustReleased, enableDefaultSound: false));
		AddDisposable(baseInputLayer.AddButton(delegate
		{
			SwitchPartySelectorIfNeeded(isEnabled: false);
		}, 12, InputActionEventType.ButtonLongPressJustReleased, enableDefaultSound: false));
		AddDisposable(m_CoopRolesHint.Bind(baseInputLayer.AddButton(delegate
		{
			base.ViewModel.IngameMenuSettingsButtonVM.OpenNetRoles();
		}, 18, base.ViewModel.IngameMenuSettingsButtonVM.NetFirstLoadState, InputActionEventType.ButtonJustLongPressed)));
		m_CoopRolesHint.SetLabel(UIStrings.Instance.EscapeMenu.EscMenuRoles);
		m_MenuHint.SetLabel(UIStrings.Instance.CommonTexts.Menu);
		m_EscMenuHint.SetLabel(UIStrings.Instance.MainMenu.Settings);
		AddDisposable(m_MenuHint.BindCustomAction(13, baseInputLayer));
		AddDisposable(m_EscMenuHint.BindCustomAction(16, baseInputLayer));
		m_BottomHUDConsoleView.AddInput(baseInputLayer);
		m_EncyclopediaNotificationConsoleView.AddSystemMapInput(baseInputLayer);
		m_BarksHolderConsoleView.AddInput(baseInputLayer);
	}

	public void OnShowEscMenu()
	{
		base.ViewModel.HandleShowEscMenu();
	}

	public void SwitchIngameMenu(bool isEnabled)
	{
		bool flag = RootUIContext.Instance.IsBlockedFullScreenUIType() || m_PartySelectorConsoleView.IsBinded;
		FullScreenUIType fullScreenUIType = RootUIContext.Instance.FullScreenUIType;
		bool flag2 = fullScreenUIType == FullScreenUIType.Encyclopedia || fullScreenUIType == FullScreenUIType.Journal;
		bool flag3 = isEnabled && !flag && !flag2 && !LoadingProcess.Instance.IsLoadingScreenActive;
		m_IngameMenuConsoleView.Bind(flag3 ? base.ViewModel.IngameMenuVM : null);
		if (flag3)
		{
			TooltipHelper.HideTooltip();
		}
	}

	private void SwitchPartySelectorIfNeeded(bool isEnabled)
	{
		if (!isEnabled || RootUIContext.Instance.IsBlockedFullScreenUIType() || m_IngameMenuConsoleView.IsBinded)
		{
			m_PartySelectorConsoleView.Bind(null);
			return;
		}
		FullScreenUIType fullScreenUIType = RootUIContext.Instance.FullScreenUIType;
		if (fullScreenUIType == FullScreenUIType.Inventory || fullScreenUIType == FullScreenUIType.CharacterScreen || fullScreenUIType == FullScreenUIType.Vendor || fullScreenUIType == FullScreenUIType.Augmentations)
		{
			m_PartySelectorConsoleView.Bind(base.ViewModel.PartyVM);
			TooltipHelper.HideTooltip();
		}
	}

	public void CreateInputImpl(InputLayer inputLayer, ReactiveProperty<bool> enable)
	{
		m_PartyConsoleView.AddInput(inputLayer, enable);
	}

	public void DisposeInputImpl()
	{
		m_PartyConsoleView.DisposeAdditionalInput();
	}
}
