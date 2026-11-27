using System;
using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;

public class ProcessionalOvertipsVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IProcessionalMapCurrentNodeHandler, ISubscriber, IProcessionalMapNodeVisibilityHandler, ISubscriber<ProcessionalMapObjectEntity>
{
	public readonly ProcessionalMapNodeOvertipVM NodeOvertipVM;

	public readonly ReactiveCollection<ProcessionalMapNeighbourOvertipVM> NeighbourOvertips = new ReactiveCollection<ProcessionalMapNeighbourOvertipVM>();

	public ProcessionalOvertipsVM()
	{
		AddDisposable(NodeOvertipVM = new ProcessionalMapNodeOvertipVM());
		AddDisposable(EventBus.Subscribe(this));
		RebuildNeighbours();
	}

	protected override void DisposeImplementation()
	{
		ClearNeighbours();
	}

	public void HandleProcessionalMapCurrentNodeChanged()
	{
		RebuildNeighbours();
	}

	public void HandleProcessionalMapNodeVisibilityChanged()
	{
		SyncNeighbours();
	}

	private void RebuildNeighbours()
	{
		ClearNeighbours();
		SyncNeighbours();
	}

	private void SyncNeighbours()
	{
		IReadOnlyList<IProcessionalMapNodeModel> readOnlyList = ProcessionalMapModel.Current?.Neighbours;
		if (readOnlyList == null)
		{
			return;
		}
		for (int i = 0; i < readOnlyList.Count; i++)
		{
			IProcessionalMapNodeModel processionalMapNodeModel = readOnlyList[i];
			if (processionalMapNodeModel != null && !HasNeighbour(processionalMapNodeModel))
			{
				NeighbourOvertips.Add(new ProcessionalMapNeighbourOvertipVM(processionalMapNodeModel));
			}
		}
	}

	private bool HasNeighbour(IProcessionalMapNodeModel node)
	{
		foreach (ProcessionalMapNeighbourOvertipVM neighbourOvertip in NeighbourOvertips)
		{
			if (neighbourOvertip.Node == node)
			{
				return true;
			}
		}
		return false;
	}

	private void ClearNeighbours()
	{
		foreach (ProcessionalMapNeighbourOvertipVM neighbourOvertip in NeighbourOvertips)
		{
			neighbourOvertip.Dispose();
		}
		NeighbourOvertips.Clear();
	}
}
