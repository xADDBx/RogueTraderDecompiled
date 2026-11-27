using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.View.Space.PC;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using Owlcat.Runtime.UI.MVVM;
using TMPro;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.PC;

public class ProcessionalMapBottomHUDView : ViewBase<ProcessionalMapBottomHUDVM>
{
	[SerializeField]
	private ShipHealthAndRepairPCView m_ShipHealthAndRepairPCView;

	[SerializeField]
	private OwlcatButton m_ExitToShipButton;

	[SerializeField]
	private OwlcatButton m_ShipCustomizationButton;

	[Tooltip("Brings the camera back to the ship. Optional — every use is null-guarded, so the map works before this is authored.")]
	[SerializeField]
	private OwlcatMultiButton m_FocusOnShipButton;

	[Tooltip("Caption of the focus-on-ship button. Optional, and guarded separately from the button — the two can be authored in either order.")]
	[SerializeField]
	private TextMeshProUGUI m_FocusOnShipLabel;

	public void Initialize()
	{
	}

	protected override void BindViewImplementation()
	{
		m_ShipHealthAndRepairPCView.Bind(base.ViewModel.ShipHealthAndRepairVM);
		AddDisposable(m_ExitToShipButton.OnLeftClickAsObservable().Subscribe(delegate
		{
			base.ViewModel.ExitToShip();
		}));
		AddDisposable(m_ExitToShipButton.SetHint(UIStrings.Instance.SpaceCombatTexts.BackToShipBridge));
		AddDisposable(m_ShipCustomizationButton.OnLeftClickAsObservable().Subscribe(delegate
		{
			base.ViewModel.OpenShipCustomization();
		}));
		AddDisposable(m_ShipCustomizationButton.SetHint(UIStrings.Instance.MainMenu.ShipCustomization));
		AddDisposable(base.ViewModel.IsExitAvailable.Subscribe(delegate(bool value)
		{
			m_ExitToShipButton.SetInteractable(value);
			m_ShipCustomizationButton.SetInteractable(value && base.ViewModel.HasAccessStarshipInventory.Value);
		}));
		BindFocusOnShipButton();
	}

	private void BindFocusOnShipButton()
	{
		if (m_FocusOnShipLabel != null)
		{
			m_FocusOnShipLabel.text = UIStrings.Instance.GlobalMap.SetCameraOnVoidship;
		}
		if (!(m_FocusOnShipButton == null))
		{
			AddDisposable(m_FocusOnShipButton.OnLeftClickAsObservable().Subscribe(delegate
			{
				base.ViewModel.FocusOnShip();
			}));
			AddDisposable(m_FocusOnShipButton.SetHint(ProcessionalMapBottomHUDVM.FocusOnShipHint));
			AddDisposable(base.ViewModel.CanFocusOnShip.Subscribe(delegate(bool value)
			{
				m_FocusOnShipButton.SetInteractable(value);
			}));
		}
	}

	protected override void DestroyViewImplementation()
	{
	}
}
