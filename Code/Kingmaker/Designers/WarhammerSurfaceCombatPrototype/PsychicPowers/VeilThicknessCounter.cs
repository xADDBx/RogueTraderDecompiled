using System.Collections.Generic;
using Core.Cheats;
using Kingmaker.Controllers;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility.DotNetExtensions;

namespace Kingmaker.Designers.WarhammerSurfaceCombatPrototype.PsychicPowers;

public class VeilThicknessCounter : IUnitCommandEndHandler, ISubscriber<IMechanicEntity>, ISubscriber, IAbilityExecutionProcessClearedHandler, ITurnBasedModeHandler, IRoundStartHandler
{
	private readonly HashSet<AbilityExecutionContext> m_PendingCasts = new HashSet<AbilityExecutionContext>();

	private int m_Value => (Game.Instance.LoadedAreaState?.AreaVailPart?.Vail).GetValueOrDefault();

	public int Value
	{
		get
		{
			return m_Value;
		}
		set
		{
			int delta = value - m_Value;
			Game.Instance.LoadedAreaState.AreaVailPart.Vail = value;
			if (Game.Instance.CurrentMode != GameModeType.SpaceCombat)
			{
				EventBus.RaiseEvent(delegate(IVeilThicknessChangedHandler h)
				{
					h.HandleVeilThicknessValueChanged(delta, m_Value);
				});
			}
		}
	}

	public void OnEnable()
	{
		ReadonlyList<AbilityExecutionProcess> abilities = Game.Instance.AbilityExecutor.Abilities;
		m_PendingCasts.RemoveWhere((AbilityExecutionContext context) => !abilities.HasItem((AbilityExecutionProcess process) => process.Context == context));
		EventBus.RaiseEvent(delegate(IVeilThicknessChangedHandler h)
		{
			h.HandleVeilThicknessValueChanged(0, Game.Instance.TurnController.VeilThicknessCounter.Value);
		});
	}

	public void HandleUnitCommandDidEnd(AbstractUnitCommand command)
	{
		if (command.Executor.IsInCombat && command is UnitUseAbility { ExecutionProcess: { } executionProcess } unitUseAbility && unitUseAbility.Ability.Blueprint.IsPsykerAbility)
		{
			if (executionProcess.IsEnded)
			{
				AddVeilForCast(command.Executor, unitUseAbility.Ability);
			}
			else
			{
				m_PendingCasts.Add(executionProcess.Context);
			}
		}
	}

	public void HandleExecutionProcessCleared(AbilityExecutionContext context)
	{
		if (m_PendingCasts.Remove(context))
		{
			AddVeilForCast(context.Caster, context.Ability);
		}
	}

	private void AddVeilForCast(MechanicEntity caster, AbilityData ability)
	{
		Value = Rulebook.Trigger(new RuleCalculateVeilCount(caster, ability)).Result;
	}

	public void HandleTurnBasedModeSwitched(bool isTurnBased)
	{
		if (!isTurnBased)
		{
			m_PendingCasts.Clear();
			ResetValueOutOfCombat();
		}
	}

	public void ResetValueOutOfCombat()
	{
		if (!Game.Instance.TurnController.TbActive)
		{
			Value = Rulebook.Trigger(new RuleCalculateVeilCount(Game.Instance.Player.MainCharacterEntity, isTurnBaseSwitched: true, isNewRoundStart: false)).Result;
		}
	}

	public void HandleRoundStart(bool isTurnBased)
	{
		if (isTurnBased)
		{
			Value = Rulebook.Trigger(new RuleCalculateVeilCount(Game.Instance.Player.MainCharacterEntity, isTurnBaseSwitched: false, isNewRoundStart: true)).Result;
		}
	}

	[Cheat(Name = "veil_remove", Description = "Decreases veil thickness by specified value (default = 1)", Category = "Combat")]
	public static void DecreaseVeil(int value = 1)
	{
		Game.Instance.TurnController.VeilThicknessCounter.Value = Rulebook.Trigger(new RuleCalculateVeilCount(Game.Instance.Player.MainCharacterEntity, -value)).Result;
	}

	[Cheat(Name = "veil_add", Description = "Increases veil thickness by specified value (default = 1)", Category = "Combat")]
	public static void IncreaseVeil(int value = 1)
	{
		Game.Instance.TurnController.VeilThicknessCounter.Value = Rulebook.Trigger(new RuleCalculateVeilCount(Game.Instance.Player.MainCharacterEntity, value)).Result;
	}

	[Cheat(Name = "veil_clear", Description = "Clears all veil thickness", Category = "Combat")]
	public static void ClearVeil()
	{
		Game.Instance.TurnController.VeilThicknessCounter.Value = Rulebook.Trigger(new RuleCalculateVeilCount(Game.Instance.Player.MainCharacterEntity, -Game.Instance.TurnController.VeilThicknessCounter.Value)).Result;
	}
}
