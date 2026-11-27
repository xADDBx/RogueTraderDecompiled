using System;
using Kingmaker.Code.UI.MVVM.VM.UIVisibility;
using Kingmaker.Code.UI.MVVM.VM.VariativeInteraction;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.View.MapObjects;
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;

public class ProcessionalMapDynamicPartVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IVariativeInteractionUIHandler, ISubscriber, IAreaHandler
{
	public readonly UIVisibilityVM UIVisibilityVM;

	public readonly ReactiveProperty<VariativeInteractionVM> VariativeInteractionVM = new ReactiveProperty<VariativeInteractionVM>();

	public readonly ReactiveProperty<ProcessionalOvertipsVM> OvertipsVM = new ReactiveProperty<ProcessionalOvertipsVM>();

	public readonly ProcessionalMapNodeTooltipVM NodeTooltipVM;

	public ProcessionalMapDynamicPartVM()
	{
		AddDisposable(UIVisibilityVM = new UIVisibilityVM());
		AddDisposable(NodeTooltipVM = new ProcessionalMapNodeTooltipVM());
		AddDisposable(EventBus.Subscribe(this));
		CreateOvertips();
	}

	protected override void DisposeImplementation()
	{
		DisposeVariativeInteraction();
		DisposeOvertips();
	}

	public void OnAreaDidLoad()
	{
		CreateOvertips();
	}

	public void OnAreaBeginUnloading()
	{
		DisposeOvertips();
		NodeTooltipVM.HoveredNode.Value = null;
	}

	public void HandleInteractionRequest(MapObjectView mapObjectView)
	{
		VariativeInteractionVM.Value = new VariativeInteractionVM(mapObjectView, DisposeVariativeInteraction);
	}

	private void DisposeVariativeInteraction()
	{
		VariativeInteractionVM.Value?.Dispose();
		VariativeInteractionVM.Value = null;
	}

	private void CreateOvertips()
	{
		DisposeOvertips();
		OvertipsVM.Value = new ProcessionalOvertipsVM();
	}

	private void DisposeOvertips()
	{
		OvertipsVM.Value?.Dispose();
		OvertipsVM.Value = null;
	}
}
