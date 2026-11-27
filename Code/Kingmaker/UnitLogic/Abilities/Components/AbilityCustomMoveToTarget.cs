using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Localization;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.QA;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.Utility.Attributes;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility.EditorAttributes;
using Pathfinding;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Serialization;

namespace Kingmaker.UnitLogic.Abilities.Components;

[AllowedOn(typeof(BlueprintAbility))]
[TypeId("e627a85beb904bf2bd6608ecdbcbadbc")]
public class AbilityCustomMoveToTarget : AbilityCustomLogic, IAbilityTargetRestriction
{
	private const int MaxReachabilityChecks = 4;

	[SerializeField]
	private bool m_OverrideMaxSpeed;

	[SerializeField]
	[ShowIf("m_OverrideMaxSpeed")]
	private float m_MaxSpeedOverride = 10f;

	[SerializeField]
	private ActionList m_ActionsOnTargetAfterMoved;

	[SerializeField]
	private ActionList m_ActionsAfterMoved;

	public bool DisableAttacksOfOpportunity;

	[ShowIf("DisableAttacksOfOpportunity")]
	public bool DisableOnlyIfHasFact;

	[SerializeField]
	private bool m_PassThroughAllUnits;

	[InfoBox("Если стоит CasterMustStandInTarget, кастер должен мочь встать в клетку, иначе кастовать нельзя")]
	[HideIf("m_CasterMustStandNearTarget")]
	[SerializeField]
	private bool m_CasterMustStandInTarget;

	[InfoBox("Если стоит CasterMustStandNearTarget, около цели должна быть свободная клетка для кастера, иначе кастовать нельзя")]
	[HideIf("m_CasterMustStandInTarget")]
	[SerializeField]
	private bool m_CasterMustStandNearTarget;

	public bool IgnoreObstacles;

	public bool AllowNotStraightMovement;

	[ShowIf("DisableOnlyIfHasFact")]
	[SerializeField]
	[FormerlySerializedAs("CheckedFact")]
	private BlueprintUnitFactReference m_CheckedFact;

	public override bool IsMoveUnit => true;

	public BlueprintUnitFact CheckedFact => m_CheckedFact?.Get();

	public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper targetWrapper)
	{
		MechanicEntity caster2 = context.Caster;
		if (!(caster2 is UnitEntity caster))
		{
			PFLog.Default.Error("Caster unit is missing");
			yield break;
		}
		PartUnitCommands commands = caster.GetCommandsOptional();
		if (commands == null)
		{
			PFLog.Default.Error("Commands is missing");
			yield break;
		}
		UnitMovementAgentBase maybeMovementAgent = caster.MaybeMovementAgent;
		if (maybeMovementAgent == null)
		{
			PFLog.Default.Error("Caster movement agent is missing");
			yield break;
		}
		caster.View.StopMoving();
		maybeMovementAgent.IsCharging = true;
		maybeMovementAgent.MaxSpeedOverride = (m_OverrideMaxSpeed ? new float?(m_MaxSpeedOverride) : null);
		caster.State.IsCharging = true;
		TargetWrapper target = targetWrapper;
		CustomGridNodeBase nearestNodeXZ = caster.Position.GetNearestNodeXZ();
		if (TryGetExplicitTargetNode(context.Ability, targetWrapper, nearestNodeXZ, out var result))
		{
			if (result == nearestNodeXZ)
			{
				RunActionsAfterMoved(context, caster, targetWrapper, 0);
				yield break;
			}
			target = new TargetWrapper(result.Vector3Position);
		}
		bool isAttackOfOpportunityDisabled = IsAttackOfOpportunityDisabled(caster);
		if (m_PassThroughAllUnits)
		{
			caster.Features.CanPassThroughUnits.Retain();
		}
		using PathDisposable<WarhammerPathPlayer> pd = TurnBasedPathfindingService.Instance.FindPathTB_Delayed(caster.MaybeMovementAgent, target, limitRangeByActionPoints: false, 1, this, isAttackOfOpportunityDisabled);
		WarhammerPathPlayer path = pd.Path;
		while (!path.IsDoneAndPostProcessed())
		{
			yield return null;
		}
		if (m_PassThroughAllUnits)
		{
			caster.Features.CanPassThroughUnits.Release();
		}
		if (path.error || path.vectorPath.Count < 2)
		{
			PFLog.Default.Error("Can't find path");
			yield break;
		}
		path.OverrideBlockMode(BlockMode.Ignore);
		if (!targetWrapper.IsPoint && path.vectorPath.Last().GetNearestNodeXZ().TryGetUnit(out var unit) && unit != null && unit != caster)
		{
			path.vectorPath.RemoveAt(path.vectorPath.Count - 1);
		}
		UnitMoveToProperParams unitMoveToProperParams = new UnitMoveToProperParams(ForcedPath.Construct(path), 0f);
		if (isAttackOfOpportunityDisabled)
		{
			unitMoveToProperParams.DisableAttackOfOpportunity.Retain();
		}
		UnitCommandHandle moveCmdHandle = commands.AddToQueueFirst(unitMoveToProperParams);
		while (!moveCmdHandle.IsFinished)
		{
			yield return null;
			if (!(moveCmdHandle.TimeSinceStart <= 5f))
			{
				moveCmdHandle.ForceFinishForTurnBased(AbstractUnitCommand.ResultType.Success);
				caster.Position = path.vectorPath.Last();
				PFLog.Default.ErrorWithReport("Move command takes too long time, force finished");
				break;
			}
		}
		RunActionsAfterMoved(context, caster, targetWrapper, path.path.Count - 1);
	}

	private void RunActionsAfterMoved(AbilityExecutionContext context, UnitEntity caster, TargetWrapper targetWrapper, int movedCells)
	{
		if (targetWrapper.Entity is UnitEntity entity)
		{
			using (context.GetDataScope(entity.ToITargetWrapper()))
			{
				m_ActionsOnTargetAfterMoved?.Run();
				EventBus.RaiseEvent(delegate(IUnitMovedByAbilityHandler h)
				{
					h.HandleUnitMovedByAbility(context, movedCells);
				});
			}
		}
		m_ActionsAfterMoved?.Run();
		caster.CombatState.RegisterMoveCells(movedCells);
	}

	public override void Cleanup(AbilityExecutionContext context)
	{
		if (context.Caster is UnitEntity unitEntity)
		{
			unitEntity.View.MovementAgent.IsCharging = false;
			unitEntity.View.MovementAgent.MaxSpeedOverride = null;
			unitEntity.State.IsCharging = false;
		}
	}

	public bool IsTargetRestrictionPassed(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		LocalizedString failReason;
		return CheckTargetRestriction(ability, target, casterPosition, out failReason);
	}

	public string GetAbilityTargetRestrictionUIText(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		CheckTargetRestriction(ability, target, casterPosition, out var failReason);
		return failReason;
	}

	private bool CheckTargetRestriction(AbilityData ability, TargetWrapper targetWrapper, Vector3 casterPosition, [CanBeNull] out LocalizedString failReason)
	{
		MechanicEntity caster = ability.Caster;
		IntRect toSize;
		Vector3 forward;
		if (targetWrapper.Entity == null)
		{
			toSize = default(IntRect);
			forward = Vector3.forward;
		}
		else
		{
			toSize = targetWrapper.Entity.SizeRect;
			forward = targetWrapper.Entity.Forward;
		}
		if (WarhammerGeometryUtils.DistanceToInCells(casterPosition, caster.SizeRect, caster.Forward, targetWrapper.Point, toSize, forward) < ((BlueprintAbility)base.OwnerBlueprint).MinRange)
		{
			failReason = BlueprintRoot.Instance.LocalizedTexts.Reasons.TargetIsTooClose;
			return false;
		}
		if (!AllowNotStraightMovement && (ObstacleAnalyzer.TraceAlongNavmesh(casterPosition, targetWrapper.Point) - targetWrapper.Point).sqrMagnitude >= 1E-08f && !IgnoreObstacles)
		{
			failReason = BlueprintRoot.Instance.LocalizedTexts.Reasons.ObstacleBetweenCasterAndTarget;
			return false;
		}
		if (AllowNotStraightMovement || m_CasterMustStandInTarget || m_CasterMustStandNearTarget)
		{
			CustomGridNodeBase nearestNodeXZ = casterPosition.GetNearestNodeXZ();
			if (!TryGetExplicitTargetNode(ability, targetWrapper, nearestNodeXZ, out var result) || !IsPathReaching(ability, nearestNodeXZ, result))
			{
				failReason = BlueprintRoot.Instance.LocalizedTexts.Reasons.PathBlocked;
				return false;
			}
		}
		failReason = null;
		return true;
	}

	private bool TryGetExplicitTargetNode(AbilityData ability, TargetWrapper targetWrapper, CustomGridNodeBase casterNode, out CustomGridNodeBase result)
	{
		MechanicEntity caster = ability.Caster;
		result = null;
		IntRect intRect = ((targetWrapper.Entity != null) ? targetWrapper.Entity.SizeRect : default(IntRect));
		if (m_CasterMustStandInTarget)
		{
			CustomGridNodeBase nearestNodeXZUnwalkable = targetWrapper.Point.GetNearestNodeXZUnwalkable();
			if (caster.CanStandHere(nearestNodeXZUnwalkable))
			{
				result = nearestNodeXZUnwalkable;
				return true;
			}
		}
		else if (m_CasterMustStandNearTarget)
		{
			CustomGridNodeBase nearestNodeXZUnwalkable2 = targetWrapper.Point.GetNearestNodeXZUnwalkable();
			List<CustomGridNodeBase> value;
			using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
			{
				value.AddRange(GridAreaHelper.GetNodesSpiralAround(nearestNodeXZUnwalkable2, intRect, Math.Max(caster.SizeRect.Height, caster.SizeRect.Width)));
				int num = 0;
				while (num < 4 && value.Count > 0)
				{
					CustomGridNodeBase customGridNodeBase = TakeNearest(value, casterNode);
					if (WarhammerGeometryUtils.DistanceToInCells(customGridNodeBase.CoordinatesInGrid, caster.SizeRect, nearestNodeXZUnwalkable2.CoordinatesInGrid, intRect) <= 1 && caster.CanStandHere(customGridNodeBase))
					{
						num++;
						if (IsPathReaching(ability, casterNode, customGridNodeBase))
						{
							result = customGridNodeBase;
							return true;
						}
					}
				}
			}
		}
		return false;
	}

	private static CustomGridNodeBase TakeNearest(List<CustomGridNodeBase> nodes, CustomGridNodeBase from)
	{
		int index = 0;
		int num = from.CellDistanceTo(nodes[0]);
		for (int i = 1; i < nodes.Count; i++)
		{
			int num2 = from.CellDistanceTo(nodes[i]);
			if (num2 < num)
			{
				index = i;
				num = num2;
			}
		}
		CustomGridNodeBase result = nodes[index];
		nodes.RemoveAt(index);
		return result;
	}

	private bool IsPathReaching(AbilityData ability, CustomGridNodeBase casterNode, CustomGridNodeBase targetNode)
	{
		MechanicEntity caster = ability.Caster;
		List<GraphNode> path = TurnBasedPathfindingService.Instance.FindPathTB_Blocking_Cached(caster.MaybeMovementAgent, casterNode.Vector3Position, targetNode.Vector3Position, Mathf.Max(-1, ability.RangeCells * 2), IsAttackOfOpportunityDisabled(caster), m_PassThroughAllUnits).path;
		if (path.Count > 0)
		{
			return path[path.Count - 1] == targetNode;
		}
		return false;
	}

	private bool IsAttackOfOpportunityDisabled(MechanicEntity caster)
	{
		if (DisableAttacksOfOpportunity)
		{
			if (DisableOnlyIfHasFact)
			{
				return caster.Facts.Contains(CheckedFact);
			}
			return true;
		}
		return false;
	}
}
