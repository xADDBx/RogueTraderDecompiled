using Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap.PC;
using Kingmaker.Code.UI.MVVM.View.UIVisibility;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.UI.Pointer;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.PC;

public class ProcessionalMapDynamicPartPCView : ViewBase<ProcessionalMapDynamicPartVM>
{
	[SerializeField]
	private UIVisibilityView m_UIVisibilityDynamicView;

	[SerializeField]
	private UIVisibilityView m_UIVisibilityPointerView;

	[SerializeField]
	private PCCursor m_Cursor;

	[SerializeField]
	private ProcessionalOvertipsPCView m_OvertipsView;

	[SerializeField]
	private ProcessionalMapNodeTooltipPCView m_NodeTooltipView;

	public void Initialize()
	{
		m_UIVisibilityDynamicView.Initialize();
		m_UIVisibilityPointerView.Initialize();
	}

	protected override void BindViewImplementation()
	{
		m_UIVisibilityDynamicView.Bind(base.ViewModel.UIVisibilityVM);
		m_UIVisibilityPointerView.Bind(base.ViewModel.UIVisibilityVM);
		AddDisposable(m_Cursor.Bind());
		AddDisposable(base.ViewModel.OvertipsVM.Subscribe(m_OvertipsView.Bind));
		m_NodeTooltipView.Bind(base.ViewModel.NodeTooltipVM);
	}

	protected override void DestroyViewImplementation()
	{
		m_NodeTooltipView.Unbind();
	}
}
