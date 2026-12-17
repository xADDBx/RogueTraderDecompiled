using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface ICameraFocusOnEntityHandler : ISubscriber<IMechanicEntity>, ISubscriber
{
	void HandleCameraFocusOnEntity(float flyTime, float observeTime);
}
