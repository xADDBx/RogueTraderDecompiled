using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IProcessionalMapCurrentNodeHandler : ISubscriber
{
	void HandleProcessionalMapCurrentNodeChanged();
}
