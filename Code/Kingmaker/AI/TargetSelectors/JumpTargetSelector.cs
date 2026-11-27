using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.AI.AreaScanning;
using Kingmaker.AI.AreaScanning.Scoring;
using Kingmaker.AI.AreaScanning.TileScorers;
using Kingmaker.AI.Blueprints.Components;
using Kingmaker.AI.DebugUtilities;
using Kingmaker.Mechanics.Actions;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility;
using Pathfinding;
using UnityEngine.Pool;

namespace Kingmaker.AI.TargetSelectors;

public class JumpTargetSelector : AbilityTargetSelector
{
	private readonly ContextActionJumpToTarget _jumpAction;

	private AbilityInfo _landingSpellInfo;

	private AbilityTargetSelector _landingSpellSelector;

	private AttackEffectivenessTileScorer _scorer;

	private int _landingSpellPatternRadius;

	public JumpTargetSelector(AbilityInfo abilityInfo)
		: base(abilityInfo)
	{
		_jumpAction = abilityInfo.ability.JumpAction;
	}

	public static bool CanSelectTargetFor([CanBeNull] AbilityData ability)
	{
		if (ability.IsAiJumpMovement())
		{
			return ability.JumpAction?.Spell != null;
		}
		return false;
	}

	public override bool HasPossibleTarget(DecisionContext context, CustomGridNodeBase casterNode)
	{
		if (GetLandingSpellSelector() == null)
		{
			return false;
		}
		int num = AbilityInfo.maxRange + _landingSpellPatternRadius;
		foreach (TargetInfo hatedTarget in context.HatedTargets)
		{
			if (hatedTarget.Entity != null && IsValidTarget(hatedTarget.Entity) && WarhammerGeometryUtils.DistanceToInCells(casterNode.Vector3Position, context.Unit.SizeRect, hatedTarget.Entity.Position, hatedTarget.Entity.SizeRect) <= num)
			{
				return true;
			}
		}
		return false;
	}

	public override TargetWrapper SelectTarget(DecisionContext context, CustomGridNodeBase casterNode)
	{
		base.AffectedTargets.Clear();
		base.SelectedTarget = null;
		if (GetLandingSpellSelector() == null)
		{
			return null;
		}
		Dictionary<GraphNode, WarhammerPathAiCell> value;
		using (CollectionPool<Dictionary<GraphNode, WarhammerPathAiCell>, KeyValuePair<GraphNode, WarhammerPathAiCell>>.Get(out value))
		{
			List<AiJumpMovementScanner.JumpCandidate> value2;
			using (CollectionPool<List<AiJumpMovementScanner.JumpCandidate>, AiJumpMovementScanner.JumpCandidate>.Get(out value2))
			{
				AiAreaScanner.PathData moveVariants = AiAreaScanner.PathData.ConstructSingleCellPath(casterNode, value);
				AiJumpMovementScanner.CollectLandingCandidates(context, in moveVariants, AbilityInfo.ability, value2);
				if (value2.Count == 0)
				{
					return NoLanding(casterNode, "zero landing candidates");
				}
				List<CustomGridNodeBase> value3;
				using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value3))
				{
					value3.Capacity = value2.Count;
					foreach (AiJumpMovementScanner.JumpCandidate item in value2)
					{
						value3.Add(item.Landing);
					}
					ScoreOrder scoreOrder = new ScoreOrder(context.ScoreOrder);
					scoreOrder.SetFactor(ScoreType.ClosinessScore, ScoreFactor.Ignored);
					if (!(_scorer.GetHighestScoreNode(context, value3, scoreOrder) is CustomGridNodeBase customGridNodeBase))
					{
						return NoLanding(casterNode, "no landing with highest score");
					}
					if (_landingSpellSelector.SelectTarget(context, customGridNodeBase) == null)
					{
						return NoLanding(casterNode, "no landing with target to attack");
					}
					base.AffectedTargets.AddRange(_landingSpellSelector.AffectedTargets);
					base.SelectedTarget = new TargetWrapper(customGridNodeBase.Vector3Position);
					return base.SelectedTarget;
				}
			}
		}
	}

	private static TargetWrapper NoLanding(CustomGridNodeBase casterNode, string reason)
	{
		AILogger.Instance.Log(new AILogMessage($"No jump landing from {casterNode} because of {reason}"));
		return null;
	}

	private AbilityTargetSelector GetLandingSpellSelector()
	{
		if (_landingSpellSelector != null)
		{
			return _landingSpellSelector;
		}
		BlueprintAbility blueprintAbility = _jumpAction?.Spell;
		if (blueprintAbility == null)
		{
			return null;
		}
		AbilityData ability = AbilityData.CreateSubAbility(blueprintAbility, AbilityInfo.Caster, AbilityInfo.ability.Weapon);
		_landingSpellInfo = new AbilityInfo(ability);
		_landingSpellSelector = _landingSpellInfo.GetAbilityTargetSelector();
		_scorer = new AttackEffectivenessTileScorer(_landingSpellInfo);
		IntRect patternBounds = _landingSpellInfo.patternBounds;
		_landingSpellPatternRadius = Math.Max(Math.Max(patternBounds.xmax, patternBounds.ymax), Math.Max(-patternBounds.xmin, -patternBounds.ymin));
		return _landingSpellSelector;
	}
}
