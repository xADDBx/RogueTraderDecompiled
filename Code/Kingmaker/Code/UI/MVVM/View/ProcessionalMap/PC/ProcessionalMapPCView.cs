using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.PC;

public class ProcessionalMapPCView : ProcessionalMapBaseView
{
	[SerializeField]
	private ProcessionalMapStaticPartPCView m_StaticPartPCView;

	[SerializeField]
	private ProcessionalMapDynamicPartPCView m_DynamicPartPCView;

	public override void Initialize()
	{
		base.Initialize();
		m_StaticPartPCView.Initialize();
		m_DynamicPartPCView.Initialize();
	}

	protected override void BindViewImplementation()
	{
		m_StaticPartPCView.Bind(base.ViewModel.StaticPartVM);
		m_DynamicPartPCView.Bind(base.ViewModel.DynamicPartVM);
		base.BindViewImplementation();
	}
}
