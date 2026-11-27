using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IProcessionalMapTravelStartedHandler : ISubscriber
{
	void HandleProcessionalMapTravelStarted();
}
