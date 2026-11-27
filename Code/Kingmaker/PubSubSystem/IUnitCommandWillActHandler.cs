using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Commands.Base;

namespace Kingmaker.PubSubSystem;

public interface IUnitCommandWillActHandler : ISubscriber<IMechanicEntity>, ISubscriber
{
	void HandleUnitCommandWillAct(AbstractUnitCommand command);
}
