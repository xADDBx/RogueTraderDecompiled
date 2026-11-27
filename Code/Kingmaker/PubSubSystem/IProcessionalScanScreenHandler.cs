using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IProcessionalScanScreenHandler : ISubscriber
{
	void HandleOpenScan();
}
