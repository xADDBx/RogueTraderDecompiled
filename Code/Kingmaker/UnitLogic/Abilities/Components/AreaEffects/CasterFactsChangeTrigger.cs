using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components.AreaEffects;

[AllowedOn(typeof(BlueprintAbilityAreaEffect))]
[AllowMultipleComponents]
[TypeId("1a47fb12fa25dd8489ed2877f80f0acb")]
[KDB("Запускает списки экшнов, когда у КАСТЕРА этой арии появляется или пропадает нужный факт — так ария реагирует, например, на баф, от которого зависят условия внутри её списков. Сама ария доступна экшнам через контекст, Target — кастер. Реагирует на любой источник факта, а не только на конкретную абилку. ВАЖНО: список отслеживаемых фактов надо держать согласованным с условиями внутри экшнов — если условие читает факт, которого нет в списке, обновление по нему не придёт.")]
public class CasterFactsChangeTrigger : EntityFactComponentDelegate<AreaEffectEntity>, IEntityGainFactHandler, ISubscriber<IMechanicEntity>, ISubscriber, IEntityLostFactHandler, IHashable
{
	[SerializeField]
	[KDB("Факты кастера, за которыми следим. Пустой список — реагировать на любой факт кастера.")]
	private BlueprintUnitFactReference[] m_CheckedFacts = Array.Empty<BlueprintUnitFactReference>();

	[KDB("Выполняется, когда у кастера появился отслеживаемый факт.")]
	public ActionList OnFactGainedActions;

	[KDB("Выполняется, когда у кастера пропал отслеживаемый факт.")]
	public ActionList OnFactLostActions;

	public void HandleEntityGainFact(EntityFact fact)
	{
		HandleCasterFactChanged(fact, gained: true);
	}

	public void HandleEntityLostFact(EntityFact fact)
	{
		HandleCasterFactChanged(fact, gained: false);
	}

	private void HandleCasterFactChanged(EntityFact fact, bool gained)
	{
		AreaEffectEntity owner = base.Owner;
		if (fact.Owner != null && fact.Owner == owner.Context?.MaybeCaster && (m_CheckedFacts.Length == 0 || m_CheckedFacts.HasReference(fact.Blueprint as BlueprintUnitFact)))
		{
			AreaEffectActions.Run(gained ? OnFactGainedActions : OnFactLostActions, owner.Context, owner);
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
