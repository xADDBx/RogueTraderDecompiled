using Kingmaker.EntitySystem.Entities;

namespace Kingmaker.Globalmap.Interaction;

public interface IStarSystemInteraction
{
	bool IsVisible();

	bool IsInteractable();

	void Interact(MechanicEntity entity);
}
