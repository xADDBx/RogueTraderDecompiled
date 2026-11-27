using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace Kingmaker.UnitLogic.Abilities;

public interface IContourProvider
{
	ReferenceArrayProxy<BlueprintAbility> ContourAbilities { get; }

	bool MatchesForPreview(AbilityData ability);
}
