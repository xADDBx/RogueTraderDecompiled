using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Kingmaker;
using Kingmaker.AI;
using Kingmaker.AI.BehaviourTrees;
using Kingmaker.AI.BehaviourTrees.Nodes;
using Kingmaker.AI.DebugUtilities;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.SpaceCombat.StarshipLogic.Parts;
using Kingmaker.UnitLogic.Abilities;
using UnityEngine;

namespace Warhammer.SpaceCombat.AI.BehaviourTrees;

public class TaskNodeFindBestTrajectory : TaskNode
{
	private Status LastStatus;

	private IEnumerator<Status> WorkCoroutine;

	private const int AllowedIterations = 100;

	private const int InvalidChain = -1;

	private const int NoParentChain = -2;

	private readonly List<StarshipEntity> m_hardEnemies = new List<StarshipEntity>();

	private readonly List<(Ability Ability, int BlueprintIndex)> m_scoredAbilities = new List<(Ability, int)>();

	private int m_scoredBlueprintCount;

	private readonly Dictionary<ShipPath.DirectionalPathNode, int> m_chainMaxOffsets = new Dictionary<ShipPath.DirectionalPathNode, int>();

	private readonly List<int> m_chainMaxValues = new List<int>();

	private readonly List<ShipPath.DirectionalPathNode> m_chainToFill = new List<ShipPath.DirectionalPathNode>();

	private AbilityValueCalculator m_valueCalculator;

	public TaskNodeFindBestTrajectory()
	{
	}

	public TaskNodeFindBestTrajectory(string debugDescription)
		: base(debugDescription)
	{
	}

	protected override void InitInternal()
	{
		base.InitInternal();
		LastStatus = Status.Unknown;
		WorkCoroutine = null;
		m_valueCalculator = null;
	}

	protected override Status TickInternal(Blackboard blackboard)
	{
		if (WorkCoroutine == null)
		{
			m_valueCalculator = new AbilityValueCalculator((SpaceCombatDecisionContext)blackboard.DecisionContext);
			WorkCoroutine = CreateCoroutine(blackboard);
		}
		int i = 0;
		m_valueCalculator.BeginAvailabilityCaching();
		try
		{
			for (; i < 100; i++)
			{
				if (!WorkCoroutine.MoveNext())
				{
					break;
				}
				LastStatus = WorkCoroutine.Current;
			}
		}
		finally
		{
			m_valueCalculator.EndAvailabilityCaching();
		}
		return LastStatus;
	}

	private IEnumerator<Status> CreateCoroutine(Blackboard blackboard)
	{
		SpaceCombatDecisionContext context = (SpaceCombatDecisionContext)blackboard.DecisionContext;
		PartStarshipNavigation navigation = context.Unit.GetOptional<PartStarshipNavigation>();
		float maxPathLength = context.Unit.CombatState.ActionPointsBlue;
		AILogger.Instance.Log(AILogNode.Start(this));
		context.AbilityValueCache = new AbilityValueCache(m_valueCalculator);
		PrepareChainScoring(context);
		context.IsLastActionBrokePlan = false;
		context.BestTrajectoryScore = 0f;
		Stopwatch sw = new Stopwatch();
		sw.Start();
		navigation.UpdateReachableTiles_Blocking();
		sw.Stop();
		sw.Start();
		float maxScore = 0f;
		ShipPath.DirectionalPathNode bestPathNode = null;
		if (navigation.GetEndNodes().Count == 0)
		{
			context.IsBlockedByShip = true;
			context.BestPath = new List<ShipPath.DirectionalPathNode>
			{
				new ShipPath.DirectionalPathNode
				{
					node = context.UnitNode,
					direction = CustomGraphHelper.GuessDirection(context.Unit.Forward),
					canStand = true
				}
			};
			yield return Status.Success;
			yield break;
		}
		bool avoidSoftUnitsAtEnd = navigation.AvoidSoftUnitsAtMoveEnd;
		foreach (ShipPath.DirectionalPathNode rawReachableTile in navigation.RawReachableTiles)
		{
			if (rawReachableTile.canStand && CanEndTurnAtNode(context, rawReachableTile, navigation, maxPathLength) && (!avoidSoftUnitsAtEnd || !navigation.IsEndNodeTakenBySoftUnit(rawReachableTile.node, rawReachableTile.direction)))
			{
				float num = CalculateTrajectoryScore(context, navigation.RawReachableTiles, rawReachableTile);
				if (num > maxScore)
				{
					bestPathNode = rawReachableTile;
					maxScore = num;
				}
				yield return Status.Running;
			}
		}
		sw.Stop();
		AILogger.Instance.Log(new AILogElapsed(sw.ElapsedMilliseconds));
		if (bestPathNode != null)
		{
			AILogger.Instance.Log(new AILogTrajectorySearch(bestPathNode, maxScore));
			context.BestPathNode = bestPathNode;
			context.BestPath.Clear();
			for (ShipPath.DirectionalPathNode directionalPathNode = context.BestPathNode; directionalPathNode != null; directionalPathNode = directionalPathNode.parent)
			{
				context.BestPath.Add(directionalPathNode);
			}
			context.BestPath.Reverse();
			context.BestTrajectoryScore = maxScore;
			yield return Status.Success;
		}
		else
		{
			AILogger.Instance.Log(new AILogReason(AILogReasonType.BetterPositionNotFound));
			base.FailReason = "No better position was found";
			yield return Status.Failure;
		}
	}

	private bool CanEndTurnAtNode(DecisionContext context, ShipPath.DirectionalPathNode pathNode, PartStarshipNavigation navigation, float maxPathLength)
	{
		if (navigation.IsSuicideAttacker && context.HatedTargets.Any((TargetInfo t) => t.Entity.GetOccupiedNodes().Contains(pathNode.node)))
		{
			return true;
		}
		return maxPathLength - (float)pathNode.lengthFromStart < (float)navigation.FinishingTilesCount;
	}

	private float CalculateTrajectoryScore(SpaceCombatDecisionContext context, HashSet<ShipPath.DirectionalPathNode> reachableTiles, ShipPath.DirectionalPathNode targetNode)
	{
		float num = CalculateDestinationScore(context, targetNode.node.Vector3Position);
		if (!(context.Unit.Brain.Blueprint is BlueprintStarshipBrain brain))
		{
			return 0f;
		}
		int chainMaxOffset = GetChainMaxOffset(context, targetNode);
		if (chainMaxOffset == -1)
		{
			return 0f;
		}
		int num2 = 0;
		for (int i = 0; i < m_scoredBlueprintCount; i++)
		{
			num2 += m_chainMaxValues[chainMaxOffset + i];
		}
		float num3 = CalculateDestinationThreat(targetNode.node, brain);
		return num + (float)num2 - num3;
	}

	private void PrepareChainScoring(SpaceCombatDecisionContext context)
	{
		m_chainMaxOffsets.Clear();
		m_chainMaxValues.Clear();
		m_scoredAbilities.Clear();
		m_scoredBlueprintCount = 0;
		if (!(context.Unit.Brain.Blueprint is BlueprintStarshipBrain blueprintStarshipBrain))
		{
			return;
		}
		foreach (Ability rawFact in context.Unit.Abilities.RawFacts)
		{
			if (blueprintStarshipBrain.ExtraMeasures.Contains(rawFact.Blueprint))
			{
				continue;
			}
			int num = -1;
			foreach (var scoredAbility in m_scoredAbilities)
			{
				if (scoredAbility.Ability.Blueprint == rawFact.Blueprint)
				{
					num = scoredAbility.BlueprintIndex;
					break;
				}
			}
			m_scoredAbilities.Add((rawFact, (num >= 0) ? num : m_scoredBlueprintCount++));
		}
	}

	private int GetChainMaxOffset(SpaceCombatDecisionContext context, ShipPath.DirectionalPathNode targetNode)
	{
		m_chainToFill.Clear();
		ShipPath.DirectionalPathNode directionalPathNode = targetNode;
		int value = -2;
		while (directionalPathNode != null && !m_chainMaxOffsets.TryGetValue(directionalPathNode, out value))
		{
			m_chainToFill.Add(directionalPathNode);
			directionalPathNode = directionalPathNode.parent;
		}
		int num = ((directionalPathNode != null) ? value : (-2));
		for (int num2 = m_chainToFill.Count - 1; num2 >= 0; num2--)
		{
			ShipPath.DirectionalPathNode directionalPathNode2 = m_chainToFill[num2];
			int num3 = -1;
			if (num != -1 && directionalPathNode2.canStand)
			{
				num3 = m_chainMaxValues.Count;
				for (int i = 0; i < m_scoredBlueprintCount; i++)
				{
					m_chainMaxValues.Add((num != -2) ? m_chainMaxValues[num + i] : 0);
				}
				foreach (var scoredAbility in m_scoredAbilities)
				{
					Ability item = scoredAbility.Ability;
					int item2 = scoredAbility.BlueprintIndex;
					int value2 = context.AbilityValueCache.GetValue(directionalPathNode2, item);
					if (m_chainMaxValues[num3 + item2] < value2)
					{
						m_chainMaxValues[num3 + item2] = value2;
					}
				}
			}
			m_chainMaxOffsets.Add(directionalPathNode2, num3);
			num = num3;
		}
		return num;
	}

	private float CalculateDestinationScore(DecisionContext context, Vector3 destination)
	{
		if (!(context.Unit.Brain.Blueprint is BlueprintStarshipBrain blueprintStarshipBrain))
		{
			return 0f;
		}
		m_hardEnemies.Clear();
		foreach (TargetInfo enemy in context.Enemies)
		{
			if (enemy.Entity is StarshipEntity starshipEntity && !starshipEntity.Blueprint.IsSoftUnit)
			{
				m_hardEnemies.Add(starshipEntity);
			}
		}
		int num = 0;
		if (m_hardEnemies.Count > 0)
		{
			num = int.MaxValue;
			foreach (StarshipEntity hardEnemy in m_hardEnemies)
			{
				int num2 = hardEnemy.DistanceToInCells(destination);
				if (num2 < num)
				{
					num = num2;
				}
			}
		}
		if (blueprintStarshipBrain.IsStrikecraftReturningBrain)
		{
			StarshipEntity overrideTarget = blueprintStarshipBrain.GetOverrideTarget(context.Unit);
			if (overrideTarget == null)
			{
				return num;
			}
			num = overrideTarget.DistanceToInCells(destination);
		}
		float num3 = 1f;
		if (blueprintStarshipBrain.TryToStayBehind)
		{
			foreach (StarshipEntity hardEnemy2 in m_hardEnemies)
			{
				float num4 = Mathf.Abs(Vector3.SignedAngle(destination - hardEnemy2.Position, hardEnemy2.Forward, Vector3.up));
				if (num4 < 90f)
				{
					num3 += 10f;
				}
				else if (num4 < 135f)
				{
					num3 += 2f;
				}
			}
		}
		float num5 = ((float?)blueprintStarshipBrain?.AiDesiredDistanceToEnemies) ?? 3f;
		return 0.95f / (1f + Math.Abs((float)num - num5)) / num3;
	}

	private float CalculateDestinationThreat(CustomGridNodeBase node, BlueprintStarshipBrain brain)
	{
		if (!Game.Instance.MeteorStreamController.GetDangerousNodes().ContainsKey(node))
		{
			return 0f;
		}
		return brain.FearOfMeteors;
	}
}
