using System.Collections.Generic;
using System.Threading.Tasks;
using Kingmaker.AI.AreaScanning;
using Kingmaker.AI.DebugUtilities;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using UnityEngine.Pool;

namespace Kingmaker.AI.BehaviourTrees.Nodes;

public class AsyncTaskNodeConsiderJumpMovement : AsyncTaskNode
{
	public AiJumpMovementScanner.JumpRefusal RefuseReason { get; private set; }

	public AiJumpMovementScanner.JumpDecision Decision { get; private set; }

	public AbilityData ReferenceAbility { get; private set; }

	public AsyncTaskNodeConsiderJumpMovement(string debugDescription)
		: base(debugDescription)
	{
	}

	protected override void InitInternal()
	{
		base.InitInternal();
		RefuseReason = AiJumpMovementScanner.JumpRefusal.None;
		Decision = default(AiJumpMovementScanner.JumpDecision);
		ReferenceAbility = null;
	}

	protected override async Task<Status> Process(Blackboard blackboard)
	{
		DecisionContext context = blackboard.DecisionContext;
		List<AbilityData> jumpAbilities;
		using (CollectionPool<List<AbilityData>, AbilityData>.Get(out jumpAbilities))
		{
			AiJumpMovementScanner.CollectJumpAbilities(context, jumpAbilities);
			if (jumpAbilities.Count == 0)
			{
				return Refuse(AiJumpMovementScanner.JumpRefusal.NoJumpAbility);
			}
			if (context.Ability == null)
			{
				return Refuse(AiJumpMovementScanner.JumpRefusal.NoReferenceAbility);
			}
			ReferenceAbility = context.Ability;
			AbilityInfo referenceAbilityInfo = new AbilityInfo(ReferenceAbility);
			if (referenceAbilityInfo.GetAbilityTargetSelector().SelectTarget(context, context.UnitNode) != null)
			{
				return Refuse(AiJumpMovementScanner.JumpRefusal.CanActFromCurrentCell);
			}
			int maxMovePoints = AiMovePointsHelper.GetMaxMovePoints(context);
			DecisionContext decisionContext = context;
			decisionContext.UnitMoveVariants = await AiAreaScanner.FindAllReachableNodesAsync(context.Unit, context.Unit.Position, maxMovePoints);
			AiJumpMovementScanner.JumpRefusal refuseReason;
			AiJumpMovementScanner.JumpDecision decision = AiJumpMovementScanner.FindJump(context, in context.UnitMoveVariants, referenceAbilityInfo, jumpAbilities, out refuseReason);
			if (!decision.IsValid)
			{
				return Refuse(refuseReason);
			}
			Decision = decision;
			AILogger.Instance.Log(new AILogMessage($"Jumping by {decision.Ability} from " + $"{decision.Origin} to {decision.Landing}"));
			if (decision.Origin != context.UnitMoveVariants.startCell.Node)
			{
				if (!TryBuildMoveCommand(context, in decision, out var moveCommand))
				{
					return Refuse(AiJumpMovementScanner.JumpRefusal.CantReachJumpOrigin);
				}
				context.MoveCommand = moveCommand;
			}
			else
			{
				context.MoveCommand = null;
			}
			context.Ability = decision.Ability;
			context.AbilityTarget = new TargetWrapper(decision.Landing.Vector3Position);
			return Status.Success;
		}
	}

	private Status Refuse(AiJumpMovementScanner.JumpRefusal reason)
	{
		RefuseReason = reason;
		if (reason != AiJumpMovementScanner.JumpRefusal.NoJumpAbility)
		{
			AILogger.Instance.Log(new AILogMessage($"No jump: {reason}"));
		}
		return Status.Failure;
	}

	private static bool TryBuildMoveCommand(DecisionContext context, in AiJumpMovementScanner.JumpDecision decision, out UnitMoveToProperParams moveCommand)
	{
		moveCommand = null;
		BaseUnitEntity unit = context.Unit;
		ForcedPath forcedPath = WarhammerPathHelper.ConstructPathTo(decision.Origin, context.UnitMoveVariants.cells);
		forcedPath.Claim(context);
		RuleCalculateMovementCost ruleCalculateMovementCost = Rulebook.Trigger(new RuleCalculateMovementCost(unit, forcedPath));
		if (ruleCalculateMovementCost.ResultPointCount < forcedPath.path.Count || !SetupMoveCommandHelper.CanStopAtNode(context, decision.Origin, SetupMoveCommandMode.BetterPosition))
		{
			forcedPath.Release(context);
			return false;
		}
		moveCommand = new UnitMoveToProperParams(forcedPath, unit.Blueprint.WarhammerMovementApPerCell, ruleCalculateMovementCost.ResultAPCostPerPoint);
		forcedPath.Release(context);
		return true;
	}
}
