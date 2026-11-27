using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IProcessionalMapNodeVisibilityHandler : ISubscriber<ProcessionalMapObjectEntity>, ISubscriber
{
	void HandleProcessionalMapNodeVisibilityChanged();
}
