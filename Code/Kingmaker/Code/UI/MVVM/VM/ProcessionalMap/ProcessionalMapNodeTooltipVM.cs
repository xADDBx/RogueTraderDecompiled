using System;
using Kingmaker.GameModes;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;

public class ProcessionalMapNodeTooltipVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IProcessionalMapNodeHoverUIHandler, ISubscriber
{
	public readonly ReactiveProperty<ProcessionalMapObjectEntity> HoveredNode = new ReactiveProperty<ProcessionalMapObjectEntity>();

	public ProcessionalMapNodeTooltipVM()
	{
		AddDisposable(EventBus.Subscribe(this));
	}

	protected override void DisposeImplementation()
	{
		HoveredNode.Value = null;
	}

	public void HandleProcessionalMapNodeHoverChanged(ProcessionalMapObjectEntity node, bool isHover)
	{
		if (!isHover)
		{
			if (HoveredNode.Value == node)
			{
				HoveredNode.Value = null;
			}
		}
		else
		{
			HoveredNode.Value = (CanShowTooltip(node) ? node : null);
		}
	}

	private static bool CanShowTooltip(ProcessionalMapObjectEntity node)
	{
		if (node == null || !node.IsVisibleOnMap || string.IsNullOrEmpty(node.AuthoredName))
		{
			return false;
		}
		if (!Game.HasInstance || !Game.Instance.IsControllerMouse)
		{
			return false;
		}
		if (Game.Instance.CurrentMode == GameModeType.ProcessionalMap)
		{
			return !Game.Instance.ProcessionalMapController.IsTravelling;
		}
		return false;
	}
}
