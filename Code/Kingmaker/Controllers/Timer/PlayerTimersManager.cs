using System.Collections.Generic;
using Kingmaker.AreaLogic.Etudes;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Newtonsoft.Json;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.Controllers.Timer;

public class PlayerTimersManager : IAreaHandler, ISubscriber, IPartyCombatHandler, ITurnEndHandler, ISubscriber<IMechanicEntity>, IInterruptTurnEndHandler, IInterruptCurrentTurnHandler, IContinueTurnHandler, IInterruptTurnContinueHandler, IGameModeHandler, IHashable
{
	[JsonProperty]
	private readonly List<PlayerTimer> m_Timers = new List<PlayerTimer>();

	public IReadOnlyList<PlayerTimer> Timers => m_Timers;

	public void Start(PlayerTimer timer)
	{
		StopAllTimersByBlueprint(timer.Blueprint);
		m_Timers.Add(timer);
		InitTimer(timer);
	}

	public void Stop(BlueprintPlayerTimer timerBp)
	{
		StopAllTimersByBlueprint(timerBp);
	}

	public void SetPaused(BlueprintPlayerTimer timerBp, bool isPaused)
	{
		foreach (PlayerTimer timer in m_Timers)
		{
			if (timer.Blueprint == timerBp)
			{
				bool isPaused2 = timer.IsPaused;
				timer.IsForcePaused = isPaused;
				OnPausedChanged(timer, isPaused2);
			}
		}
	}

	public void OnPostLoad()
	{
		foreach (PlayerTimer timer in m_Timers)
		{
			InitTimer(timer);
		}
	}

	private void InitTimer(PlayerTimer timer)
	{
		timer.Stopped += OnStopped;
		if (!timer.IsPaused)
		{
			SendSubscribeTimerEvent(timer);
		}
		void OnStopped()
		{
			timer.Stopped -= OnStopped;
			m_Timers.Remove(timer);
			SendHideTimerUIEvent(timer);
		}
	}

	public void OnAreaBeginUnloading()
	{
		StopAllTimersByScope(PlayerTimer.ScopeType.Area);
	}

	public void OnAreaDidLoad()
	{
	}

	public void HandlePartyCombatStateChanged(bool inCombat)
	{
		if (!inCombat)
		{
			StopAllTimersByScope(PlayerTimer.ScopeType.Combat);
			StopAllTimersByScope(PlayerTimer.ScopeType.CombatTurn, includeSuspended: true);
		}
	}

	public void HandleUnitEndTurn(bool isTurnBased)
	{
		if (isTurnBased)
		{
			StopAllTimersByScope(PlayerTimer.ScopeType.CombatTurn, includeSuspended: true);
		}
	}

	public void HandleUnitEndInterruptTurn()
	{
		StopAllTimersByScope(PlayerTimer.ScopeType.CombatTurn);
	}

	public void HandleOnInterruptCurrentTurn()
	{
		foreach (PlayerTimer timer in m_Timers)
		{
			if (timer.Scope == PlayerTimer.ScopeType.CombatTurn && !timer.TurnOwner.IsNull && !timer.IsSuspended)
			{
				bool isPaused = timer.IsPaused;
				timer.IsSuspended = true;
				OnPausedChanged(timer, isPaused);
			}
		}
	}

	public void HandleUnitContinueTurn(bool isTurnBased)
	{
		ResumeSuspendedTimers(EventInvokerExtensions.MechanicEntity);
	}

	public void HandleUnitContinueInterruptTurn()
	{
		ResumeSuspendedTimers(EventInvokerExtensions.MechanicEntity);
	}

	private void ResumeSuspendedTimers(MechanicEntity turnOwner)
	{
		foreach (PlayerTimer timer in m_Timers)
		{
			if (timer.IsSuspended && !(timer.TurnOwner != turnOwner))
			{
				bool isPaused = timer.IsPaused;
				timer.IsSuspended = false;
				OnPausedChanged(timer, isPaused);
			}
		}
	}

	private static void OnPausedChanged(PlayerTimer timer, bool wasPaused)
	{
		if (timer.IsPaused != wasPaused && IsTimersAllowedForGameMode(Game.Instance.CurrentMode))
		{
			if (timer.IsPaused)
			{
				SendHideTimerUIEvent(timer);
				SendCancelTimerEvent(timer);
			}
			else
			{
				SendSubscribeTimerEvent(timer);
			}
		}
	}

	public void OnGameModeStart(GameModeType gameMode)
	{
		if (!IsTimersAllowedForGameMode(gameMode))
		{
			return;
		}
		foreach (PlayerTimer timer in m_Timers)
		{
			if (!timer.IsPaused)
			{
				SendSubscribeTimerEvent(timer);
			}
		}
	}

	public void OnGameModeStop(GameModeType gameMode)
	{
		if (!IsTimersAllowedForGameMode(gameMode))
		{
			return;
		}
		foreach (PlayerTimer timer in m_Timers)
		{
			if (!timer.IsPaused)
			{
				SendHideTimerUIEvent(timer);
				SendCancelTimerEvent(timer);
			}
		}
	}

	private static bool IsTimersAllowedForGameMode(GameModeType gameMode)
	{
		return gameMode == GameModeType.Default;
	}

	private void StopAllTimersByScope(PlayerTimer.ScopeType scope, bool includeSuspended = false)
	{
		for (int num = m_Timers.Count - 1; num >= 0; num--)
		{
			PlayerTimer playerTimer = m_Timers[num];
			if (playerTimer.Scope == scope && (!playerTimer.IsSuspended || includeSuspended))
			{
				StopTimer(playerTimer);
			}
		}
	}

	private void StopAllTimersByBlueprint(BlueprintPlayerTimer timerBp)
	{
		for (int num = m_Timers.Count - 1; num >= 0; num--)
		{
			PlayerTimer playerTimer = m_Timers[num];
			if (playerTimer.Blueprint == timerBp && !playerTimer.IsSuspended)
			{
				StopTimer(playerTimer);
			}
		}
	}

	private static void StopTimer(PlayerTimer timer)
	{
		SendCancelTimerEvent(timer);
		timer.Stop();
	}

	private static void SendSubscribeTimerEvent(PlayerTimer timer)
	{
		EventBus.RaiseEvent(delegate(ITimerHandler e)
		{
			e.SubscribeTimer(timer);
		});
		EventBus.RaiseEvent(delegate(ITimerCounterUIHandler h)
		{
			h.ShowTimerCounter(new TimerShowCounterUIStruct(timer));
		});
	}

	private static void SendCancelTimerEvent(PlayerTimer timer)
	{
		EventBus.RaiseEvent(delegate(ITimerHandler e)
		{
			e.CancelTimer(timer);
		});
	}

	private static void SendHideTimerUIEvent(PlayerTimer timer)
	{
		EventBus.RaiseEvent(delegate(ITimerCounterUIHandler h)
		{
			h.HideTimerCounter(timer.Blueprint.AssetGuid);
		});
	}

	public virtual Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		List<PlayerTimer> timers = m_Timers;
		if (timers != null)
		{
			for (int i = 0; i < timers.Count; i++)
			{
				Hash128 val = ClassHasher<PlayerTimer>.GetHash128(timers[i]);
				result.Append(ref val);
			}
		}
		return result;
	}
}
