using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.CodeTimer;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;

namespace Kingmaker.Controllers.Combat;

public class AttackOfOpportunityController : IController, IUnitRunCommandHandler, ISubscriber, IUnitCommandStartHandler, ISubscriber<IMechanicEntity>, IUnitCommandEndHandler, IUnitMoveHandler, ISubscriber<IAbstractUnitEntity>, IDirectMovementHandler
{
	public void HandleDirectMovementStarted(ForcedPath path, bool disableAttacksOfOpportunity)
	{
		if (!disableAttacksOfOpportunity)
		{
			BaseUnitEntity baseUnitEntity = EventInvokerExtensions.BaseUnitEntity;
			if (baseUnitEntity != null)
			{
				IEnumerable<AttackOfOpportunityData> attacks = baseUnitEntity.CalculateAttackOfOpportunity(path);
				baseUnitEntity.GetOrCreate<PartIncomingAttacksOfOpportunity>().SetAttacks(attacks);
			}
		}
	}

	public void HandleDirectMovementEnded()
	{
		EventInvokerExtensions.BaseUnitEntity?.Remove<PartIncomingAttacksOfOpportunity>();
	}

	public void HandleUnitRunCommand(AbstractUnitCommand command)
	{
		if (command is UnitMoveToProper { DisableAttackOfOpportunity: false } unitMoveToProper)
		{
			IEnumerable<AttackOfOpportunityData> attacks = unitMoveToProper.CalculateAttackOfOpportunity();
			unitMoveToProper.Executor.GetOrCreate<PartIncomingAttacksOfOpportunity>().SetAttacks(attacks);
		}
	}

	public void HandleUnitCommandDidStart(AbstractUnitCommand command)
	{
		if (!(command is UnitUseAbility unitUseAbility))
		{
			return;
		}
		foreach (AttackOfOpportunityData item in unitUseAbility.CalculateAttackOfOpportunity())
		{
			ChooseAttackOfOpportunity(item.Attacker, unitUseAbility.Executor, item.Reason, canUseInRange: false, canMove: true);
		}
	}

	public void HandleUnitCommandDidEnd(AbstractUnitCommand command)
	{
		if (command is UnitMoveToProper)
		{
			command.Executor.Remove<PartIncomingAttacksOfOpportunity>();
		}
	}

	public void HandleUnitMovement(AbstractUnitEntity unit)
	{
		if (!TurnController.IsInTurnBasedCombat() || !(unit is BaseUnitEntity baseUnitEntity))
		{
			return;
		}
		PartIncomingAttacksOfOpportunity optional = unit.GetOptional<PartIncomingAttacksOfOpportunity>();
		if (optional == null)
		{
			return;
		}
		while (optional.NextAttack.HasValue)
		{
			AttackOfOpportunityData nextAttack = optional.NextAttack.Value;
			float magnitude = (baseUnitEntity.Position - optional.StartPosition).magnitude;
			float magnitude2 = (nextAttack.Position - optional.StartPosition).magnitude;
			if (magnitude < magnitude2)
			{
				break;
			}
			optional.AcceptNextAttack();
			if ((bool)unit.GetOptional<PartUnitInvisible>())
			{
				continue;
			}
			UnitCommandHandle unitCommandHandle = null;
			UnitPartAttackOfOpportunityModifier optional2 = nextAttack.Attacker.Parts.GetOptional<UnitPartAttackOfOpportunityModifier>();
			if (optional2 != null && optional2.EnableAndPrioritizeRangedAttack)
			{
				unitCommandHandle = MakeRangedAttackOfOpportunity(nextAttack.Attacker, baseUnitEntity, null);
				UpdateAttackOfOpportunityMadeThisTurnCount(nextAttack.Attacker, unitCommandHandle != null);
			}
			if (unitCommandHandle == null)
			{
				ChooseAttackOfOpportunity(nextAttack.Attacker, baseUnitEntity, null, canUseInRange: false, canMove: false, delegate(UnitCommandHandle h)
				{
					UpdateAttackOfOpportunityMadeThisTurnCount(nextAttack.Attacker, h != null);
				});
			}
		}
	}

	private static UnitCommandHandle MakeRangedAttackOfOpportunity(BaseUnitEntity attacker, BaseUnitEntity target, BlueprintFact reason)
	{
		if (attacker.GetThreatHandRangedAnyHand()?.MaybeWeapon != null)
		{
			UnitAttackOfOpportunityParams cmdParams = new UnitAttackOfOpportunityParams(target, reason, isRanged: true);
			return RunAttackCommand(attacker, cmdParams);
		}
		return null;
	}

	private static UnitCommandHandle MakeSpellAttackOfOpportunity(BaseUnitEntity attacker, BaseUnitEntity target, BlueprintFact reason, BlueprintAbility abilityBp)
	{
		if (abilityBp == null)
		{
			return null;
		}
		UnitAttackOfOpportunityParams cmdParams = new UnitAttackOfOpportunityParams(target, reason, abilityBp);
		return RunAttackCommand(attacker, cmdParams);
	}

	[Obsolete("To remove after success tests of async ChooseAttackOfOpportunity")]
	private static UnitCommandHandle MakeAttackOfOpportunity(BaseUnitEntity attacker, BaseUnitEntity target, BlueprintFact reason, bool canUseInRange, bool canMove, BlueprintAbility abilityBp = null)
	{
		if (abilityBp != null)
		{
			return MakeSpellAttackOfOpportunity(attacker, target, reason, abilityBp);
		}
		if (attacker.GetThreatHand()?.MaybeWeapon != null)
		{
			CustomGridNodeBase customGridNodeBase = FindSuitablePositionForAttackOfOpportunity(attacker, target);
			if (customGridNodeBase != null)
			{
				if (customGridNodeBase == attacker.CurrentUnwalkableNode)
				{
					UnitAttackOfOpportunityParams cmdParams = new UnitAttackOfOpportunityParams(target, reason, isRanged: false);
					return attacker.Commands.Run(cmdParams);
				}
				if (canMove)
				{
					WarhammerPathPlayer warhammerPathPlayer;
					using (ProfileScope.New("MakeAttackOfOpportunity.FindPathTB_Blocking"))
					{
						warhammerPathPlayer = TurnBasedPathfindingService.Instance.FindPathTB_Blocking(attacker.MovementAgent, customGridNodeBase.Vector3Position);
					}
					using (PathDisposable<WarhammerPathPlayer>.Get(warhammerPathPlayer, attacker))
					{
						if (warhammerPathPlayer.CompleteState == PathCompleteState.Complete)
						{
							UnitAttackOfOpportunityParams cmd = new UnitAttackOfOpportunityParams(target, reason, isRanged: false);
							UnitMoveToProperParams cmdParams2 = new UnitMoveToProperParams(ForcedPath.Construct(warhammerPathPlayer), 0f, null)
							{
								SlowMotionRequired = true
							};
							attacker.Commands.Run(cmdParams2);
							return attacker.Commands.AddToQueueFirst(cmd);
						}
					}
				}
			}
		}
		if (canUseInRange)
		{
			return MakeRangedAttackOfOpportunity(attacker, target, reason);
		}
		return null;
	}

	private static void ChooseAttackOfOpportunity(BaseUnitEntity attacker, BaseUnitEntity target, BlueprintFact reason, bool canUseInRange, bool canMove, Action<UnitCommandHandle> callback = null, BlueprintAbility abilityBp = null)
	{
		if (abilityBp != null)
		{
			UnitCommandHandle obj = MakeSpellAttackOfOpportunity(attacker, target, reason, abilityBp);
			callback?.Invoke(obj);
		}
		else if (attacker.GetThreatHand()?.MaybeWeapon != null)
		{
			GetSuitablePositionForAttackOfOpportunity(attacker, target, canMove, delegate(CustomGridNodeBase suitableAttackerNode, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
			{
				UnitCommandHandle obj3 = MakeAttackOfOpportunity(suitableAttackerNode, attacker, target, reason, canMove, canUseInRange, reachable);
				callback?.Invoke(obj3);
			});
		}
		else if (canUseInRange)
		{
			UnitCommandHandle obj2 = MakeRangedAttackOfOpportunity(attacker, target, reason);
			callback?.Invoke(obj2);
		}
		else
		{
			callback?.Invoke(null);
		}
	}

	private static UnitCommandHandle MakeAttackOfOpportunity(CustomGridNodeBase suitableAttackerNode, BaseUnitEntity attacker, BaseUnitEntity target, BlueprintFact reason, bool canMove, bool canUseInRange, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
	{
		if (suitableAttackerNode == null)
		{
			if (!canUseInRange)
			{
				return null;
			}
			return MakeRangedAttackOfOpportunity(attacker, target, reason);
		}
		if (suitableAttackerNode == attacker.CurrentUnwalkableNode)
		{
			return RunAttackCommand(attacker, new UnitAttackOfOpportunityParams(target, reason, isRanged: false));
		}
		if (canMove && CanReachWithMovePoints(attacker, suitableAttackerNode, reachable))
		{
			ForcedPath path = WarhammerPathHelper.ConstructPathTo(suitableAttackerNode, reachable);
			UnitAttackOfOpportunityParams cmd = new UnitAttackOfOpportunityParams(target, reason, isRanged: false);
			UnitMoveToProperParams cmdParams = new UnitMoveToProperParams(path, 0f, null)
			{
				SlowMotionRequired = true
			};
			attacker.Commands.Run(cmdParams);
			return attacker.Commands.AddToQueueFirst(cmd);
		}
		if (!canUseInRange)
		{
			return null;
		}
		return MakeRangedAttackOfOpportunity(attacker, target, reason);
	}

	private static UnitCommandHandle RunAttackCommand(BaseUnitEntity attacker, UnitCommandParams cmdParams)
	{
		AbstractUnitCommand current = attacker.Commands.Current;
		if (current == null || !current.IsFinished)
		{
			return attacker.Commands.Run(cmdParams);
		}
		return attacker.Commands.ForceAddToQueueFirst(cmdParams);
	}

	private static bool CanReachWithMovePoints(BaseUnitEntity attacker, CustomGridNodeBase node, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
	{
		if (reachable == null || !reachable.TryGetValue(node, out var value))
		{
			return false;
		}
		float num = attacker.GetCombatStateOptional()?.ActionPointsBlue ?? (-1f);
		if (!(num < 0f))
		{
			return value.Length <= num;
		}
		return true;
	}

	[Obsolete("To remove after success tests of async version")]
	public UnitCommandHandle Provoke(BaseUnitEntity target, BaseUnitEntity attacker, BlueprintFact reason, bool canUseInRange, bool canMove, BlueprintAbility abilityBp = null)
	{
		if (!attacker.CanMakeAttackOfOpportunity(target, canUseInRange, abilityBp != null))
		{
			return null;
		}
		UnitCommandHandle unitCommandHandle = MakeAttackOfOpportunity(attacker, target, reason, canUseInRange, canMove, abilityBp);
		UpdateAttackOfOpportunityMadeThisTurnCount(attacker, unitCommandHandle != null);
		return unitCommandHandle;
	}

	public void ProvokeAsync(BaseUnitEntity target, BaseUnitEntity attacker, BlueprintFact reason, bool canUseInRange, bool canMove, BlueprintAbility abilityBp = null, Action<UnitCommandHandle> callback = null, bool isCounterAttack = false)
	{
		if (!attacker.CanMakeAttackOfOpportunity(target, canUseInRange, abilityBp != null, isCounterAttack))
		{
			callback?.Invoke(null);
			return;
		}
		ChooseAttackOfOpportunity(attacker, target, reason, canUseInRange, canMove, delegate(UnitCommandHandle handle)
		{
			UpdateAttackOfOpportunityMadeThisTurnCount(attacker, handle != null);
			callback?.Invoke(handle);
		}, abilityBp);
	}

	private static void UpdateAttackOfOpportunityMadeThisTurnCount(BaseUnitEntity attacker, bool made)
	{
		if (made)
		{
			PartUnitCombatState combatStateOptional = attacker.GetCombatStateOptional();
			if (combatStateOptional != null)
			{
				combatStateOptional.AttacksOfOpportunityMadeThisTurnCount++;
			}
		}
	}

	public void Provoke(BaseUnitEntity target, BlueprintFact reason, bool canUseInRange, bool canMove)
	{
		foreach (BaseUnitEntity engagedByUnit in target.GetEngagedByUnits())
		{
			ProvokeAsync(target, engagedByUnit, reason, canUseInRange, canMove);
		}
	}

	[CanBeNull]
	[Obsolete("To remove after success tests of async GetSuitablePositionForAttackOfOpportunity")]
	private static CustomGridNodeBase FindSuitablePositionForAttackOfOpportunity(BaseUnitEntity attacker, BaseUnitEntity target)
	{
		using (ProfileScope.New("AttackOfOpportunityController.FindSuitablePositionForAttackOfOpportunity"))
		{
			CustomGridNode customGridNode = attacker?.CurrentUnwalkableNode;
			if (customGridNode == null)
			{
				return null;
			}
			int attackOfOpportunityThreatingRange = attacker.GetThreatHand().GetAttackOfOpportunityThreatingRange(attacker);
			int num = attacker.DistanceToInCells(target);
			if (attackOfOpportunityThreatingRange >= num)
			{
				return customGridNode;
			}
			int width = target.SizeRect.Width;
			int height = target.SizeRect.Height;
			int num2 = num + Math.Max(width, height) + Math.Min(width, height) / 2 + 1;
			foreach (var item in (from i in TurnBasedPathfindingService.Instance.FindAllReachableTiles_Blocking(attacker.MovementAgent, customGridNode.Vector3Position, num2).Values
				select (Node: i.Node, Len: i.Length, Distance: target.DistanceToInCells(i.Node.Vector3Position)) into i
				orderby i.Distance, i.Len
				select i).ToTempList())
			{
				if (attacker.IsThreat(target.CurrentUnwalkableNode, item.Node.Vector3Position, target.SizeRect) && attacker.CanStandHere(item.Node))
				{
					return (CustomGridNodeBase)item.Node;
				}
			}
			return null;
		}
	}

	private static void GetSuitablePositionForAttackOfOpportunity(BaseUnitEntity attacker, BaseUnitEntity target, bool canMove, Action<CustomGridNodeBase, Dictionary<GraphNode, WarhammerPathPlayerCell>> callback)
	{
		CustomGridNode customGridNode = attacker?.CurrentUnwalkableNode;
		if (customGridNode == null)
		{
			callback?.Invoke(null, null);
			return;
		}
		int attackOfOpportunityThreatingRange = attacker.GetThreatHand().GetAttackOfOpportunityThreatingRange(attacker);
		int num = attacker.DistanceToInCells(target);
		if (attackOfOpportunityThreatingRange >= num)
		{
			callback?.Invoke(customGridNode, null);
			return;
		}
		if (!canMove)
		{
			callback?.Invoke(null, null);
			return;
		}
		int num2 = CalculateSearchDistance(target, num);
		BaseUnitEntity localAttacker = attacker;
		BaseUnitEntity localTarget = target;
		TurnBasedPathfindingService.Instance.FindAllReachableTiles_Delayed(localAttacker.MovementAgent, customGridNode.Vector3Position, num2, delegate(Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
		{
			callback?.Invoke(GetAttackOfOpportunityPosition(localAttacker, localTarget, reachable), reachable);
		});
	}

	[CanBeNull]
	private static CustomGridNodeBase GetAttackOfOpportunityPosition(BaseUnitEntity attacker, BaseUnitEntity target, Dictionary<GraphNode, WarhammerPathPlayerCell> reachable)
	{
		if (reachable == null || reachable.Count == 0)
		{
			return null;
		}
		foreach (var item in (from c in reachable.Values
			select new
			{
				Node = c.Node,
				Len = c.Length,
				Distance = target.DistanceToInCells(c.Node.Vector3Position)
			} into n
			orderby n.Distance, n.Len
			select n).ToTempList())
		{
			if (attacker.IsThreat(target.CurrentUnwalkableNode, item.Node.Vector3Position, target.SizeRect) && attacker.CanStandHere(item.Node))
			{
				return (CustomGridNodeBase)item.Node;
			}
		}
		return null;
	}

	private static int CalculateSearchDistance(BaseUnitEntity target, int distanceToTarget)
	{
		int width = target.SizeRect.Width;
		int height = target.SizeRect.Height;
		return distanceToTarget + Math.Max(width, height) + Math.Min(width, height) / 2 + 1;
	}
}
