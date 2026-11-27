using Kingmaker.EntitySystem.Persistence;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Owlcat.Runtime.UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.Space;

public static class ForceOpenVoidshipUpgrade
{
	public static void TryOpen()
	{
		Player player = Game.Instance.Player;
		if (!player.IsForceOpenVoidshipUpgrade)
		{
			return;
		}
		player.IsForceOpenVoidshipUpgrade = false;
		if (!player.CanAccessStarshipInventory)
		{
			return;
		}
		DelayedInvoker.InvokeWhenTrue(delegate
		{
			EventBus.RaiseEvent(delegate(IShipCustomizationForceUIHandler h)
			{
				h.HandleForceOpenShipCustomization();
			});
		}, () => !LoadingProcess.Instance.IsLoadingScreenActive);
	}
}
