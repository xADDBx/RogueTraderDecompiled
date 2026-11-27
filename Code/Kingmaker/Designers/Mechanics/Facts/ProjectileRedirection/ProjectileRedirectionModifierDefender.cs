using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem.Rules.AttackRedirection;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts.ProjectileRedirection;

[TypeId("86e8f761143b23d4fa8d983f985dfbc1")]
[KDB("Сторона защищающегося: ставится на факт того, по кому стреляют, — основной вариант для щитов и баффов. Перенаправление даёт шанс отправить дальнюю атаку по цели в другое существо в радиусе 5 клеток, а если подходящих целей рядом нет — в пол (только визуально). Бросается раньше остальных защит (после шанса попадания и укрытия, до уклонения): если сработало, атака на этом заканчивается — урона нет, уклонение, парирование и блок не бросаются. Не работает на площадных атаках и на всём, что не является дальней атакой. Несколько таких компонентов на носителе складываются.")]
public class ProjectileRedirectionModifierDefender : ProjectileRedirectionModifier, IInitiatorRulebookHandler<RuleCalculateAttackRedirectionChance>, IRulebookHandler<RuleCalculateAttackRedirectionChance>, ISubscriber, IInitiatorRulebookSubscriber, IHashable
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
