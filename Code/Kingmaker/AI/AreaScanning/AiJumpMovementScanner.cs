using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.AI.AreaScanning.Scoring;
using Kingmaker.AI.AreaScanning.TileScorers;
using Kingmaker.AI.BehaviourTrees.Nodes;
using Kingmaker.AI.Blueprints.Components;
using Kingmaker.AI.DebugUtilities;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Actions;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.Utility;
using Kingmaker.View.Covers;
using Pathfinding;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.AI.AreaScanning;

public static class AiJumpMovementScanner
{
	public enum JumpRefusal
	{
		None,
		NoJumpAbility,
		NoReferenceAbility,
		NoMoveVariants,
		CanActFromCurrentCell,
		CanActWithoutJump,
		NoLandingCandidates,
		NoValidLanding,
		CantReachJumpOrigin
	}

	public readonly struct JumpCandidate
	{
		public readonly CustomGridNodeBase Origin;

		public readonly CustomGridNodeBase Landing;

		public readonly float MoveCost;

		public JumpCandidate(CustomGridNodeBase origin, CustomGridNodeBase landing, float moveCost)
		{
			Origin = origin;
			Landing = landing;
			MoveCost = moveCost;
		}
	}

	public readonly struct JumpDecision
	{
		public readonly AbilityData Ability;

		public readonly CustomGridNodeBase Origin;

		public readonly CustomGridNodeBase Landing;

		public bool IsValid => Ability != null;

		public JumpDecision(AbilityData ability, CustomGridNodeBase origin, CustomGridNodeBase landing)
		{
			Ability = ability;
			Origin = origin;
			Landing = landing;
		}
	}

	private readonly struct MoveCommandScope : IDisposable
	{
		private readonly DecisionContext m_Context;

		private readonly bool m_Previous;

		public MoveCommandScope(DecisionContext context)
		{
			m_Context = context;
			m_Previous = context.IsMoveCommand;
			context.IsMoveCommand = true;
		}

		public void Dispose()
		{
			m_Context.IsMoveCommand = m_Previous;
		}
	}

	private const int MaxLandingCandidates = 500;

	public static JumpDecision FindJump(DecisionContext context, in AiAreaScanner.PathData moveVariants, AbilityInfo referenceAbilityInfo, List<AbilityData> jumpAbilities, out JumpRefusal refuseReason)
	{
		refuseReason = JumpRefusal.None;
		AbilityData abilityData = referenceAbilityInfo?.ability;
		if (abilityData == null)
		{
			refuseReason = JumpRefusal.NoReferenceAbility;
			return default(JumpDecision);
		}
		if (moveVariants.IsZero)
		{
			refuseReason = JumpRefusal.NoMoveVariants;
			return default(JumpDecision);
		}
		if (jumpAbilities.Count == 0)
		{
			refuseReason = JumpRefusal.NoJumpAbility;
			return default(JumpDecision);
		}
		using (new MoveCommandScope(context))
		{
			AbilityTargetSelector abilityTargetSelector = referenceAbilityInfo.GetAbilityTargetSelector();
			if (CanActFromAnyOf(context, abilityTargetSelector, in moveVariants))
			{
				refuseReason = JumpRefusal.CanActWithoutJump;
				return default(JumpDecision);
			}
			MechanicEntity closestEnemy = SetupMoveCommandHelper.GetClosestEnemy(context);
			int closestDistanceFromMoveCellToEnemy = ((closestEnemy != null) ? GetClosestDistanceToTargetFromMoveCells(context, closestEnemy, in moveVariants) : int.MaxValue);
			refuseReason = JumpRefusal.NoLandingCandidates;
			List<JumpCandidate> value;
			using (CollectionPool<List<JumpCandidate>, JumpCandidate>.Get(out value))
			{
				foreach (AbilityData jumpAbility in jumpAbilities)
				{
					value.Clear();
					CollectLandingCandidates(context, in moveVariants, jumpAbility, value);
					if (value.Count != 0)
					{
						refuseReason = JumpRefusal.NoValidLanding;
						if (TryPickLanding(context, abilityData, referenceAbilityInfo, jumpAbility, value, closestEnemy, closestDistanceFromMoveCellToEnemy, out var jumpDecision))
						{
							refuseReason = JumpRefusal.None;
							return jumpDecision;
						}
					}
				}
				return default(JumpDecision);
			}
		}
	}

	public static void CollectJumpAbilities(DecisionContext context, List<AbilityData> result)
	{
		foreach (Ability rawFact in context.Unit.Abilities.RawFacts)
		{
			if (IsUsableJumpAbility(context, rawFact))
			{
				result.Add(rawFact.Data);
			}
		}
	}

	private static bool IsUsableJumpAbility(DecisionContext context, Ability ability)
	{
		if (ability.Blueprint.IsAiJumpMovement() && ability.Data.HasEnoughActionPoint)
		{
			return context.IsUsableAbility(ability, allowEscapeFromThreatAbility: true);
		}
		return false;
	}

	public static void CollectLandingCandidates(DecisionContext context, in AiAreaScanner.PathData moveVariants, AbilityData jumpAbility, List<JumpCandidate> result)
	{
		ContextActionJumpToTarget jumpAction = jumpAbility.JumpAction;
		if (jumpAction == null || moveVariants.IsZero)
		{
			return;
		}
		BaseUnitEntity unit = context.Unit;
		Dictionary<CustomGridNodeBase, JumpCandidate> value;
		using (CollectionPool<Dictionary<CustomGridNodeBase, JumpCandidate>, KeyValuePair<CustomGridNodeBase, JumpCandidate>>.Get(out value))
		{
			foreach (var (graphNode2, warhammerPathAiCell2) in moveVariants.cells)
			{
				if (!warhammerPathAiCell2.IsCanStand || !(graphNode2 is CustomGridNodeBase customGridNodeBase))
				{
					continue;
				}
				foreach (CustomGridNodeBase item in GridAreaHelper.GetNodesSpiralAround(customGridNodeBase, unit.SizeRect, jumpAbility.RangeCells))
				{
					if (!value.TryGetValue(item, out var value2) || !(value2.MoveCost <= warhammerPathAiCell2.Length))
					{
						value[item] = new JumpCandidate(customGridNodeBase, item, warhammerPathAiCell2.Length);
					}
				}
			}
			List<JumpCandidate> value3;
			using (CollectionPool<List<JumpCandidate>, JumpCandidate>.Get(out value3))
			{
				value3.AddRange(value.Values);
				int count = value3.Count;
				ThinCandidates(value3, 500);
				if (value3.Count < count)
				{
					AILogger.Instance.Log(new AILogMessage("Jump landing candidates thinned down: " + $"{count} -> {value3.Count}"));
				}
				foreach (JumpCandidate item2 in value3)
				{
					JumpCandidate jumpCandidate = item2;
					if (IsValidLandingCandidate(unit, jumpAbility, jumpAction, in jumpCandidate))
					{
						result.Add(jumpCandidate);
					}
				}
			}
		}
	}

	private static bool TryPickLanding(DecisionContext context, AbilityData referenceAbility, AbilityInfo referenceAbilityInfo, AbilityData jumpAbility, List<JumpCandidate> candidates, [CanBeNull] MechanicEntity closestEnemy, int closestDistanceFromMoveCellToEnemy, out JumpDecision jumpDecision)
	{
		jumpDecision = default(JumpDecision);
		if (CanActAfterJump(context, referenceAbility, jumpAbility) && TryPickAttackingLanding(context, referenceAbilityInfo, candidates, out var result))
		{
			jumpDecision = new JumpDecision(jumpAbility, result.Origin, result.Landing);
			return true;
		}
		if (closestEnemy == null)
		{
			return false;
		}
		if (PickClosestToTargetLanding(context, candidates, closestEnemy, out var result2) >= closestDistanceFromMoveCellToEnemy)
		{
			return false;
		}
		jumpDecision = new JumpDecision(jumpAbility, result2.Origin, result2.Landing);
		return true;
	}

	private static bool CanActAfterJump(DecisionContext context, AbilityData referenceAbility, AbilityData jumpAbility)
	{
		PartUnitCombatState combatState = context.Unit.CombatState;
		if (combatState == null || !combatState.IsInCombat)
		{
			return true;
		}
		return combatState.ActionPointsYellow - jumpAbility.CalculateActionPointCost() >= referenceAbility.CalculateActionPointCost();
	}

	private static bool TryPickAttackingLanding(DecisionContext context, AbilityInfo referenceAbilityInfo, List<JumpCandidate> candidates, out JumpCandidate result)
	{
		result = default(JumpCandidate);
		List<CustomGridNodeBase> value;
		using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			foreach (JumpCandidate candidate in candidates)
			{
				value.Add(candidate.Landing);
			}
			ScoreOrder scoreOrder = new ScoreOrder(context.ScoreOrder);
			scoreOrder.SetFactor(ScoreType.ClosinessScore, ScoreFactor.Ignored);
			if (!(new AttackEffectivenessTileScorer(referenceAbilityInfo).GetHighestScoreNode(context, value, scoreOrder) is CustomGridNodeBase customGridNodeBase))
			{
				return false;
			}
			if (referenceAbilityInfo.GetAbilityTargetSelector().SelectTarget(context, customGridNodeBase) == null)
			{
				return false;
			}
			foreach (JumpCandidate candidate2 in candidates)
			{
				if (candidate2.Landing == customGridNodeBase)
				{
					result = candidate2;
					return true;
				}
			}
			return false;
		}
	}

	private static int PickClosestToTargetLanding(DecisionContext context, List<JumpCandidate> candidates, MechanicEntity target, out JumpCandidate result)
	{
		result = default(JumpCandidate);
		int num = int.MaxValue;
		foreach (JumpCandidate candidate in candidates)
		{
			int num2 = DistanceToTarget(context, candidate.Landing, target);
			if (num2 < num)
			{
				result = candidate;
				num = num2;
			}
		}
		return num;
	}

	private static bool CanActFromAnyOf(DecisionContext context, AbilityTargetSelector selector, in AiAreaScanner.PathData walkVariants)
	{
		foreach (KeyValuePair<GraphNode, WarhammerPathAiCell> cell in walkVariants.cells)
		{
			cell.Deconstruct(out var key, out var value);
			GraphNode graphNode = key;
			if (value.IsCanStand && graphNode is CustomGridNodeBase casterNode && selector.SelectTarget(context, casterNode) != null)
			{
				return true;
			}
		}
		return false;
	}

	private static int GetClosestDistanceToTargetFromMoveCells(DecisionContext context, MechanicEntity target, in AiAreaScanner.PathData moveVariants)
	{
		int num = int.MaxValue;
		foreach (KeyValuePair<GraphNode, WarhammerPathAiCell> cell in moveVariants.cells)
		{
			cell.Deconstruct(out var key, out var value);
			GraphNode graphNode = key;
			if (value.IsCanStand && graphNode is CustomGridNodeBase from)
			{
				num = Math.Min(num, DistanceToTarget(context, from, target));
			}
		}
		return num;
	}

	private static int DistanceToTarget(DecisionContext context, CustomGridNodeBase from, MechanicEntity target)
	{
		return WarhammerGeometryUtils.DistanceToInCells(from.Vector3Position, context.Unit.SizeRect, target.Position, target.SizeRect);
	}

	private static bool IsValidLandingCandidate(BaseUnitEntity unit, AbilityData jumpAbility, ContextActionJumpToTarget jumpAction, in JumpCandidate jumpCandidate)
	{
		CustomGridNodeBase landing = jumpCandidate.Landing;
		if (!unit.CanStandHere(landing))
		{
			return false;
		}
		TargetWrapper target = new TargetWrapper(landing.Vector3Position);
		Vector3 vector3Position = jumpCandidate.Origin.Vector3Position;
		if (jumpAction.GetLandingNode(target, unit, vector3Position) != landing)
		{
			return false;
		}
		int distance;
		LosCalculations.CoverType los;
		AbilityData.UnavailabilityReasonType? unavailabilityReason;
		return jumpAbility.CanTargetFromNode(jumpCandidate.Origin, landing, target, out distance, out los, out unavailabilityReason);
	}

	private static void ThinCandidates(List<JumpCandidate> candidates, int maxCount)
	{
		while (candidates.Count > maxCount)
		{
			int num = 0;
			for (int i = 0; i < candidates.Count; i += 2)
			{
				candidates[num++] = candidates[i];
			}
			candidates.RemoveRange(num, candidates.Count - num);
		}
	}
}
