using Kingmaker.PubSubSystem.Core.Interfaces;

namespace Kingmaker.PubSubSystem;

public interface IVeilThicknessChangedHandler : ISubscriber
{
	void HandleVeilThicknessValueChanged(int delta, int value);
}
