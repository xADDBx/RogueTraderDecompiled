using Kingmaker.Code.UI.MVVM.View.ServiceWindows.Inventory.Console;
using Kingmaker.Items;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.View.ActionBar.Console;

public class SurfaceActionBarReloadGrenadeSlotConsoleView : InventorySlotConsoleView
{
	public readonly ReactiveCommand<ItemEntity> ConfirmCommand = new ReactiveCommand<ItemEntity>();

	protected override void OnClick()
	{
		ConfirmCommand.Execute(base.ViewModel.ItemEntity);
	}
}
