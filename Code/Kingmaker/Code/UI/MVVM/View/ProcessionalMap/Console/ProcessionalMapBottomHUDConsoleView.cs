using System;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.UI.MVVM.View.Space.Console;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.ConsoleTools.HintTool;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UniRx;
using Rewired;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.Console;

public class ProcessionalMapBottomHUDConsoleView : ViewBase<ProcessionalMapBottomHUDVM>
{
	[SerializeField]
	private ShipHealthAndRepairConsoleView m_ShipHealthAndRepairConsoleView;

	[Header("Console Input")]
	[SerializeField]
	private ConsoleHint m_ExitToShipHint;

	[SerializeField]
	private ConsoleHint m_ShipCustomizationHint;

	[SerializeField]
	private ConsoleHint m_FocusOnShipHint;

	public void Initialize()
	{
	}

	protected override void BindViewImplementation()
	{
		m_ShipHealthAndRepairConsoleView.Bind(base.ViewModel.ShipHealthAndRepairVM);
	}

	protected override void DestroyViewImplementation()
	{
	}

	public void AddInput(InputLayer inputLayer)
	{
		AddDisposable(m_ExitToShipHint.Bind(inputLayer.AddButton(delegate
		{
			base.ViewModel.ExitToShip();
		}, 9, base.ViewModel.IsExitAvailable, InputActionEventType.ButtonJustLongPressed)));
		m_ExitToShipHint.SetLabel(UIStrings.Instance.SpaceCombatTexts.BackToShipBridge);
		AddDisposable(m_ShipCustomizationHint.Bind(inputLayer.AddButton(delegate
		{
			base.ViewModel.OpenShipCustomization();
		}, 10, base.ViewModel.IsExitAvailable.And(base.ViewModel.HasAccessStarshipInventory).ToReactiveProperty(), InputActionEventType.ButtonJustReleased)));
		m_ShipCustomizationHint.SetLabel(UIStrings.Instance.MainMenu.ShipCustomization);
		InputBindStruct inputBindStruct = inputLayer.AddButton(delegate
		{
			base.ViewModel.FocusOnShip();
		}, 17, base.ViewModel.CanFocusOnShip, InputActionEventType.ButtonJustReleased);
		IDisposable disposable2;
		if (!(m_FocusOnShipHint != null))
		{
			IDisposable disposable = inputBindStruct;
			disposable2 = disposable;
		}
		else
		{
			disposable2 = m_FocusOnShipHint.Bind(inputBindStruct);
		}
		AddDisposable(disposable2);
		m_FocusOnShipHint?.SetLabel(ProcessionalMapBottomHUDVM.FocusOnShipHint);
		m_ShipHealthAndRepairConsoleView.AddInput(inputLayer);
	}
}
