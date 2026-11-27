using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.MessageBox;
using Kingmaker.UI.Common;
using Kingmaker.UI.Sound;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using Owlcat.Runtime.UniRx;
using TMPro;
using UnityEngine;

namespace Kingmaker.UI.MVVM.View.EscMenu.PC;

public class EscMenuPCView : EscMenuBaseView
{
	[Header("Common")]
	[SerializeField]
	private OwlcatButton m_CloseButton;

	[Header("Switch2 Mouse Mode Buttons")]
	[SerializeField]
	private OwlcatButton m_QuickSave;

	[SerializeField]
	private OwlcatButton m_QuickLoad;

	[Header("Switch2 Mouse Mode Labels")]
	[SerializeField]
	private TextMeshProUGUI m_QuickSaveButtonLabel;

	[SerializeField]
	private TextMeshProUGUI m_QuickLoadButtonLabel;

	protected override void BindViewImplementation()
	{
		bool switch2MouseModeActive = GamePad.Instance.Switch2MouseModeActive;
		if (m_QuickSave != null)
		{
			m_QuickSave.gameObject.SetActive(switch2MouseModeActive);
		}
		if (m_QuickLoad != null)
		{
			m_QuickLoad.gameObject.SetActive(switch2MouseModeActive);
		}
		if (switch2MouseModeActive)
		{
			AddDisposable(m_QuickSave.OnLeftClickAsObservable().Subscribe(base.ViewModel.OnQuickSave));
			AddDisposable(m_QuickSave.OnConfirmClickAsObservable().Subscribe(base.ViewModel.OnQuickSave));
			AddDisposable(m_QuickLoad.OnLeftClickAsObservable().Subscribe(OnQuickLoadConfirm));
			AddDisposable(m_QuickLoad.OnConfirmClickAsObservable().Subscribe(OnQuickLoadConfirm));
			m_QuickSave.SetInteractable(base.ViewModel.IsSavingAllowed);
		}
		base.BindViewImplementation();
		UISounds.Instance.SetClickAndHoverSound(m_CloseButton, UISounds.ButtonSoundsEnum.PlastickSound);
		AddDisposable(m_CloseButton.OnLeftClickAsObservable().Subscribe(base.ViewModel.OnClose));
		AddDisposable(base.ViewModel.UpdateButtonsFocus.Subscribe(NavigationBehaviour.UnFocusCurrentEntity));
	}

	protected override void UpdateInteractableButtonsImpl()
	{
		base.UpdateInteractableButtonsImpl();
		if (GamePad.Instance.Switch2MouseModeActive && m_QuickSave != null)
		{
			m_QuickSave.SetInteractable(base.ViewModel.IsSavingAllowed);
		}
	}

	protected override void BuildNavigationImpl(GridConsoleNavigationBehaviour navigationBehaviour)
	{
		base.BuildNavigationImpl(navigationBehaviour);
		if (GamePad.Instance.Switch2MouseModeActive)
		{
			navigationBehaviour.InsertVertical(0, m_QuickSave);
			navigationBehaviour.InsertVertical(1, m_QuickLoad);
		}
	}

	protected override void SetButtonsTexts()
	{
		base.SetButtonsTexts();
		if (GamePad.Instance.Switch2MouseModeActive)
		{
			m_QuickSaveButtonLabel.text = UIStrings.Instance.EscapeMenu.EscMenuQuickSave;
			m_QuickLoadButtonLabel.text = UIStrings.Instance.EscapeMenu.EscMenuQuickLoad;
		}
	}

	private void OnQuickLoadConfirm()
	{
		UIUtility.ShowMessageBox(UIStrings.Instance.SaveLoadTexts.ConfirmQuickLoad, DialogMessageBoxBase.BoxType.Dialog, delegate(DialogMessageBoxBase.BoxButton button)
		{
			if (button == DialogMessageBoxBase.BoxButton.Yes)
			{
				base.ViewModel.OnQuickLoad();
			}
		});
	}
}
