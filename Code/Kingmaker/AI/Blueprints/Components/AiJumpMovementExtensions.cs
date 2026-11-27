using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.Mechanics.Actions;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Mechanics.Actions;

namespace Kingmaker.AI.Blueprints.Components;

public static class AiJumpMovementExtensions
{
	public const int MaxJumpActionSearchDepth = 4;

	public static bool IsAiJumpMovement([CanBeNull] this AbilityData ability)
	{
		if (ability != null)
		{
			return ability.Blueprint.IsAiJumpMovement();
		}
		return false;
	}

	public static bool IsAiJumpMovement([CanBeNull] this BlueprintAbility blueprint)
	{
		return blueprint?.GetComponent<AiJumpMovement>() != null;
	}

	[CanBeNull]
	public static ContextActionJumpToTarget GetJumpActionUncached([CanBeNull] this BlueprintAbility blueprint)
	{
		if (blueprint == null)
		{
			return null;
		}
		BlueprintComponent[] componentsArray = blueprint.ComponentsArray;
		for (int i = 0; i < componentsArray.Length; i++)
		{
			if (componentsArray[i] is AbilityEffectRunAction abilityEffectRunAction)
			{
				ContextActionJumpToTarget contextActionJumpToTarget = FindJumpAction(abilityEffectRunAction.Actions, 0);
				if (contextActionJumpToTarget != null)
				{
					return contextActionJumpToTarget;
				}
			}
		}
		return null;
	}

	[CanBeNull]
	private static ContextActionJumpToTarget FindJumpAction([CanBeNull] ActionList actions, int depth)
	{
		if (actions == null || !actions.HasActions || depth > 4)
		{
			return null;
		}
		GameAction[] actions2 = actions.Actions;
		foreach (GameAction gameAction in actions2)
		{
			ContextActionJumpToTarget contextActionJumpToTarget2 = ((gameAction is ContextActionJumpToTarget contextActionJumpToTarget) ? contextActionJumpToTarget : ((gameAction is Conditional conditional) ? (FindJumpAction(conditional.IfTrue, depth + 1) ?? FindJumpAction(conditional.IfFalse, depth + 1)) : ((gameAction is ContextActionConditionalSaved contextActionConditionalSaved) ? (FindJumpAction(contextActionConditionalSaved.Succeed, depth + 1) ?? FindJumpAction(contextActionConditionalSaved.Failed, depth + 1)) : ((!(gameAction is ContextActionSavingThrow contextActionSavingThrow)) ? null : FindJumpAction(contextActionSavingThrow.Actions, depth + 1)))));
			ContextActionJumpToTarget contextActionJumpToTarget3 = contextActionJumpToTarget2;
			if (contextActionJumpToTarget3 != null)
			{
				return contextActionJumpToTarget3;
			}
		}
		return null;
	}
}
