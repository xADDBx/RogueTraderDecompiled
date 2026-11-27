using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.UnitLogic.FactLogic;

public interface IAnimationEventHandler<TTag> : IAnimationEventHandler, ISubscriber<IMechanicEntity>, ISubscriber, IEventTag<IAnimationEventHandler, TTag>
{
}
