using System.Threading.Tasks;
using Kingmaker.AI.AreaScanning;
using Kingmaker.AI.DebugUtilities;
using Kingmaker.EntitySystem.Entities;

namespace Kingmaker.AI.BehaviourTrees.Nodes;

public class AsyncTaskNodeCreateMoveVariants : AsyncTaskNode
{
	private class LogMessage : AILogObject
	{
		private readonly int maxMove;

		private readonly int availableMP;

		private readonly int cellsCount;

		public LogMessage(int maxMove, int availableMP, int cellsCount)
		{
			this.maxMove = maxMove;
			this.availableMP = availableMP;
			this.cellsCount = cellsCount;
		}

		public override string GetLogString()
		{
			return $"Move variants created for move range {maxMove} (available MP: {availableMP}), reachable cells: {cellsCount}";
		}
	}

	private readonly int? maxMove;

	public AsyncTaskNodeCreateMoveVariants()
	{
	}

	public AsyncTaskNodeCreateMoveVariants(int maxMove)
	{
		this.maxMove = maxMove;
	}

	public AsyncTaskNodeCreateMoveVariants(string debugDescription)
		: base(debugDescription)
	{
	}

	public AsyncTaskNodeCreateMoveVariants(string debugDescription, int maxMove)
		: base(debugDescription)
	{
		this.maxMove = maxMove;
	}

	protected override async Task<Status> Process(Blackboard blackboard)
	{
		DecisionContext context = blackboard.DecisionContext;
		BaseUnitEntity unit = context.Unit;
		int maxMove = GetMaxMove(context);
		DecisionContext decisionContext = context;
		decisionContext.UnitMoveVariants = await AiAreaScanner.FindAllReachableNodesAsync(unit, unit.Position, maxMove);
		AILogger.Instance.Log(new LogMessage(maxMove, (int)unit.CombatState.ActionPointsBlue, (!context.UnitMoveVariants.IsZero) ? context.UnitMoveVariants.cells.Count : 0));
		return Status.Success;
	}

	public int GetMaxMove(DecisionContext context)
	{
		return maxMove ?? AiMovePointsHelper.GetMaxMovePoints(context);
	}
}
