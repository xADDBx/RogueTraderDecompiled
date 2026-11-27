using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.AttackRedirection;

namespace Kingmaker.EntitySystem.Properties.Getters;

[TypeId("c6baba1bd5d7d67478662e85146a6007")]
[KDB("Шанс перенаправления снаряда (0–100) для существа, по которому стреляют. Учитывает компоненты перенаправления и у защищающегося, и у стрелка: Always Redirect даёт 100, Never Redirect — 0.")]
public class ProjectileRedirectionChanceGetter : MechanicEntityPropertyGetter, PropertyContextAccessor.ITargetByType, PropertyContextAccessor.IRequired, PropertyContextAccessor.IBase, PropertyContextAccessor.IOptionalAbility, PropertyContextAccessor.IOptional
{
	[KDB("Кто стреляет. Абилка, которой стреляют, берётся из контекста, если он есть.")]
	public PropertyTargetType Attacker;

	[KDB("Шанс против абстрактной атаки, без стрелка и абилки. Компоненты стрелка не учитываются, а условия, проверяющие атаку или абилку, могут не пройти.")]
	public bool NoTarget;

	protected override int GetBaseValue()
	{
		if (!(base.CurrentEntity is UnitEntity defender))
		{
			return 0;
		}
		if (NoTarget)
		{
			return Rulebook.Trigger(new RuleCalculateAttackRedirectionChance(defender)).Result;
		}
		if (!(this.GetTargetByType(Attacker) is MechanicEntity attacker))
		{
			return 0;
		}
		return Rulebook.Trigger(new RuleCalculateAttackRedirectionChance(defender, attacker, this.GetAbility())).Result;
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		if (!NoTarget)
		{
			return "Projectile redirection of " + FormulaTargetScope.Current + " against " + Attacker.Colorized();
		}
		return "Projectile redirection of " + FormulaTargetScope.Current + " against abstract attack";
	}
}
