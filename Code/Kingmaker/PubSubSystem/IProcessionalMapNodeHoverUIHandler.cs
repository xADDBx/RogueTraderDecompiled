using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IProcessionalMapNodeHoverUIHandler : ISubscriber
{
	void HandleProcessionalMapNodeHoverChanged(ProcessionalMapObjectEntity node, bool isHover);
}
