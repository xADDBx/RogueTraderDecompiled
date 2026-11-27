using JetBrains.Annotations;

namespace Kingmaker.UnitLogic.Abilities.Components.Base;

public interface IAbilityAoEPatternProviderPerCast
{
	[CanBeNull]
	IAbilityAoEPatternProvider GetPatternProvider([NotNull] AbilityData ability);
}
