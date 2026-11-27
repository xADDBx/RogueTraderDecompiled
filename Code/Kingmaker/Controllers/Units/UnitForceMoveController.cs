using System;
using System.Collections.Generic;
using Core.Cheats;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.Controllers.Units;

public class UnitForceMoveController : BaseUnitController, IUnitGetAbilityPush, ISubscriber
{
	public struct TransitionCheckerExceptUnit : Linecast.ICanTransitionBetweenCells
	{
		private const float ThinCoverEdgeToleranceCells = 0.25f;

		private readonly MechanicEntity m_Unit;

		private readonly NodeList? m_ExcludedFootprint;

		private readonly UnitPartRestrictedToArea m_RestrictedToArea;

		private readonly AreaEffectEntity m_AvoidedArea;

		private readonly bool m_PassThroughUnits;

		public BaseUnitEntity StoppedOnUnit;

		private CustomGridNodeBase m_ObstacleFrom;

		private CustomGridNodeBase m_ObstacleTo;

		public MechanicEntity CollidedEntity
		{
			get
			{
				if (StoppedOnUnit == null)
				{
					return FindIntactCoverOnObstacle();
				}
				return StoppedOnUnit;
			}
		}

		public TransitionCheckerExceptUnit(MechanicEntity unit, NodeList? excludedFootprint = null, AreaEffectEntity avoidedArea = null, bool passThroughUnits = false)
		{
			this = default(TransitionCheckerExceptUnit);
			m_Unit = unit;
			m_ExcludedFootprint = excludedFootprint;
			m_AvoidedArea = avoidedArea;
			m_PassThroughUnits = passThroughUnits;
			UnitPartRestrictedToArea optional = unit.GetOptional<UnitPartRestrictedToArea>();
			m_RestrictedToArea = ((optional != null && optional.IsRestricting && optional.IsFootprintInside()) ? optional : null);
		}

		public bool CanTransitionBetweenCells(CustomGridNodeBase nodeFrom, CustomGridNodeBase nodeTo, Vector3 transitionPosition, float distanceFactor)
		{
			StoppedOnUnit = null;
			m_ObstacleFrom = null;
			m_ObstacleTo = null;
			if (!nodeTo.Walkable || !nodeFrom.ContainsConnection(nodeTo))
			{
				m_ObstacleFrom = nodeFrom;
				m_ObstacleTo = nodeTo;
				return false;
			}
			NodeList? excludedFootprint = m_ExcludedFootprint;
			if (excludedFootprint.HasValue && excludedFootprint.GetValueOrDefault().Contains(nodeTo))
			{
				return false;
			}
			if (m_RestrictedToArea != null && !m_RestrictedToArea.IsCellAllowed(nodeTo, m_Unit.SizeRect, m_Unit.Forward))
			{
				return false;
			}
			if (m_AvoidedArea != null && m_AvoidedArea.WouldContain(m_Unit, nodeTo.Vector3Position))
			{
				return false;
			}
			if (m_PassThroughUnits)
			{
				return true;
			}
			StoppedOnUnit = FindLiveUnitInFootprint(nodeTo);
			if (StoppedOnUnit != null)
			{
				return false;
			}
			return WarhammerBlockManager.Instance.CanUnitStandOnNode(m_Unit.SizeRect, nodeTo, m_Unit.MaybeMovementAgent?.Blocker);
		}

		private BaseUnitEntity FindLiveUnitInFootprint(CustomGridNodeBase node)
		{
			using NodeList nodeList = GridAreaHelper.GetNodes(node, m_Unit.SizeRect);
			foreach (CustomGridNodeBase item in nodeList)
			{
				BaseUnitEntity unit = item.GetUnit();
				if (unit != null && unit != m_Unit && !unit.IsDeadOrUnconscious)
				{
					return unit;
				}
			}
			return null;
		}

		private MechanicEntity FindIntactCoverOnObstacle()
		{
			if (m_ObstacleTo == null)
			{
				return null;
			}
			if (m_ObstacleFrom.IsConnectionCut(m_ObstacleTo, out var _))
			{
				return FindThinCoverOnCutEdge();
			}
			MechanicEntity intactCover = m_ObstacleTo.GetIntactCover();
			if (intactCover == null || !intactCover.IsInGame)
			{
				return null;
			}
			return intactCover;
		}

		private MechanicEntity FindThinCoverOnCutEdge()
		{
			int num = m_ObstacleTo.XCoordinateInGrid - m_ObstacleFrom.XCoordinateInGrid;
			int num2 = m_ObstacleTo.ZCoordinateInGrid - m_ObstacleFrom.ZCoordinateInGrid;
			if (num == 0 || num2 == 0)
			{
				return FindThinCoverBetween(m_ObstacleFrom, m_ObstacleTo);
			}
			CustomGridGraph obj = (CustomGridGraph)m_ObstacleFrom.Graph;
			CustomGridNodeBase node = obj.GetNode(m_ObstacleFrom.XCoordinateInGrid + num, m_ObstacleFrom.ZCoordinateInGrid);
			CustomGridNodeBase node2 = obj.GetNode(m_ObstacleFrom.XCoordinateInGrid, m_ObstacleFrom.ZCoordinateInGrid + num2);
			return FindThinCoverBetween(m_ObstacleFrom, node) ?? FindThinCoverBetween(m_ObstacleFrom, node2);
		}

		private static MechanicEntity FindThinCoverBetween(CustomGridNodeBase from, CustomGridNodeBase to)
		{
			if (to == null || !from.IsConnectionCut(to, out var _))
			{
				return null;
			}
			Vector3 edge = (from.Vector3Position + to.Vector3Position) / 2f;
			foreach (DestructibleEntity destructibleEntity in Game.Instance.State.DestructibleEntities)
			{
				if (destructibleEntity is ThinCoverEntity thinCoverEntity && destructibleEntity.IsInGame && thinCoverEntity.IsIntactCover() && thinCoverEntity.IsCoverBetween(from, to) && IsOnEdge(thinCoverEntity, edge))
				{
					return thinCoverEntity;
				}
			}
			return null;
		}

		private static bool IsOnEdge(ThinCoverEntity thinCover, Vector3 edge)
		{
			Rect rect = thinCover.View.Or(null)?.Bounds ?? default(Rect);
			float num = GraphParamsMechanicsCache.GridCellSize * 0.25f;
			return new Rect(rect.xMin - num, rect.yMin - num, rect.width + 2f * num, rect.height + 2f * num).Contains(new Vector2(edge.x, edge.z));
		}
	}

	private void Notify(BaseUnitEntity unit)
	{
		EventBus.RaiseEvent(delegate(IUnitGetAbilityPush h)
		{
			h.HandleUnitAbilityPushDidActed(unit.CombatState.ForceMovedDistanceInCells);
		});
	}

	protected override bool ShouldTickOnUnit(AbstractUnitEntity unit)
	{
		if (!unit.IsDisposed)
		{
			return unit.GetOptional<UnitPartForceMove>() != null;
		}
		return false;
	}

	protected override void TickOnUnit(AbstractUnitEntity entity)
	{
		if (!(entity is BaseUnitEntity baseUnitEntity))
		{
			return;
		}
		UnitPartForceMove optional = baseUnitEntity.GetOptional<UnitPartForceMove>();
		if (optional == null)
		{
			return;
		}
		float deltaTime = Game.Instance.TimeController.DeltaTime;
		UnitPartForceMove.Chunk active = optional.Active;
		if (active == null || baseUnitEntity.LifeState.IsDead)
		{
			baseUnitEntity.Position = baseUnitEntity.CurrentNode.position;
			baseUnitEntity.Remove<UnitPartForceMove>();
			Notify(baseUnitEntity);
			return;
		}
		if (active.IsFinishedMove)
		{
			active.LastTick = true;
			TriggerCollision(active, entity);
			return;
		}
		Vector3 vector = (active.TargetPosition - baseUnitEntity.Position).normalized * Math.Min(GeometryUtils.Distance2D(active.TargetPosition, baseUnitEntity.Position) / (active.MaxTime - active.PassedTime) * deltaTime, GeometryUtils.Distance2D(active.TargetPosition, baseUnitEntity.Position));
		Vector3 vector2 = baseUnitEntity.Position + vector;
		NNInfo nearestNode = ObstacleAnalyzer.GetNearestNode(baseUnitEntity.Position);
		bool flag = false;
		if (!active.IgnoreNavmesh && Linecast.LinecastGrid(nearestNode.node.Graph, baseUnitEntity.Position, vector2, nearestNode.node, out var hit))
		{
			flag = true;
			vector2 = hit.point;
		}
		float num = GeometryUtils.Distance2D(baseUnitEntity.Position, vector2);
		active.PassedTime += deltaTime;
		baseUnitEntity.ForceLookAt(active.TargetPosition + 2f * (baseUnitEntity.Position - active.TargetPosition));
		baseUnitEntity.Position = vector2;
		if (flag || num == 0f)
		{
			active.PassedTime = active.MaxTime;
		}
	}

	private static void TriggerCollision(UnitPartForceMove.Chunk chunk, AbstractUnitEntity entity)
	{
		if (chunk.CollisionDamageRank > 0)
		{
			Rulebook.Trigger(new RulePerformCollision(chunk.Pusher, entity, chunk.CollisionDamageRank));
			MechanicEntity entity2 = chunk.CollisionEntityRef.Entity;
			if (entity2 != null && !entity2.IsDeadOrUnconscious && (!(entity2 is DestructibleEntity) || entity2.IsIntactDestructible()))
			{
				Rulebook.Trigger(new RulePerformCollision(chunk.Pusher, entity2, chunk.CollisionDamageRank));
			}
		}
	}

	public void HandleUnitResultPush(int distanceInCells, MechanicEntity caster, MechanicEntity target, Vector3 fromPoint)
	{
		if (!target.Features.IgnoreAnyForceMove)
		{
			HandleResult(caster, target, fromPoint, distanceInCells);
		}
	}

	public void HandleUnitResultPush(int distanceInCells, Vector3 targetPoint, MechanicEntity target, MechanicEntity caster)
	{
		if (!target.Features.IgnoreAnyForceMove)
		{
			HandleResult(caster, target, targetPoint, -distanceInCells);
		}
	}

	public void HandleUnitAbilityPushDidActed(int distanceInCells)
	{
	}

	private static void HandleResult(MechanicEntity caster, MechanicEntity unit, Vector3 fromPoint, int distanceInCells)
	{
		CustomGridNodeBase nearestNodeXZ = unit.Position.GetNearestNodeXZ();
		if (nearestNodeXZ == null)
		{
			return;
		}
		int num = Math.Min(distanceInCells, 5);
		PartUnitCombatState combatStateOptional = unit.GetCombatStateOptional();
		if (combatStateOptional != null)
		{
			combatStateOptional.ForceMovedDistanceInCells = num;
		}
		Vector3 end = unit.Position + (unit.Position - fromPoint).normalized * ((float)num * GraphParamsMechanicsCache.GridCellSize);
		NodeList? movingCasterFootprint = GetMovingCasterFootprint(caster);
		try
		{
			TransitionCheckerExceptUnit condition = new TransitionCheckerExceptUnit(unit, movingCasterFootprint);
			Linecast.LinecastGrid2(nearestNodeXZ.Graph, unit.Position, end, nearestNodeXZ, out var hit, NNConstraint.None, ref condition);
			GraphNode node = hit.node;
			UnitPartForceMove forceMove2;
			if (node == nearestNodeXZ)
			{
				if (unit is BaseUnitEntity && distanceInCells > 0 && GeometryUtils.Distance2D(unit.Position, fromPoint) > 0f)
				{
					PartUnitCombatState combatStateOptional2 = unit.GetCombatStateOptional();
					if (combatStateOptional2 != null)
					{
						combatStateOptional2.ForceMovedDistanceInCells = 0;
					}
					if (TryInterruptForPush(caster, unit, out var forceMove))
					{
						forceMove.CollideInPlace(distanceInCells, caster, condition.CollidedEntity);
					}
				}
			}
			else if (node != null && TryInterruptForPush(caster, unit, out forceMove2))
			{
				forceMove2.Push(node, provokeAttackOfOpportunity: false, distanceInCells, caster, condition.CollidedEntity);
			}
		}
		finally
		{
			movingCasterFootprint?.Dispose();
		}
	}

	private static bool TryInterruptForPush(MechanicEntity caster, MechanicEntity unit, out UnitPartForceMove forceMove)
	{
		if (!UnitPartForceMove.CanPush(unit))
		{
			forceMove = null;
			return false;
		}
		forceMove = unit.GetOrCreate<UnitPartForceMove>();
		InterruptPushedUnit(caster, unit);
		return true;
	}

	private static void InterruptPushedUnit(MechanicEntity caster, MechanicEntity unit)
	{
		if (unit == caster || !(unit is BaseUnitEntity baseUnitEntity))
		{
			return;
		}
		List<AbilityExecutionProcess> value;
		using (CollectionPool<List<AbilityExecutionProcess>, AbilityExecutionProcess>.Get(out value))
		{
			ReadonlyList<AbilityExecutionProcess> abilities = Game.Instance.AbilityExecutor.Abilities;
			for (int i = 0; i < abilities.Count; i++)
			{
				if (abilities[i].Context.MaybeCaster == baseUnitEntity && !abilities[i].IsEnded)
				{
					value.Add(abilities[i]);
				}
			}
			foreach (AbilityExecutionProcess item in value)
			{
				if (!item.IsEnded)
				{
					item.Detach();
				}
			}
		}
		UnitJumpMoveController.TryCancelJump(baseUnitEntity);
		AbstractUnitCommand current2 = baseUnitEntity.Commands.Current;
		if (current2 != null && !current2.IsFinished && current2.FromCutscene)
		{
			return;
		}
		if (current2 != null && !current2.IsFinished)
		{
			if (current2.IsMoveUnit)
			{
				current2.ForceFinishForTurnBased(AbstractUnitCommand.ResultType.Fail);
			}
			else
			{
				current2.Interrupt();
			}
		}
		baseUnitEntity.View?.MovementAgent.Stop();
	}

	private static NodeList? GetMovingCasterFootprint(MechanicEntity caster)
	{
		UnitMovementAgentBase unitMovementAgentBase = caster?.MaybeMovementAgent;
		if ((object)unitMovementAgentBase != null && unitMovementAgentBase.IsReallyMoving)
		{
			ForcedPath path = unitMovementAgentBase.Path;
			if (path != null && path.vectorPath.Count > 0)
			{
				List<Vector3> vectorPath = path.vectorPath;
				CustomGridNodeBase nearestNodeXZ = vectorPath[vectorPath.Count - 1].GetNearestNodeXZ();
				if (nearestNodeXZ != null)
				{
					return GridAreaHelper.GetNodes(nearestNodeXZ, caster.SizeRect, caster.Forward);
				}
			}
		}
		return null;
	}

	public static Vector3 PushToNearestFreeCell(MechanicEntity caster, MechanicEntity unit, int distanceInCells, AreaEffectEntity area, Vector3 fromPoint)
	{
		CustomGridNodeBase nearestNodeXZ = unit.Position.GetNearestNodeXZ();
		if (area == null || nearestNodeXZ == null || distanceInCells <= 0 || (bool)unit.Features.IgnoreAnyForceMove || area.WouldContain(unit, nearestNodeXZ.Vector3Position))
		{
			return fromPoint;
		}
		Vector3 direction = unit.Position - fromPoint;
		direction.y = 0f;
		direction.Normalize();
		NodeList? movingCasterFootprint = GetMovingCasterFootprint(caster);
		try
		{
			TransitionCheckerExceptUnit rules = new TransitionCheckerExceptUnit(unit, movingCasterFootprint, area, passThroughUnits: true);
			CustomGridNodeBase customGridNodeBase = null;
			int bestOffset = int.MaxValue;
			float bestDot = float.MinValue;
			foreach (CustomGridNodeBase item in GridAreaHelper.GetNodesSpiralAround(nearestNodeXZ, unit.SizeRect, 5))
			{
				int num = Mathf.RoundToInt((item.Vector3Position - unit.Position).magnitude / GraphParamsMechanicsCache.GridCellSize);
				if (num >= 1 && num <= 5)
				{
					int num2 = Math.Abs(num - distanceInCells);
					float dot = GetDot(unit, item, direction);
					if (IsBetter(num2, dot, bestOffset, bestDot) && unit.CanStandHere(item) && ReachesStraight(nearestNodeXZ, unit.Position, item, ref rules))
					{
						customGridNodeBase = item;
						bestOffset = num2;
						bestDot = dot;
					}
				}
			}
			if (customGridNodeBase != null)
			{
				if (TryInterruptForPush(caster, unit, out var forceMove))
				{
					forceMove.Push(customGridNodeBase, provokeAttackOfOpportunity: false, distanceInCells, caster);
				}
				return unit.Position;
			}
			List<CustomGridNodeBase> value;
			using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
			{
				if (!FindPathAroundCorner(unit, nearestNodeXZ, distanceInCells, direction, ref rules, value))
				{
					PFLog.Default.Error($"No free cell to push {unit} out of {area}");
					return fromPoint;
				}
				if (TryInterruptForPush(caster, unit, out var forceMove2))
				{
					forceMove2.PushAlongPath(value, distanceInCells, caster);
				}
				return unit.Position;
			}
		}
		finally
		{
			movingCasterFootprint?.Dispose();
		}
	}

	private static bool FindPathAroundCorner(MechanicEntity unit, CustomGridNodeBase startNode, int distanceInCells, Vector3 direction, ref TransitionCheckerExceptUnit rules, List<CustomGridNodeBase> waypoints)
	{
		Dictionary<CustomGridNodeBase, CustomGridNodeBase> value;
		using (CollectionPool<Dictionary<CustomGridNodeBase, CustomGridNodeBase>, KeyValuePair<CustomGridNodeBase, CustomGridNodeBase>>.Get(out value))
		{
			List<CustomGridNodeBase> value2;
			using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value2))
			{
				List<CustomGridNodeBase> value3;
				using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value3))
				{
					value[startNode] = null;
					value2.Add(startNode);
					CustomGridNodeBase customGridNodeBase = null;
					int bestOffset = int.MaxValue;
					float bestDot = float.MinValue;
					for (int i = 1; i <= 5; i++)
					{
						if (value2.Count <= 0)
						{
							break;
						}
						int num = Math.Abs(i - distanceInCells);
						foreach (CustomGridNodeBase item in value2)
						{
							for (int j = 0; j < 8; j++)
							{
								CustomGridNodeBase neighbourAlongDirection = item.GetNeighbourAlongDirection(j);
								if (neighbourAlongDirection != null && !value.ContainsKey(neighbourAlongDirection) && rules.CanTransitionBetweenCells(item, neighbourAlongDirection, neighbourAlongDirection.Vector3Position, 1f))
								{
									value[neighbourAlongDirection] = item;
									value3.Add(neighbourAlongDirection);
									float dot = GetDot(unit, neighbourAlongDirection, direction);
									if (IsBetter(num, dot, bestOffset, bestDot) && unit.CanStandHere(neighbourAlongDirection))
									{
										customGridNodeBase = neighbourAlongDirection;
										bestOffset = num;
										bestDot = dot;
									}
								}
							}
						}
						List<CustomGridNodeBase> list = value3;
						List<CustomGridNodeBase> list2 = value2;
						value2 = list;
						value3 = list2;
						value3.Clear();
					}
					if (customGridNodeBase == null)
					{
						return false;
					}
					for (CustomGridNodeBase customGridNodeBase2 = customGridNodeBase; customGridNodeBase2 != startNode; customGridNodeBase2 = value[customGridNodeBase2])
					{
						waypoints.Add(customGridNodeBase2);
					}
					waypoints.Reverse();
					PullStraight(unit, startNode, waypoints, ref rules);
					return true;
				}
			}
		}
	}

	private static void PullStraight(MechanicEntity unit, CustomGridNodeBase startNode, List<CustomGridNodeBase> waypoints, ref TransitionCheckerExceptUnit rules)
	{
		CustomGridNodeBase customGridNodeBase = startNode;
		Vector3 fromPosition = unit.Position;
		int num = 0;
		for (int i = 0; i < waypoints.Count; i++)
		{
			if (i + 1 >= waypoints.Count || !ReachesStraight(customGridNodeBase, fromPosition, waypoints[i + 1], ref rules))
			{
				customGridNodeBase = waypoints[i];
				fromPosition = customGridNodeBase.Vector3Position;
				waypoints[num++] = customGridNodeBase;
			}
		}
		waypoints.RemoveRange(num, waypoints.Count - num);
	}

	private static bool IsBetter(int offset, float dot, int bestOffset, float bestDot)
	{
		if (offset >= bestOffset)
		{
			if (offset == bestOffset)
			{
				return dot > bestDot;
			}
			return false;
		}
		return true;
	}

	private static float GetDot(MechanicEntity unit, CustomGridNodeBase node, Vector3 direction)
	{
		Vector3 vector = node.Vector3Position - unit.Position;
		vector.y = 0f;
		return Vector3.Dot(vector.normalized, direction);
	}

	private static bool ReachesStraight(CustomGridNodeBase fromNode, Vector3 fromPosition, CustomGridNodeBase target, ref TransitionCheckerExceptUnit rules)
	{
		Linecast.LinecastGrid2(fromNode.Graph, fromPosition, target.Vector3Position, fromNode, out var hit, NNConstraint.None, ref rules);
		return hit.node == target;
	}

	[Cheat(Category = "Debug", Description = "Force-moves (pushes) the current turn unit away from the cursor position by the cursor distance (turn-based only).")]
	public static void Debug_Force_Move()
	{
		MechanicEntity currentUnit = Game.Instance.TurnController.CurrentUnit;
		if (currentUnit == null)
		{
			throw new Exception("Need turn-based mode and current unit");
		}
		Vector3? virtualPosition = Game.Instance.VirtualPositionController.VirtualPosition;
		if (!virtualPosition.HasValue)
		{
			throw new Exception("Need virtual position");
		}
		Vector3 normalized = (virtualPosition.Value - currentUnit.Position).normalized;
		float magnitude = (virtualPosition.Value - currentUnit.Position).magnitude;
		HandleResult(currentUnit, currentUnit, currentUnit.Position - normalized, Mathf.RoundToInt(magnitude / GraphParamsMechanicsCache.GridCellSize));
	}
}
