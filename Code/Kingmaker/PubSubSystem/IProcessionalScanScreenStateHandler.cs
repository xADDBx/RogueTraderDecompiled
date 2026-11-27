using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IProcessionalScanScreenStateHandler : ISubscriber
{
	void HandleProcessionalScanScreenStateChanged(bool isOpen);
}
