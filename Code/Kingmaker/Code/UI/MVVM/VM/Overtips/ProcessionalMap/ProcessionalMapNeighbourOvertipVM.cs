using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.UI.Common;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;

public class ProcessionalMapNeighbourOvertipVM : OvertipEntityVM
{
	public readonly IProcessionalMapNodeModel Node;

	public readonly BoolReactiveProperty IsTravelAvailable = new BoolReactiveProperty();

	private Vector3 m_LastKnownPosition;

	private readonly ProcessionalMapFocusDecalState m_FocusDecal = new ProcessionalMapFocusDecalState();

	public ProcessionalMapNeighbourOvertipVM(IProcessionalMapNodeModel node)
	{
		Node = node;
		m_LastKnownPosition = node.Position;
	}

	protected override void DisposeImplementation()
	{
		IsTravelAvailable.Value = false;
		m_FocusDecal.Clear();
	}

	public void SetConsoleFocus(bool value)
	{
		m_FocusDecal.SetFocused(value);
		m_FocusDecal.Refresh(Node, IsTravelAvailable.Value);
	}

	protected override Vector3 GetEntityPosition()
	{
		return m_LastKnownPosition;
	}

	protected override void OnUpdateHandler()
	{
		IProcessionalMapModel current = ProcessionalMapModel.Current;
		bool flag = ProcessionalMapNodeOvertipVM.MapIsInteractive && (current?.CanTravelTo(Node) ?? false);
		if (flag)
		{
			m_LastKnownPosition = Node.Position;
		}
		base.OnUpdateHandler();
		IsTravelAvailable.Value = flag;
		m_FocusDecal.Refresh(Node, flag);
	}

	public void Travel()
	{
		if (UINetUtility.IsControlMainCharacterWithWarning())
		{
			ProcessionalMapModel.Current?.TravelTo(Node);
		}
	}
}
