using System;
using System.Collections.Generic;
using Kingmaker.Code.Globalmap.Colonization;
using Kingmaker.Code.UI.MVVM.VM.Bark;
using Kingmaker.Code.UI.MVVM.VM.Credits;
using Kingmaker.Code.UI.MVVM.VM.Dialog;
using Kingmaker.Code.UI.MVVM.VM.GameOver;
using Kingmaker.Code.UI.MVVM.VM.GroupChanger;
using Kingmaker.Code.UI.MVVM.VM.IngameMenu;
using Kingmaker.Code.UI.MVVM.VM.Loot;
using Kingmaker.Code.UI.MVVM.VM.Notification;
using Kingmaker.Code.UI.MVVM.VM.Party;
using Kingmaker.Code.UI.MVVM.VM.ServiceWindows;
using Kingmaker.Code.UI.MVVM.VM.Subtitle;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.Code.UI.MVVM.VM.Transition;
using Kingmaker.Code.UI.MVVM.VM.UIVisibility;
using Kingmaker.Code.UI.MVVM.VM.Vendor;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.GameModes;
using Kingmaker.Globalmap.Blueprints;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.Common;
using Kingmaker.UI.MVVM.VM.CombatLog;
using Kingmaker.UI.MVVM.VM.Inspect;
using Kingmaker.UI.MVVM.VM.SystemMapNotification;
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;

public class ProcessionalMapStaticPartVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IGameModeHandler, ISubscriber, IVendorUIHandler, ISubscriber<IMechanicEntity>, IVendorLogicStateChanged, IBeginSelectingVendorHandler, IMultiEntranceHandler, ICreditsWindowUIHandler, IProfitFactorHandler, IProcessionalScanScreenHandler, IProcessionalMapTravelStartedHandler
{
	public readonly ServiceWindowsVM ServiceWindowsVM;

	public readonly LootContextVM LootContextVM;

	public readonly DialogContextVM DialogContextVM;

	public readonly SubtitleVM SubtitleVM;

	public readonly StarSystemSpaceBarksHolderVM BarksHolderVM;

	public readonly IngameMenuVM IngameMenuVM;

	public readonly IngameMenuSettingsButtonVM IngameMenuSettingsButtonVM;

	public readonly UIVisibilityVM UIVisibilityVM;

	public readonly GroupChangerContextVM GroupChangerContextVM;

	public readonly InspectVM InspectVM;

	public readonly ExperienceNotificationVM ExperienceNotificationVM;

	public readonly EncyclopediaNotificationVM EncyclopediaNotificationVM;

	public readonly CombatLogVM CombatLogVM;

	public readonly ProcessionalMapBottomHUDVM BottomHUDVM;

	public readonly PartyVM PartyVM;

	public readonly ReactiveProperty<TransitionVM> TransitionVM = new ReactiveProperty<TransitionVM>(null);

	public readonly ReactiveProperty<VendorVM> VendorVM = new ReactiveProperty<VendorVM>();

	public readonly ReactiveProperty<VendorSelectingWindowVM> VendorSelectingWindowVM = new ReactiveProperty<VendorSelectingWindowVM>();

	public readonly ReactiveProperty<CreditsVM> CreditsVM = new ReactiveProperty<CreditsVM>();

	public readonly ReactiveProperty<GameOverVM> GameOverVM = new ReactiveProperty<GameOverVM>();

	public readonly ReactiveProperty<ProcessionalScanVM> ScanVM = new ReactiveProperty<ProcessionalScanVM>();

	private Action<MechanicEntity> m_BeginTradingAction;

	public ProcessionalMapStaticPartVM()
	{
		AddDisposable(EventBus.Subscribe(this));
		AddDisposable(ServiceWindowsVM = new ServiceWindowsVM());
		AddDisposable(LootContextVM = new LootContextVM());
		AddDisposable(DialogContextVM = new DialogContextVM());
		AddDisposable(SubtitleVM = new SubtitleVM());
		AddDisposable(BarksHolderVM = new StarSystemSpaceBarksHolderVM());
		AddDisposable(IngameMenuVM = new IngameMenuVM());
		AddDisposable(IngameMenuSettingsButtonVM = new IngameMenuSettingsButtonVM());
		AddDisposable(UIVisibilityVM = new UIVisibilityVM());
		AddDisposable(GroupChangerContextVM = new GroupChangerContextVM());
		AddDisposable(InspectVM = new InGameInspectVM());
		AddDisposable(ExperienceNotificationVM = new ExperienceNotificationVM());
		AddDisposable(EncyclopediaNotificationVM = new EncyclopediaNotificationVM());
		AddDisposable(CombatLogVM = new CombatLogVM());
		AddDisposable(BottomHUDVM = new ProcessionalMapBottomHUDVM());
		AddDisposable(PartyVM = new PartyVM());
	}

	protected override void DisposeImplementation()
	{
	}

	public void HandleShowEscMenu()
	{
		EventBus.RaiseEvent(delegate(IEscMenuHandler h)
		{
			h.HandleOpen();
		});
	}

	public void HandleOpenCredits()
	{
		CreditsVM disposable = (CreditsVM.Value = new CreditsVM(DisposeCredits, onlyBakers: true));
		AddDisposable(disposable);
		void DisposeCredits()
		{
			CreditsVM.Value?.Dispose();
			CreditsVM.Value = null;
		}
	}

	void IProcessionalScanScreenHandler.HandleOpenScan()
	{
		OpenScan();
	}

	private void OpenScan()
	{
		BarksHolderVM.ForceHideBarkHandle();
		ProcessionalScanVM disposable = (ScanVM.Value = new ProcessionalScanVM(DisposeScan));
		AddDisposable(disposable);
		void DisposeScan()
		{
			ScanVM.Value?.Dispose();
			ScanVM.Value = null;
		}
	}

	void IProcessionalMapTravelStartedHandler.HandleProcessionalMapTravelStarted()
	{
		BarksHolderVM.ForceHideBarkHandle();
	}

	void IVendorLogicStateChanged.HandleBeginTrading()
	{
		m_BeginTradingAction?.Invoke(EventInvokerExtensions.MechanicEntity);
		m_BeginTradingAction = null;
	}

	void IVendorLogicStateChanged.HandleEndTrading()
	{
		DisposeVendor();
	}

	void IVendorLogicStateChanged.HandleVendorAboutToTrading()
	{
	}

	public void HandleTradeStarted()
	{
		MechanicEntity mechanicEntity = EventInvokerExtensions.MechanicEntity;
		if (mechanicEntity != null)
		{
			m_BeginTradingAction = delegate
			{
				VendorVM disposable = (VendorVM.Value = new VendorVM());
				AddDisposable(disposable);
			};
			VendorHelper.Vendor.BeginTrading(mechanicEntity);
		}
	}

	private void DisposeVendor()
	{
		VendorVM.Value?.Dispose();
		VendorVM.Value = null;
	}

	public void HandleBeginSelectingVendor(List<MechanicEntity> vendors)
	{
		VendorSelectingWindowVM disposable = (VendorSelectingWindowVM.Value = new VendorSelectingWindowVM(vendors));
		AddDisposable(disposable);
	}

	public void HandleExitSelectingVendor()
	{
		VendorSelectingWindowVM.Value?.Dispose();
		VendorSelectingWindowVM.Value = null;
	}

	public void HandleMultiEntrance(BlueprintMultiEntrance multiEntrance)
	{
		TransitionVM disposable = (TransitionVM.Value = new TransitionVM(multiEntrance, DisposeTransition));
		AddDisposable(disposable);
	}

	private void DisposeTransition()
	{
		TransitionVM.Value?.Dispose();
		TransitionVM.Value = null;
	}

	public void OnGameModeStart(GameModeType gameMode)
	{
		if (!(gameMode != GameModeType.GameOver))
		{
			InspectVM.HandleShowInspect(state: false);
			TooltipHelper.HideTooltip();
			GameOverVM disposable = (GameOverVM.Value = new GameOverVM());
			AddDisposable(disposable);
		}
	}

	public void OnGameModeStop(GameModeType gameMode)
	{
		if (!(gameMode != GameModeType.GameOver))
		{
			GameOverVM.Value?.Dispose();
			GameOverVM.Value = null;
		}
	}

	public void HandleProfitFactorModifierAdded(float max, ProfitFactorModifier modifier)
	{
		UIUtility.ShowProfitFactorModifiedNotification(max, modifier);
	}

	public void HandleProfitFactorModifierRemoved(float max, ProfitFactorModifier modifier)
	{
		UIUtility.ShowProfitFactorModifiedNotification(max, modifier);
	}
}
