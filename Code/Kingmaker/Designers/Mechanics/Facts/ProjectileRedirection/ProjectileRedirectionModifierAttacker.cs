using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem.Rules.AttackRedirection;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts.ProjectileRedirection;

[TypeId("38cd0059878af6e47a353ad77ee6df00")]
[KDB("Сторона атакующего: ставится на факт того, кто стреляет, и меняет шанс перенаправления его выстрелов. Перенаправление даёт шанс отправить дальнюю атаку по цели в другое существо в радиусе 5 клеток, а если подходящих целей рядом нет — в пол (только визуально). Бросается раньше остальных защит (после шанса попадания и укрытия, до уклонения): если сработало, атака на этом заканчивается — урона нет, уклонение, парирование и блок не бросаются. Не работает на площадных атаках и на всём, что не является дальней атакой. Несколько таких компонентов на носителе складываются.")]
public class ProjectileRedirectionModifierAttacker : ProjectileRedirectionModifier, ITargetRulebookHandler<RuleCalculateAttackRedirectionChance>, IRulebookHandler<RuleCalculateAttackRedirectionChance>, ISubscriber, ITargetRulebookSubscriber, IHashable
{
	public void OnEventAboutToTrigger(RuleCalculateAttackRedirectionChance evt)
	{
		TryApply(evt);
	}

	public void OnEventDidTrigger(RuleCalculateAttackRedirectionChance evt)
	{
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
