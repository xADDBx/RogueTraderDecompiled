using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IProcessionalMapNodeNameHandler : ISubscriber<ProcessionalMapObjectEntity>, ISubscriber
{
	void HandleProcessionalMapNodeNameChanged();
}
