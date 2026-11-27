using System;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.UI.Common;
using Kingmaker.UI.Common.Animations;
using Kingmaker.UI.DollRoom;
using Kingmaker.UI.InputSystems;
using Kingmaker.UI.MVVM.View.Exploration.Base;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using Owlcat.Runtime.UI.MVVM;
using TMPro;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.PC;

public class ProcessionalScanPCView : ViewBase<ProcessionalScanVM>
{
	[SerializeField]
	private OwlcatButton m_CloseButton;

	[SerializeField]
	private TextMeshProUGUI m_TitleLabel;

	[SerializeField]
	private DollRoomTargetController m_ShipDollController;

	[SerializeField]
	private ProcessionalScanAnimator m_ScanAnimator;

	[SerializeField]
	private GameObject m_ScanEffect;

	[SerializeField]
	private GameObject m_ShipDollObject;

	[SerializeField]
	protected ProcessionalPointOfInterestListPCView m_PointsView;

	[SerializeField]
	protected ExplorationSpaceResourcesBaseView m_ResourcesView;

	private Action m_EscCallback;

	private bool m_IsScanFinished;

	private ProcessionalShipDollRoom ShipRoom => UIDollRooms.Instance.Or(null)?.ProcessionalShipDollRoom;

	protected override void BindViewImplementation()
	{
		m_IsScanFinished = false;
		if (m_EscCallback == null)
		{
			m_EscCallback = OnEscPressed;
		}
		AddDisposable(base.ViewModel.Title.Subscribe(delegate(string title)
		{
			m_TitleLabel.text = title;
		}));
		AddDisposable(m_CloseButton.OnLeftClickAsObservable().Subscribe(delegate
		{
			base.ViewModel.Close();
		}));
		AddDisposable(base.ViewModel.IsLockedForDialog.Subscribe(SetLockedForDialog));
		AddDisposable(Disposable.Create(delegate
		{
			EscHotkeyManager.Instance.Unsubscribe(m_EscCallback);
		}));
		m_PointsView.Bind(base.ViewModel.PointsVM);
		m_ResourcesView.Or(null)?.Bind(base.ViewModel.ResourcesVM);
		ProcessionalShipDollRoom shipRoom = ShipRoom;
		if (shipRoom != null && m_ShipDollController != null)
		{
			shipRoom.Initialize(m_ShipDollController);
			SetupDollModel(shipRoom);
		}
		if (base.ViewModel.IsScanned.Value || m_ScanAnimator == null || m_ScanEffect == null || m_ShipDollObject == null)
		{
			ShowScanResults();
			return;
		}
		UpdateCloseButton();
		m_ScanEffect.SetActive(value: true);
		m_ShipDollObject.SetActive(value: false);
		m_ScanAnimator.Play(ShowScanResults);
	}

	private void OnEscPressed()
	{
		if (m_CloseButton.Interactable)
		{
			base.ViewModel.Close();
		}
	}

	private void SetLockedForDialog(bool isLocked)
	{
		if (isLocked)
		{
			EscHotkeyManager.Instance.Unsubscribe(m_EscCallback);
		}
		else if (!EscHotkeyManager.Instance.HasCallback(m_EscCallback))
		{
			EscHotkeyManager.Instance.Subscribe(m_EscCallback);
		}
		UpdateCloseButton();
	}

	private void UpdateCloseButton()
	{
		m_CloseButton.SetInteractable(m_IsScanFinished && !base.ViewModel.IsLockedForDialog.Value);
	}

	private void SetupDollModel(ProcessionalShipDollRoom shipRoom)
	{
		BlueprintProcessionalScanObject scanObject = base.ViewModel.PointsVM.ScanObject;
		if (scanObject == null || !shipRoom.SetupScanObject(scanObject))
		{
			shipRoom.SetupShip(Game.Instance.Player.PlayerShip);
		}
	}

	protected override void DestroyViewImplementation()
	{
		if (m_ScanAnimator != null)
		{
			m_ScanAnimator.Stop();
		}
		m_PointsView.Unbind();
		m_ResourcesView.Or(null)?.Unbind();
		ShipRoom.Or(null)?.Hide();
	}

	private void ShowScanResults()
	{
		if (m_ScanEffect != null)
		{
			m_ScanEffect.SetActive(value: false);
		}
		if (m_ShipDollObject != null)
		{
			m_ShipDollObject.SetActive(value: true);
		}
		ShipRoom.Or(null)?.Show();
		m_IsScanFinished = true;
		UpdateCloseButton();
		base.ViewModel.FinishScan();
	}
}
