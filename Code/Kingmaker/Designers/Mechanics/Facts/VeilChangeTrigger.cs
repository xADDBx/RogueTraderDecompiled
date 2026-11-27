using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[AllowedOn(typeof(BlueprintUnitFact))]
[TypeId("25e8cd92c4864e0eab9af83d27a65b52")]
[KDB("Триггер изменения завесы, срабатывающий ВО ВРЕМЯ расчёта правила RuleCalculateVeilCount — то есть ДО того, как счётчик завесы обновлён. Геттеры текущего значения завесы внутри экшенов вернут СТАРОЕ значение. Может назначать таргетом экшенов инициатора изменения завесы (AssingVeilChangeInitiatorAsTarget). Если нужно сработать ПОСЛЕ обновления счётчика (с УЖЕ НОВЫМ значением) на носителе фичи — используйте VeilThicknessChangedTrigger.")]
public class VeilChangeTrigger : UnitFactComponentDelegate, IGlobalRulebookHandler<RuleCalculateVeilCount>, IRulebookHandler<RuleCalculateVeilCount>, ISubscriber, IGlobalRulebookSubscriber, IHashable
{
	private class ComponentData : IEntityFactComponentTransientData
	{
		public int OldVeil { get; set; }
	}

	[KDB("Экшены при любом изменении значения завесы (и вверх, и вниз).")]
	public ActionList ActionsOnVeilChange;

	[KDB("Экшены, когда завеса выросла.")]
	public ActionList ActionsOnMoreVeil;

	[KDB("Экшены, когда завеса упала.")]
	public ActionList ActionsOnLessVeil;

	[KDB("Экшены, когда значение завесы не изменилось.")]
	public ActionList ActionsOnUnchaingedVeil;

	[KDB("Если установлено — таргетом экшенов будет юнит-инициатор изменения завесы, иначе носитель фичи.")]
	public bool AssingVeilChangeInitiatorAsTarget;

	public void OnEventAboutToTrigger(RuleCalculateVeilCount evt)
	{
		RequestTransientData<ComponentData>().OldVeil = Game.Instance.TurnController.VeilThicknessCounter.Value;
	}

	public void OnEventDidTrigger(RuleCalculateVeilCount evt)
	{
		ComponentData componentData = RequestTransientData<ComponentData>();
		if (evt.Result == componentData.OldVeil)
		{
			base.Fact.RunActionInContext(ActionsOnUnchaingedVeil, AssingVeilChangeInitiatorAsTarget ? evt.InitiatorUnit : base.Owner);
			return;
		}
		BaseUnitEntity initiatorUnit = evt.InitiatorUnit;
		if ((initiatorUnit == null || !initiatorUnit.IsPreview) && !base.Owner.IsPreview)
		{
			base.Fact.RunActionInContext(ActionsOnVeilChange, AssingVeilChangeInitiatorAsTarget ? evt.InitiatorUnit : base.Owner);
			if (evt.Result > componentData.OldVeil)
			{
				base.Fact.RunActionInContext(ActionsOnMoreVeil, AssingVeilChangeInitiatorAsTarget ? evt.InitiatorUnit : base.Owner);
			}
			if (evt.Result < componentData.OldVeil)
			{
				base.Fact.RunActionInContext(ActionsOnLessVeil, AssingVeilChangeInitiatorAsTarget ? evt.InitiatorUnit : base.Owner);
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
