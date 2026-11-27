using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.RuleSystem.Rules.AttackRedirection;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Facts;
using Kingmaker.UnitLogic.Progression.Features;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts.ProjectileRedirection;

[AllowMultipleComponents]
[AllowedOn(typeof(BlueprintBuff))]
[AllowedOn(typeof(BlueprintFeature))]
[AllowedOn(typeof(BlueprintAbility))]
[TypeId("0f74ec58985dbfb42b4c09963949c565")]
public abstract class ProjectileRedirectionModifier : MechanicEntityFactComponentDelegate, IHashable
{
	[KDB("Условие, при котором компонент вносит свой вклад. Проверяется по носителю, по перенаправляемой атаке и по абилке, которой стреляют.")]
	public RestrictionCalculator Restrictions = new RestrictionCalculator();

	[KDB("Шанс перенаправления в процентах. Складывается с шансом от других таких же компонентов.")]
	public ContextValue RedirectionChance;

	[SerializeField]
	[KDB("Перенаправлять только во врагов носителя. Выключено — целью может стать любое существо поблизости. Если подходящих целей нет, выстрел уходит в пол.")]
	protected bool m_OnlyEnemies;

	[SerializeField]
	[KDB("Перенаправление срабатывает всегда, шанс считается равным 100%.")]
	protected bool m_AlwaysRedirect;

	[SerializeField]
	[KDB("Перенаправление не срабатывает никогда. Сильнее Always Redirect на любом компоненте.")]
	protected bool m_NeverRedirect;

	protected void TryApply(RuleCalculateAttackRedirectionChance rule)
	{
		if (Restrictions.IsPassed(base.Fact, rule, rule.Ability))
		{
			rule.RedirectionValueModifiers.Add(RedirectionChance.Calculate(base.Context), base.Fact);
			if (m_OnlyEnemies)
			{
				rule.OnlyEnemiesModifier.Add(base.Fact);
			}
			if (m_AlwaysRedirect)
			{
				rule.AutoRedirectModifier.Add(base.Fact);
			}
			if (m_NeverRedirect)
			{
				rule.NeverRedirectModifier.Add(base.Fact);
			}
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
