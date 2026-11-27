using System;
using JetBrains.Annotations;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Parts;
using UnityEngine;

namespace Kingmaker.RuleSystem.Rules;

public class RuleCalculateMovementPoints : RulebookEvent, IRuleCalculatePoints
{
	public int Result { get; set; }

	public int Bonus { get; set; }

	public float Modifier { get; set; }

	public bool SetUpperLimit { get; set; }

	public int UppLimitValue { get; set; }

	public bool OverrideMaxPoints { get; set; }

	public int MaxPointsOverrideValue { get; set; }

	private int MaxPointsOverride => Math.Max(0, MaxPointsOverrideValue);

	public RuleCalculateMovementPoints([NotNull] MechanicEntity initiator)
		: base(initiator)
	{
		Modifier = 1f;
		UppLimitValue = int.MaxValue;
	}

	public override void OnTrigger(RulebookEventContext context)
	{
		if (base.Initiator is StarshipEntity starshipEntity)
		{
			Result = starshipEntity.Navigation.CurrentSpeed;
		}
		else
		{
			ModifiableValue modifiableValue = ((MechanicEntity)base.Initiator).GetCombatStateOptional()?.WarhammerInitialAPBlue;
			int num = ((modifiableValue != null) ? ((int)modifiableValue) : 0);
			int num2 = (OverrideMaxPoints ? MaxPointsOverride : num);
			Result = Mathf.RoundToInt((float)(num2 + Bonus) * Modifier);
		}
		if (OverrideMaxPoints)
		{
			Result = Math.Min(Result, MaxPointsOverride);
		}
		if (!(base.Initiator is StarshipEntity))
		{
			int num3 = ((MechanicEntity)base.Initiator).GetOrCreate<UnitPartJumpAsideDodge>()?.SpentMovePoints ?? 0;
			Result -= num3;
		}
		if (SetUpperLimit)
		{
			Result = Math.Min(Result, UppLimitValue);
		}
		Result = Math.Max(Result, 0);
	}
}
