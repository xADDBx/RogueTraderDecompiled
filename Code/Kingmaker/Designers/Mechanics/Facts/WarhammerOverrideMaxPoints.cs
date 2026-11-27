using System;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility.Attributes;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[AllowMultipleComponents]
[AllowedOn(typeof(BlueprintUnitFact))]
[TypeId("c60cd7d40f454c8c91fc963cd054d9cd")]
[KDB("Компонент для установки нового значения для максимальных ОП и/или ОД. В отличии от WarhammerBonusMovementPoints и WarhammerBonusActionPoints использует контекстные переменные и жестко устанавливает максимум как указано в переменной (больше стать никак не сможет).")]
public class WarhammerOverrideMaxPoints : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculateActionPoints>, IRulebookHandler<RuleCalculateActionPoints>, ISubscriber, IInitiatorRulebookSubscriber, IInitiatorRulebookHandler<RuleCalculateMovementPoints>, IRulebookHandler<RuleCalculateMovementPoints>, IHashable
{
	public bool OverrideMaxActionPoints;

	[ShowIf("OverrideMaxActionPoints")]
	public ContextValue MaxActionPointsOverride = new ContextValue();

	public bool OverrideMaxMovementPoints;

	[ShowIf("OverrideMaxMovementPoints")]
	public ContextValue MaxMovementPointsOverride = new ContextValue();

	public void OnEventAboutToTrigger(RuleCalculateActionPoints evt)
	{
		if (OverrideMaxActionPoints)
		{
			OverrideMaxPointsValue(evt, MaxActionPointsOverride.Calculate(base.Context));
		}
	}

	public void OnEventDidTrigger(RuleCalculateActionPoints evt)
	{
	}

	public void OnEventAboutToTrigger(RuleCalculateMovementPoints evt)
	{
		if (OverrideMaxMovementPoints)
		{
			OverrideMaxPointsValue(evt, MaxMovementPointsOverride.Calculate(base.Context));
		}
	}

	public void OnEventDidTrigger(RuleCalculateMovementPoints evt)
	{
	}

	private static void OverrideMaxPointsValue(IRuleCalculatePoints evt, int maxPoints)
	{
		int num = Math.Max(0, maxPoints);
		evt.MaxPointsOverrideValue = (evt.OverrideMaxPoints ? Math.Min(evt.MaxPointsOverrideValue, num) : num);
		evt.OverrideMaxPoints = true;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
