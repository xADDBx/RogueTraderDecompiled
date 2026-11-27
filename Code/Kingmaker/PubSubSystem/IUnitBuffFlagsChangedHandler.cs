using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Buffs;

namespace Kingmaker.PubSubSystem;

public interface IUnitBuffFlagsChangedHandler : ISubscriber<IBaseUnitEntity>, ISubscriber
{
	void HandleBuffFlagsChanged(Buff buff);
}
public interface IUnitBuffFlagsChangedHandler<TTag> : IEventTag<IUnitBuffFlagsChangedHandler, TTag>, IUnitBuffFlagsChangedHandler, ISubscriber<IBaseUnitEntity>, ISubscriber, IEntitySubscriber
{
}
