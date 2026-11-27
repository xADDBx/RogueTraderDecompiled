using System;
using Kingmaker.Blueprints.Classes.Experience;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;

namespace Kingmaker.AI.AreaScanning;

public static class AiMovePointsHelper
{
	private const int SwarmMaxMove = 3;

	private const int CommonMaxMove = 4;

	private const int Unlimited = 1000;

	public static int GetMaxMovePoints(DecisionContext context)
	{
		int val = (int)context.Unit.CombatState.ActionPointsBlue;
		val = Math.Min(GetLimitByDifficultyType(context.Unit.Blueprint.DifficultyType), val);
		BlueprintAbility ability = (context.ConsideringAbility ?? context.Ability)?.Blueprint;
		AbilitySettings abilitySettings = context.Unit.GetBrainOptional()?.Blueprint?.GetCustomAbilitySettings(ability);
		if (abilitySettings != null && abilitySettings.HasMovePointsLimit)
		{
			val = Math.Min(abilitySettings.MovePointsLimit, val);
		}
		return val;
	}

	private static int GetLimitByDifficultyType(UnitDifficultyType difficultyType)
	{
		return difficultyType switch
		{
			UnitDifficultyType.Swarm => 3, 
			UnitDifficultyType.Common => 4, 
			_ => 1000, 
		};
	}
}
