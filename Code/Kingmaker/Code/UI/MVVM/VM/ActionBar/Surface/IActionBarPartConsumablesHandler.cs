using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.Code.UI.MVVM.VM.ActionBar.Surface;

public interface IActionBarPartConsumablesHandler : ISubscriber
{
	void HandleOpenGrenadeReload(BaseUnitEntity unit);

	void HandleOfferGrenadeReload(BaseUnitEntity unit);

	void HandleNoGrenadesOnBelt(BaseUnitEntity unit);
}
