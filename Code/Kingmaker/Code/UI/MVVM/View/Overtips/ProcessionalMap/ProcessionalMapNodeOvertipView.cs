using Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap;

public abstract class ProcessionalMapNodeOvertipView : BaseOvertipView<ProcessionalMapNodeOvertipVM>
{
	protected override bool CheckVisibility => base.ViewModel.IsVisible.Value;
}
