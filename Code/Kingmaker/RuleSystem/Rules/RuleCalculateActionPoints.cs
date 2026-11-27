using System;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem.Core;

namespace Kingmaker.RuleSystem.Rules;

public class RuleCalculateActionPoints : RulebookEvent, IRuleCalculatePoints
{
	private readonly bool m_IsTurnBased;

	public int MaxPointsBonus { get; set; }

	public int RegenBonus { get; set; }

	public bool SetUpperLimit { get; set; }

	public int UppLimitValue { get; set; }

	public bool OverrideMaxPoints { get; set; }

	public int MaxPointsOverrideValue { get; set; }

	public int Result { get; private set; }

	private int MaxPointsOverride => Math.Max(0, MaxPointsOverrideValue);

	public RuleCalculateActionPoints([NotNull] MechanicEntity initiator, bool isTurnBased)
		: base(initiator)
	{
		m_IsTurnBased = isTurnBased;
		UppLimitValue = int.MaxValue;
	}

	public override void OnTrigger(RulebookEventContext context)
	{
		if (base.Initiator is StarshipEntity starshipEntity)
		{
			int val = CalculateMaxPoints(starshipEntity.CombatState.WarhammerInitialAPYellow);
			Result = Math.Min(starshipEntity.CombatState.ActionPointsYellow, val);
		}
		else if (base.Initiator is UnitEntity unitEntity)
		{
			int val2 = (OverrideMaxPoints ? MaxPointsOverride : ((int)unitEntity.CombatState.WarhammerInitialAPYellow));
			int num = CalculateMaxPoints(unitEntity.CombatState.WarhammerInitialAPYellow);
			int num2 = Math.Max(BlueprintWarhammerRoot.Instance.CombatRoot.BaseActionPointsRegen, val2);
			Result = (m_IsTurnBased ? Math.Min(unitEntity.CombatState.ActionPointsYellow + num2 + RegenBonus, num) : num);
		}
		if (SetUpperLimit)
		{
			Result = Math.Min(Result, UppLimitValue);
		}
	}

	private int CalculateMaxPoints(int initialPoints)
	{
		if (OverrideMaxPoints)
		{
			return Math.Clamp(MaxPointsOverride + MaxPointsBonus, 0, MaxPointsOverride);
		}
		return Math.Max(initialPoints + MaxPointsBonus, 0);
	}
}
