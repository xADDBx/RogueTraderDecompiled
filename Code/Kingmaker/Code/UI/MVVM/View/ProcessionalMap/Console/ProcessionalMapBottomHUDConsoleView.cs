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

	private readonly BoolReactiveProperty m_MapInputFree = new BoolReactiveProperty();

	private int m_LastMapInputBlockedFrame;

	private int m_Func01PressFrame;

	private int m_DeclinePressFrame;

	private int m_FuncAdditionalPressFrame;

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
		AddDisposable(ObservableExtensions.Subscribe(MainThreadDispatcher.UpdateAsObservable(), delegate
		{
			UpdateMapInputFree();
		}));
		AddDisposable(inputLayer.AddButton(delegate
		{
			m_Func01PressFrame = Time.frameCount;
		}, 10, InputActionEventType.ButtonJustPressed, enableDefaultSound: false));
		AddDisposable(inputLayer.AddButton(delegate
		{
			m_DeclinePressFrame = Time.frameCount;
		}, 9, InputActionEventType.ButtonJustPressed, enableDefaultSound: false));
		AddDisposable(inputLayer.AddButton(delegate
		{
			m_FuncAdditionalPressFrame = Time.frameCount;
		}, 17, InputActionEventType.ButtonJustPressed, enableDefaultSound: false));
		AddDisposable(m_ExitToShipHint.Bind(inputLayer.AddButton(delegate
		{
			OnExitToShip();
		}, 9, base.ViewModel.IsExitAvailable.And(m_MapInputFree).ToReactiveProperty(), InputActionEventType.ButtonJustLongPressed)));
		m_ExitToShipHint.SetLabel(UIStrings.Instance.SpaceCombatTexts.BackToShipBridge);
		AddDisposable(m_ShipCustomizationHint.Bind(inputLayer.AddButton(delegate
		{
			OnOpenShipCustomization();
		}, 10, base.ViewModel.IsExitAvailable.And(base.ViewModel.HasAccessStarshipInventory).And(m_MapInputFree).ToReactiveProperty(), InputActionEventType.ButtonJustReleased)));
		m_ShipCustomizationHint.SetLabel(UIStrings.Instance.MainMenu.ShipCustomization);
		InputBindStruct inputBindStruct = inputLayer.AddButton(delegate
		{
			OnFocusOnShip();
		}, 17, base.ViewModel.CanFocusOnShip.And(m_MapInputFree).ToReactiveProperty(), InputActionEventType.ButtonJustReleased);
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
		m_ShipHealthAndRepairConsoleView.AddInput(inputLayer, m_MapInputFree);
	}

	private void UpdateMapInputFree()
	{
		bool flag = GamePad.Instance.Layers.Count > 0;
		if (flag)
		{
			m_LastMapInputBlockedFrame = Time.frameCount;
		}
		m_MapInputFree.Value = !flag;
	}

	private bool WasPressedOnMap(int pressFrame)
	{
		return m_LastMapInputBlockedFrame < pressFrame - 1;
	}

	private void OnExitToShip()
	{
		if (WasPressedOnMap(m_DeclinePressFrame))
		{
			base.ViewModel.ExitToShip();
		}
	}

	private void OnOpenShipCustomization()
	{
		if (WasPressedOnMap(m_Func01PressFrame))
		{
			base.ViewModel.OpenShipCustomization();
		}
	}

	private void OnFocusOnShip()
	{
		if (WasPressedOnMap(m_FuncAdditionalPressFrame))
		{
			base.ViewModel.FocusOnShip();
		}
	}
}
