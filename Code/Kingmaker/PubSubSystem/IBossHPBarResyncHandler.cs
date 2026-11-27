using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IBossHPBarResyncHandler : ISubscriber
{
	void HandleBossHPBarResync();
}
