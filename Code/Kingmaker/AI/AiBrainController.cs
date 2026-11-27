using System;
using Core.Cheats;
using Kingmaker.AI.DebugUtilities;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.SpaceCombat.MeteorStream;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Enums;

namespace Kingmaker.AI;

public class AiBrainController : IControllerTick, IController, ITurnStartHandler, ISubscriber<IMechanicEntity>, ISubscriber, IInterruptTurnStartHandler, IContinueTurnHandler, IInterruptTurnContinueHandler, ITurnBasedModeHandler, IAbilityExecutionProcessHandler
{
	[Cheat(Description = "Auto-combat: seconds the AI waits before starting its turn (default 0.5).", Category = "AI")]
	public static float SecondsToWaitAtStart { get; set; } = 0.5f;


	[Cheat(Description = "Auto-combat: seconds the AI waits after finishing its turn (default 0.5).", Category = "AI")]
	public static float SecondsToWaitAtEnd { get; set; } = 0.5f;


	[Cheat(Description = "Auto-combat: max seconds allowed for one AI turn before timing out (default 40).", Category = "AI")]
	public static float SecondsAiTimeout { get; set; } = 40f;


	[Cheat(Description = "Toggles AI auto-play of the party during combat.", Category = "AI")]
	public static bool AutoCombat { get; set; } = false;


	public static TimeSpan TimeToWaitAtStart => TimeSpan.FromSeconds(SecondsToWaitAtStart);

	private static TimeSpan TimeToWaitAtEnd => TimeSpan.FromSeconds(SecondsToWaitAtEnd);

	private static TimeSpan AiTimeout => TimeSpan.FromSeconds(SecondsAiTimeout);

	private TimeSpan CurrentUnitTurnStartTime => Game.Instance.TurnController.CurrentUnit.GetBrainOptional()?.TurnStartTime ?? default(TimeSpan);

	private TimeSpan CurrentUnitTurnEndTime => Game.Instance.TurnController.CurrentUnit.GetBrainOptional()?.TurnEndTime ?? default(TimeSpan);

	public float AiAbilitySpeedMod { get; private set; } = 1f;


	public bool IsBusy
	{
		get
		{
			foreach (AbilityExecutionProcess ability in Game.Instance.AbilityExecutor.Abilities)
			{
				MechanicEntity caster = ability.Context.Ability.Caster;
				if (caster != null && caster.IsInCombat)
				{
					return true;
				}
			}
			foreach (MechanicEntity item in Game.Instance.TurnController.UnitsInCombat)
			{
				if (item.HasRunningOrQueuedCommands || item.IsDoingJumping || item.IsForceMoved)
				{
					return true;
				}
			}
			return false;
		}
	}

	public void HandleUnitStartTurn(bool isTurnBased)
	{
		if (isTurnBased && ((!(EventInvokerExtensions.MechanicEntity?.HasMechanicFeature(MechanicsFeatureType.HasNoStandardTurn))) ?? true))
		{
			HandleStartTurn();
		}
	}

	public void HandleUnitStartInterruptTurn(InterruptionData interruptionData)
	{
		HandleStartTurn();
	}

	public void HandleUnitContinueTurn(bool isTurnBased)
	{
		if (isTurnBased)
		{
			HandleStartTurn();
		}
	}

	void IInterruptTurnContinueHandler.HandleUnitContinueInterruptTurn()
	{
		HandleStartTurn();
	}

	private void HandleStartTurn()
	{
		MechanicEntity mechanicEntity = EventInvokerExtensions.MechanicEntity;
		if (Game.Instance.TurnController.IsAiTurn || AutoCombat)
		{
			mechanicEntity.GetBrainOptional()?.Init();
		}
		AILogger.Instance.Log(AILogTurn.StartTurn(mechanicEntity));
	}

	public TickType GetTickType()
	{
		return TickType.Simulation;
	}

	public void Tick()
	{
		if (!Game.Instance.TurnController.TurnBasedModeActive || (!Game.Instance.TurnController.IsAiTurn && !AutoCombat) || Game.Instance.TurnController.EndingTurn)
		{
			return;
		}
		MechanicEntity currentUnit = Game.Instance.TurnController.CurrentUnit;
		if (currentUnit == null || currentUnit is MeteorStreamEntity)
		{
			return;
		}
		PartUnitBrain brainOptional = currentUnit.GetBrainOptional();
		if (brainOptional == null)
		{
			AILogger.Instance.Error(new AILogReason(AILogReasonType.BrainIsNull));
			EndUnitTurn(currentUnit, force: true);
			return;
		}
		if (Game.Instance.TimeController.RealTime - CurrentUnitTurnStartTime > AiTimeout)
		{
			AILogger.Instance.Error(new AILogReason(AILogReasonType.AITimeout));
			PFLog.AI.Error("current unit " + currentUnit.Name + ". Running ability : " + Game.Instance.AbilityExecutor.Abilities.FirstItem()?.Context?.AbilityBlueprint.Name);
			currentUnit.GetCommandsOptional()?.InterruptAll((AbstractUnitCommand cmd) => true);
			brainOptional.UpdateIdleRoundsCounter();
			EndUnitTurn(currentUnit, force: true);
			return;
		}
		brainOptional.Tick();
		if (currentUnit != null && currentUnit.IsInSquad)
		{
			if (Game.Instance.TimeController.RealTime > CurrentUnitTurnEndTime)
			{
				brainOptional.UpdateIdleRoundsCounter();
				EndUnitTurn(currentUnit);
			}
		}
		else if (Game.Instance.TimeController.RealTime - CurrentUnitTurnEndTime > TimeToWaitAtEnd)
		{
			brainOptional.UpdateIdleRoundsCounter();
			EndUnitTurn(currentUnit);
		}
	}

	private static void EndUnitTurn(MechanicEntity unit, bool force = false)
	{
		TurnController turnController = Game.Instance.TurnController;
		if (force || turnController.CanEndTurn)
		{
			turnController.RequestEndTurn();
			AILogger.Instance.Log(AILogTurn.EndTurn(unit));
		}
	}

	public void HandleTurnBasedModeSwitched(bool isTurnBased)
	{
		if (isTurnBased)
		{
			AILogger.Instance.ClearAll();
		}
	}

	public void HandleExecutionProcessStart(AbilityExecutionContext context)
	{
	}

	public void HandleExecutionProcessEnd(AbilityExecutionContext context)
	{
		MechanicEntity currentUnit = Game.Instance.TurnController.CurrentUnit;
		if (currentUnit != null && currentUnit.IsInSquad && context.Caster == currentUnit)
		{
			EndUnitTurn(currentUnit);
		}
	}
}
