using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.View.ProcessionalMap.PC;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.ConsoleTools.HintTool;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Rewired;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.Console;

public class ProcessionalScanConsoleView : ProcessionalScanPCView
{
	[Header("Console Input")]
	[SerializeField]
	private ConsoleHint m_CloseHint;

	[SerializeField]
	private ConsoleHint m_InteractHint;

	[SerializeField]
	private FloatConsoleNavigationBehaviour.NavigationParameters m_NavigationParameters;

	[SerializeField]
	private ConsoleHint m_ResourcesHint;

	[SerializeField]
	private ConsoleHint m_ResourcesCloseHint;

	private readonly BoolReactiveProperty m_CanInteract = new BoolReactiveProperty();

	private readonly BoolReactiveProperty m_NavigationAvailable = new BoolReactiveProperty();

	private readonly BoolReactiveProperty m_ResourcesMode = new BoolReactiveProperty();

	private InputLayer m_InputLayer;

	private FloatConsoleNavigationBehaviour m_NavigationBehaviour;

	private InputLayer m_ResourcesInputLayer;

	private GridConsoleNavigationBehaviour m_ResourcesNavigationBehaviour;

	private ProcessionalPointOfInterestPCView FocusedPoint
	{
		get
		{
			if (!(m_NavigationBehaviour?.Focus.Value is ProcessionalPointOfInterestPCView processionalPointOfInterestPCView) || !processionalPointOfInterestPCView.IsValid())
			{
				return null;
			}
			return processionalPointOfInterestPCView;
		}
	}

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		m_InputLayer = new InputLayer
		{
			ContextName = "ProcessionalScanInputLayer"
		};
		AddDisposable(m_CloseHint.Bind(m_InputLayer.AddButton(delegate
		{
			base.ViewModel.Close();
		}, 9, InputActionEventType.ButtonJustReleased)));
		m_CloseHint.SetLabel(UIStrings.Instance.CommonTexts.CloseWindow);
		m_NavigationBehaviour = new FloatConsoleNavigationBehaviour(m_NavigationParameters);
		AddDisposable(m_NavigationBehaviour);
		m_NavigationBehaviour.GetInputLayer(m_InputLayer, m_NavigationAvailable);
		InputBindStruct inputBindStruct = m_InputLayer.AddButton(delegate
		{
			InteractWithFocusedPoint();
		}, 8, m_CanInteract);
		IDisposable disposable2;
		if (!(m_InteractHint != null))
		{
			IDisposable disposable = inputBindStruct;
			disposable2 = disposable;
		}
		else
		{
			disposable2 = m_InteractHint.Bind(inputBindStruct);
		}
		AddDisposable(disposable2);
		m_InteractHint?.SetLabel(UIStrings.Instance.ActionTexts.Interact);
		AddDisposable(m_NavigationBehaviour.Focus.Subscribe(delegate
		{
			UpdateNavigationState();
		}));
		AddDisposable(base.ViewModel.PointsVM.UpdatePoints.Subscribe(delegate
		{
			RebuildPointsNavigation();
		}));
		RebuildPointsNavigation();
		BindResourcesInput();
		AddDisposable(GamePad.Instance.PushLayer(m_InputLayer));
	}

	private void BindResourcesInput()
	{
		if (!(m_ResourcesView == null))
		{
			InputBindStruct inputBindStruct = m_InputLayer.AddButton(delegate
			{
				ShowResources();
			}, 11, InputActionEventType.ButtonJustReleased);
			IDisposable disposable2;
			if (!(m_ResourcesHint != null))
			{
				IDisposable disposable = inputBindStruct;
				disposable2 = disposable;
			}
			else
			{
				disposable2 = m_ResourcesHint.Bind(inputBindStruct);
			}
			AddDisposable(disposable2);
			m_ResourcesHint?.SetLabel(UIStrings.Instance.GlobalMap.ShowResources);
			AddDisposable(m_ResourcesNavigationBehaviour = new GridConsoleNavigationBehaviour());
			m_ResourcesInputLayer = m_ResourcesNavigationBehaviour.GetInputLayer(new InputLayer
			{
				ContextName = "ProcessionalScanResources"
			});
			InputBindStruct inputBindStruct2 = m_ResourcesInputLayer.AddButton(delegate
			{
				CloseResources();
			}, 9, m_ResourcesMode, InputActionEventType.ButtonJustReleased);
			IDisposable disposable3;
			if (!(m_ResourcesCloseHint != null))
			{
				IDisposable disposable = inputBindStruct2;
				disposable3 = disposable;
			}
			else
			{
				disposable3 = m_ResourcesCloseHint.Bind(inputBindStruct2);
			}
			AddDisposable(disposable3);
			m_ResourcesCloseHint?.SetLabel(UIStrings.Instance.Dialog.CloseGlossary);
			AddDisposable(m_ResourcesInputLayer.AddButton(delegate
			{
				CloseResources();
			}, 11, m_ResourcesMode, InputActionEventType.ButtonJustReleased));
		}
	}

	private void ShowResources()
	{
		if (!m_ResourcesMode.Value)
		{
			m_ResourcesNavigationBehaviour.Clear();
			List<IConsoleNavigationEntity> list = m_ResourcesView.GetNavigationEntities().ToList();
			if (list.Count != 0)
			{
				m_NavigationBehaviour?.UnFocusCurrentEntity();
				TooltipHelper.HideTooltip();
				m_ResourcesNavigationBehaviour.SetEntitiesHorizontal(list);
				m_ResourcesMode.Value = true;
				GamePad.Instance.PushLayer(m_ResourcesInputLayer);
				m_ResourcesNavigationBehaviour.FocusOnFirstValidEntity();
			}
		}
	}

	private void CloseResources()
	{
		if (m_ResourcesMode.Value)
		{
			m_ResourcesNavigationBehaviour.UnFocusCurrentEntity();
			m_ResourcesMode.Value = false;
			TooltipHelper.HideTooltip();
			GamePad.Instance.PopLayer(m_ResourcesInputLayer);
			if (m_NavigationAvailable.Value)
			{
				m_NavigationBehaviour.FocusOnCurrentEntity();
			}
		}
	}

	protected override void DestroyViewImplementation()
	{
		if (m_ResourcesMode.Value)
		{
			m_ResourcesNavigationBehaviour?.UnFocusCurrentEntity();
			TooltipHelper.HideTooltip();
			GamePad.Instance.PopLayer(m_ResourcesInputLayer);
		}
		m_ResourcesNavigationBehaviour?.Clear();
		m_ResourcesNavigationBehaviour = null;
		m_ResourcesInputLayer = null;
		m_ResourcesMode.Value = false;
		m_CanInteract.Value = false;
		m_NavigationAvailable.Value = false;
		m_NavigationBehaviour?.Clear();
		m_NavigationBehaviour = null;
		m_InputLayer = null;
		base.DestroyViewImplementation();
	}

	private void RebuildPointsNavigation()
	{
		ProcessionalPointOfInterestPCView processionalPointOfInterestPCView = m_NavigationBehaviour?.Focus.Value as ProcessionalPointOfInterestPCView;
		m_NavigationBehaviour?.Clear();
		List<IFloatConsoleNavigationEntity> navigationEntities = m_PointsView.GetNavigationEntities();
		if (navigationEntities.Count > 0)
		{
			m_NavigationBehaviour?.AddEntities(navigationEntities);
		}
		UpdateNavigationState();
		if (m_NavigationAvailable.Value)
		{
			if (processionalPointOfInterestPCView != null && processionalPointOfInterestPCView.IsValid() && navigationEntities.Contains(processionalPointOfInterestPCView))
			{
				m_NavigationBehaviour.FocusOnEntityManual(processionalPointOfInterestPCView, fullReset: false);
			}
			else
			{
				m_NavigationBehaviour.FocusOnFirstValidEntity();
			}
		}
	}

	private void UpdateNavigationState()
	{
		m_NavigationAvailable.Value = m_NavigationBehaviour?.IsValid() ?? false;
		m_CanInteract.Value = FocusedPoint != null && !(base.ViewModel?.PointsVM.IsPreview ?? false);
	}

	private void InteractWithFocusedPoint()
	{
		FocusedPoint?.Interact();
	}
}
