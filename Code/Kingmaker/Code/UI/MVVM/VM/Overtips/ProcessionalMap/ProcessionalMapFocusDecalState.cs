using Kingmaker.Globalmap.ProcessionalMap;

namespace Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;

internal class ProcessionalMapFocusDecalState
{
	private IProcessionalMapNodeModel m_LitNode;

	private bool m_Focused;

	public void SetFocused(bool value)
	{
		m_Focused = value;
	}

	public void Refresh(IProcessionalMapNodeModel node, bool navigable)
	{
		IProcessionalMapNodeModel processionalMapNodeModel = ((m_Focused && navigable) ? node : null);
		if (processionalMapNodeModel != m_LitNode)
		{
			IProcessionalMapModel current = ProcessionalMapModel.Current;
			if (m_LitNode != null)
			{
				current?.SetConsoleFocus(m_LitNode, focused: false);
			}
			m_LitNode = processionalMapNodeModel;
			if (processionalMapNodeModel != null)
			{
				current?.SetConsoleFocus(processionalMapNodeModel, focused: true);
			}
		}
	}

	public void Clear()
	{
		m_Focused = false;
		Refresh(null, navigable: false);
	}
}
