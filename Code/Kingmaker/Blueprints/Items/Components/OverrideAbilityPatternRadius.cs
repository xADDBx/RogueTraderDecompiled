using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.UnitLogic.Progression.Features;
using Kingmaker.Utility.Attributes;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Blueprints.Items.Components;

[AllowedOn(typeof(BlueprintFeature))]
[TypeId("71fde9053294485a949e7871e904782f")]
[KDB("Компонент для оверрайда значений радиуса у паттернов абилок. По умолчанию перезаписывает настройки у всех паттернов всех абилок владельца! Для регулирования у каких абилок или какие паттерны надо заоверрайдить используется поле Restriction.\nНЕ предназанчен для добавления на БП абилок!")]
public class OverrideAbilityPatternRadius : UnitFactComponentDelegate, IHashable
{
	public enum RadiusOverrideType
	{
		Add,
		Set
	}

	[KDB("Ограничение где и/или у чего должен быть заоверрайжен радиус. Пустой Restriction приведет к оверрайду раудиуса у всех паттернов владельца БП!")]
	public RestrictionCalculator Restriction = new RestrictionCalculator();

	[KDB("Как именно переопределить радиус у паттерна:\n  * Add - добавит значение к текущему радиусу, указанному в настройках паттерна;\n  * Set - целиком заменит значение радиуса на новое.")]
	public RadiusOverrideType OverrideType;

	[ShowIf("ShouldAddToRadius")]
	[KDB("Значение, которое будет добавлено к текущему радиусу, указанному в настройках паттерна")]
	public ContextValue AddToRadius;

	[ShowIf("ShouldSetNewRadius")]
	[KDB("Значение, которое целиком заменит радиус на новое")]
	public ContextValue RadiusOverride;

	private bool ShouldAddToRadius => OverrideType == RadiusOverrideType.Add;

	private bool ShouldSetNewRadius => OverrideType == RadiusOverrideType.Set;

	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<PartAbilityPatternSettings>().Add(this);
	}

	protected override void OnDeactivate()
	{
		base.Owner.GetOptional<PartAbilityPatternSettings>()?.Remove(this);
	}

	public AoEPattern OverrideRadius(AbilityData ability, AoEPattern originPattern)
	{
		if (!Restriction.IsPassed(base.Fact, base.Context, null, ability))
		{
			return originPattern;
		}
		if (ShouldAddToRadius)
		{
			int num = AddToRadius.Calculate(base.Context);
			return AoEPattern.CopyAndOverrideRadius(originPattern, Mathf.Max(0, originPattern.Radius + num));
		}
		int b = RadiusOverride.Calculate(base.Context);
		return AoEPattern.CopyAndOverrideRadius(originPattern, Mathf.Max(0, b));
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
