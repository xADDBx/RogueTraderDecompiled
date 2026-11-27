using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.PatternAttack;

namespace Kingmaker.UnitLogic.Abilities.Components;

[AllowedOn(typeof(BlueprintAbility))]
[KDB("Прицел абилки принимает форму паттерна первой гранаты на поясе. Меняет только прицел. Пустой пояс —\r\nприцел без паттерна.")]
[TypeId("f66c690df53171c4ba3efa9742f4acb5")]
public class AbilityAoEPatternFromGrenadeOnBelt : BlueprintComponent, IAbilityAoEPatternProviderPerCast
{
	private readonly Dictionary<AbilityAoEPatternSettings, AbilityAoEPatternSettings> m_ClonesBySource = new Dictionary<AbilityAoEPatternSettings, AbilityAoEPatternSettings>();

	[CanBeNull]
	public IAbilityAoEPatternProvider GetPatternProvider(AbilityData ability)
	{
		IAbilityAoEPatternProvider abilityAoEPatternProvider = GrenadeBeltHelper.GetGrenadeAbility(GrenadeBeltHelper.GetFirstGrenade(ability.Caster as BaseUnitEntity))?.PatternSettings;
		if (!(abilityAoEPatternProvider is AbilityAoEPatternSettings abilityAoEPatternSettings))
		{
			return abilityAoEPatternProvider;
		}
		if (!m_ClonesBySource.TryGetValue(abilityAoEPatternSettings, out var value))
		{
			value = abilityAoEPatternSettings.Clone();
			m_ClonesBySource[abilityAoEPatternSettings] = value;
		}
		return value;
	}
}
