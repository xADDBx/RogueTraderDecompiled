using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Owlcat.Runtime.UI.MVVM;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap.PC;

public class ProcessionalOvertipsPCView : ViewBase<ProcessionalOvertipsVM>
{
	[SerializeField]
	private ProcessionalMapNodeOvertipPCView m_NodeOvertipView;

	protected override void BindViewImplementation()
	{
		m_NodeOvertipView.Bind(base.ViewModel.NodeOvertipVM);
	}

	protected override void DestroyViewImplementation()
	{
		m_NodeOvertipView.Unbind();
	}
}
