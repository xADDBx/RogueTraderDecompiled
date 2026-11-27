using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace Kingmaker.UnitLogic.Abilities.Components;

public static class AbilityCanTargetPointWithDestructibleCoversExtensions
{
	public static bool CanTargetPointWithDestructibleCovers([CanBeNull] this AbilityData ability)
	{
		if (ability != null)
		{
			return ability.Blueprint.CanTargetPointWithDestructibleCovers();
		}
		return false;
	}

	public static bool CanTargetPointWithDestructibleCovers([CanBeNull] this BlueprintAbility blueprint)
	{
		return blueprint?.GetComponent<AbilityCanTargetPointWithDestructibleCovers>() != null;
	}
}
