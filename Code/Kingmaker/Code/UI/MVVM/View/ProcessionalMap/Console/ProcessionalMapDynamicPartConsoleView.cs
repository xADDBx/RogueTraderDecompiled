using Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap.Console;
using Kingmaker.Code.UI.MVVM.View.UIVisibility;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.UI.Pointer;
using Kingmaker.UI.Workarounds;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.Console;

public class ProcessionalMapDynamicPartConsoleView : ViewBase<ProcessionalMapDynamicPartVM>
{
	[SerializeField]
	private UIVisibilityView m_UIVisibilityDynamicView;

	[SerializeField]
	private CanvasGroup m_DynamicCanvasGroup;

	[SerializeField]
	private UIVisibilityView m_UIVisibilityPointerView;

	[SerializeField]
	private ProcessionalOvertipsConsoleView m_OvertipsConsoleView;

	[SerializeField]
	private ConsoleCursor m_ConsoleCursor;

	[Header("Canvas scaler")]
	[SerializeField]
	private CanvasScalerWorkaround m_DynamicCanvasScalerWorkaround;

	public void Initialize()
	{
		m_UIVisibilityDynamicView.Initialize();
		m_UIVisibilityPointerView.Initialize();
		m_ConsoleCursor.Initialize(m_DynamicCanvasScalerWorkaround);
	}

	protected override void BindViewImplementation()
	{
		m_UIVisibilityDynamicView.Bind(base.ViewModel.UIVisibilityVM);
		m_UIVisibilityPointerView.Bind(base.ViewModel.UIVisibilityVM);
		AddDisposable(base.ViewModel.OvertipsVM.Subscribe(m_OvertipsConsoleView.Bind));
		AddDisposable(m_ConsoleCursor.Bind());
		AddDisposable(MainThreadDispatcher.UpdateAsObservable().Subscribe(delegate
		{
			OnUpdate();
		}));
	}

	protected override void DestroyViewImplementation()
	{
	}

	public void AddBaseInput(InputLayer baseInputLayer)
	{
		AddDisposable(m_OvertipsConsoleView.AddInput(baseInputLayer));
		AddDisposable(m_OvertipsConsoleView.AddNeighbourNavigationInput(baseInputLayer));
	}

	private void OnUpdate()
	{
		if (m_DynamicCanvasGroup.blocksRaycasts != ConsoleCursor.Instance.IsActive)
		{
			m_DynamicCanvasGroup.blocksRaycasts = ConsoleCursor.Instance.IsActive;
		}
	}
}
