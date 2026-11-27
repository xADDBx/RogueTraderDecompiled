using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IEtudeCounterResyncHandler : ISubscriber
{
	void HandleEtudeCounterResync();
}
