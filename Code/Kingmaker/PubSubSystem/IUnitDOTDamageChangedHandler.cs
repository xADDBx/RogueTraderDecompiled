using Code.Enums;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IUnitDOTDamageChangedHandler : ISubscriber<IMechanicEntity>, ISubscriber
{
	void HandleDOTDamageChanged(DOT dotType);
}
public interface IUnitDOTDamageChangedHandler<TTag> : IEventTag<IUnitDOTDamageChangedHandler, TTag>, IUnitDOTDamageChangedHandler, ISubscriber<IMechanicEntity>, ISubscriber, IEntitySubscriber
{
}
