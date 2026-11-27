using Kingmaker.Code.UI.MVVM.View.Credits;
using Kingmaker.Code.UI.MVVM.View.Dialog;
using Kingmaker.Code.UI.MVVM.View.GameOver;
using Kingmaker.Code.UI.MVVM.View.IngameMenu.PC;
using Kingmaker.Code.UI.MVVM.View.Inspect;
using Kingmaker.Code.UI.MVVM.View.Loot.PC;
using Kingmaker.Code.UI.MVVM.View.Notification;
using Kingmaker.Code.UI.MVVM.View.Party.PC;
using Kingmaker.Code.UI.MVVM.View.ServiceWindows;
using Kingmaker.Code.UI.MVVM.View.Subtitle;
using Kingmaker.Code.UI.MVVM.View.Transition.PC;
using Kingmaker.Code.UI.MVVM.View.UIVisibility;
using Kingmaker.Code.UI.MVVM.View.Vendor;
using Kingmaker.Code.UI.MVVM.VM.Credits;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.Code.UI.MVVM.VM.Transition;
using Kingmaker.Code.UI.MVVM.VM.Vendor;
using Kingmaker.ResourceLinks;
using Kingmaker.UI.MVVM.View.Bark.PC;
using Kingmaker.UI.MVVM.View.CombatLog.PC;
using Kingmaker.UI.MVVM.View.GroupChanger.PC;
using Kingmaker.UI.MVVM.View.SystemMapNotification.PC;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.PC;

public class ProcessionalMapStaticPartPCView : ViewBase<ProcessionalMapStaticPartVM>
{
	[SerializeField]
	private UIVisibilityView m_UIVisibilityView;

	[Space]
	[Header("General")]
	[SerializeField]
	private ServiceWindowsPCView m_ServiceWindowsPCView;

	[SerializeField]
	private LootContextPCView m_LootContextPCView;

	[SerializeField]
	private DialogContextPCView m_DialogContextPCView;

	[SerializeField]
	private GroupChangerContextPCView m_GroupChangerContextPCView;

	[SerializeField]
	private InspectPCView m_InspectPCView;

	[SerializeField]
	private IngameMenuNewPCView m_IngameMenuPCView;

	[SerializeField]
	private IngameMenuSettingsButtonPCView m_IngameMenuSettingsButtonPCView;

	[SerializeField]
	private SubtitleView m_SubtitleView;

	[SerializeField]
	private StarSystemSpaceBarksHolderPCView m_BarksHolderPCView;

	[SerializeField]
	private GameOverPCView m_GameOverPCView;

	[SerializeField]
	private CombatLogPCView m_CombatLogPCView;

	[SerializeField]
	private ProcessionalMapBottomHUDView m_BottomHUDView;

	[SerializeField]
	private PartyPCView m_PartyPCView;

	[Header("Full screen windows")]
	[SerializeField]
	private UIDestroyViewLink<TransitionPCView, TransitionVM> m_TransitionPCViewLink;

	[SerializeField]
	private UIDestroyViewLink<VendorPCView, VendorVM> m_VendorPCViewLink;

	[SerializeField]
	private UIDestroyViewLink<VendorSelectingWindowPCView, VendorSelectingWindowVM> m_VendorSelectingWindowContextPCView;

	[SerializeField]
	private UIDestroyViewLink<CreditsPCView, CreditsVM> m_CreditsPCView;

	[Header("Notifications")]
	[SerializeField]
	private ExperienceNotificationPCView m_ExperienceNotificationPCView;

	[SerializeField]
	private EncyclopediaNotificationPCView m_EncyclopediaNotificationPCView;

	[SerializeField]
	private UIDestroyViewLink<ProcessionalScanPCView, ProcessionalScanVM> m_ScanPCViewLink;

	public void Initialize()
	{
		m_UIVisibilityView.Initialize();
		m_ServiceWindowsPCView.Initialize();
		m_LootContextPCView.Initialize();
		m_GroupChangerContextPCView.Initialize();
		m_InspectPCView.Initialize();
		m_IngameMenuPCView.Initialize();
		m_IngameMenuSettingsButtonPCView.Initialize();
		m_SubtitleView.Initialize();
		m_GameOverPCView.Initialize();
		m_CombatLogPCView.Initialize();
		m_BottomHUDView.Initialize();
		m_PartyPCView.Initialize();
		m_ExperienceNotificationPCView.Initialize();
		m_EncyclopediaNotificationPCView.Initialize();
	}

	protected override void BindViewImplementation()
	{
		m_UIVisibilityView.Bind(base.ViewModel.UIVisibilityVM);
		m_ServiceWindowsPCView.Bind(base.ViewModel.ServiceWindowsVM);
		m_LootContextPCView.Bind(base.ViewModel.LootContextVM);
		m_DialogContextPCView.Bind(base.ViewModel.DialogContextVM);
		m_GroupChangerContextPCView.Bind(base.ViewModel.GroupChangerContextVM);
		m_InspectPCView.Bind(base.ViewModel.InspectVM);
		m_IngameMenuPCView.Bind(base.ViewModel.IngameMenuVM);
		m_IngameMenuSettingsButtonPCView.Bind(base.ViewModel.IngameMenuSettingsButtonVM);
		m_SubtitleView.Bind(base.ViewModel.SubtitleVM);
		m_BarksHolderPCView.Bind(base.ViewModel.BarksHolderVM);
		m_CombatLogPCView.Bind(base.ViewModel.CombatLogVM);
		m_BottomHUDView.Bind(base.ViewModel.BottomHUDVM);
		m_PartyPCView.Bind(base.ViewModel.PartyVM);
		m_ExperienceNotificationPCView.Bind(base.ViewModel.ExperienceNotificationVM);
		m_EncyclopediaNotificationPCView.Bind(base.ViewModel.EncyclopediaNotificationVM);
		AddDisposable(base.ViewModel.TransitionVM.Subscribe(m_TransitionPCViewLink.Bind));
		AddDisposable(base.ViewModel.VendorVM.Subscribe(m_VendorPCViewLink.Bind));
		AddDisposable(base.ViewModel.VendorSelectingWindowVM.Subscribe(m_VendorSelectingWindowContextPCView.Bind));
		AddDisposable(base.ViewModel.CreditsVM.Subscribe(m_CreditsPCView.Bind));
		AddDisposable(base.ViewModel.GameOverVM.Subscribe(m_GameOverPCView.Bind));
		AddDisposable(base.ViewModel.ScanVM.Subscribe(m_ScanPCViewLink.Bind));
	}

	protected override void DestroyViewImplementation()
	{
	}
}
