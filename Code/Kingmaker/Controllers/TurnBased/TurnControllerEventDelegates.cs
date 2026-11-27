using System;
using Kingmaker.PubSubSystem;

namespace Kingmaker.Controllers.TurnBased;

internal static class TurnControllerEventDelegates
{
	public static readonly Action<ITurnBasedModeStartHandler> TurnBasedModeStarted = delegate(ITurnBasedModeStartHandler h)
	{
		h.HandleTurnBasedModeStarted();
	};

	public static readonly Action<ITurnBasedModeResumeHandler> TurnBasedModeResumed = delegate(ITurnBasedModeResumeHandler h)
	{
		h.HandleTurnBasedModeResumed();
	};

	public static readonly Action<ITurnBasedModeHandler> TurnBasedModeSwitchedOn = delegate(ITurnBasedModeHandler h)
	{
		h.HandleTurnBasedModeSwitched(isTurnBased: true);
	};

	public static readonly Action<ITurnBasedModeHandler> TurnBasedModeSwitchedOff = delegate(ITurnBasedModeHandler h)
	{
		h.HandleTurnBasedModeSwitched(isTurnBased: false);
	};

	public static readonly Action<IEntityJoinTBCombat> EntityJoinTBCombat = delegate(IEntityJoinTBCombat h)
	{
		h.HandleEntityJoinTBCombat();
	};

	public static readonly Action<IRoundEndHandler> RoundEndFirst = delegate(IRoundEndHandler h)
	{
		h.HandleRoundEnd(Game.Instance.TurnController.TurnBasedModeActive, isFirst: true);
	};

	public static readonly Action<IRoundEndHandler> RoundEndNotFirst = delegate(IRoundEndHandler h)
	{
		h.HandleRoundEnd(Game.Instance.TurnController.TurnBasedModeActive, isFirst: false);
	};

	public static readonly Action<IRoundStartHandler> RoundStart = delegate(IRoundStartHandler h)
	{
		h.HandleRoundStart(Game.Instance.TurnController.TurnBasedModeActive);
	};

	public static readonly Action<IInterruptTurnContinueHandler> UnitContinueInterruptTurn = delegate(IInterruptTurnContinueHandler h)
	{
		h.HandleUnitContinueInterruptTurn();
	};

	public static readonly Action<IContinueTurnHandler> UnitContinueTurnTb = delegate(IContinueTurnHandler h)
	{
		h.HandleUnitContinueTurn(isTurnBased: true);
	};

	public static readonly Action<IContinueTurnHandler> UnitContinueTurnRt = delegate(IContinueTurnHandler h)
	{
		h.HandleUnitContinueTurn(isTurnBased: false);
	};

	public static readonly Action<ITurnStartHandler> UnitStartTurnTb = delegate(ITurnStartHandler h)
	{
		h.HandleUnitStartTurn(isTurnBased: true);
	};

	public static readonly Action<ITurnStartHandler> UnitStartTurnRt = delegate(ITurnStartHandler h)
	{
		h.HandleUnitStartTurn(isTurnBased: false);
	};

	public static readonly Action<IInterruptTurnEndHandler> UnitEndInterruptTurn = delegate(IInterruptTurnEndHandler h)
	{
		h.HandleUnitEndInterruptTurn();
	};

	public static readonly Action<ITurnEndHandler> UnitEndTurn = delegate(ITurnEndHandler h)
	{
		h.HandleUnitEndTurn(Game.Instance.TurnController.TurnBasedModeActive);
	};

	public static readonly Action<IUnitMissedTurnHandler> UnitMissedTurn = delegate(IUnitMissedTurnHandler h)
	{
		h.HandleOnMissedTurn();
	};

	public static readonly Action<IInterruptCurrentTurnHandler> InterruptCurrentTurn = delegate(IInterruptCurrentTurnHandler h)
	{
		h.HandleOnInterruptCurrentTurn();
	};

	public static readonly Action<IPreparationTurnBeginHandler> BeginPreparationTurnCanDeploy = delegate(IPreparationTurnBeginHandler h)
	{
		h.HandleBeginPreparationTurn(canDeploy: true);
	};

	public static readonly Action<IPreparationTurnBeginHandler> BeginPreparationTurnNoDeploy = delegate(IPreparationTurnBeginHandler h)
	{
		h.HandleBeginPreparationTurn(canDeploy: false);
	};

	public static readonly Action<IPreparationTurnEndHandler> EndPreparationTurn = delegate(IPreparationTurnEndHandler h)
	{
		h.HandleEndPreparationTurn();
	};
}
