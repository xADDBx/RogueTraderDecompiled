using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IAreaEffectPatternChangedHandler : ISubscriber<IAreaEffectEntity>, ISubscriber
{
	void HandleAreaEffectPatternChanged();
}
