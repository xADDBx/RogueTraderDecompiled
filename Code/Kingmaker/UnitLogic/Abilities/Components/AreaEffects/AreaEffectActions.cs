using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Mechanics;

namespace Kingmaker.UnitLogic.Abilities.Components.AreaEffects;

public static class AreaEffectActions
{
	public static void Run(ActionList actions, MechanicsContext context, AreaEffectEntity areaEffect)
	{
		if (actions == null || !actions.HasActions || context == null)
		{
			return;
		}
		MechanicEntity mechanicEntity = areaEffect.Context?.MaybeCaster;
		using (ContextData<AreaEffectContextData>.Request().Setup(areaEffect))
		{
			using ((mechanicEntity != null) ? context.GetDataScope(mechanicEntity) : context.GetDataScope())
			{
				actions.Run();
			}
		}
	}
}
