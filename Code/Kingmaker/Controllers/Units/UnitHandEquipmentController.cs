using System;
using System.Collections.Generic;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View;
using Kingmaker.View.Equipment;

namespace Kingmaker.Controllers.Units;

public class UnitHandEquipmentController : IControllerTick, IController
{
	private readonly List<UnitViewHandsEquipment> m_UnitsToUpdate = new List<UnitViewHandsEquipment>();

	private readonly HashSet<UnitViewHandsEquipment> m_UnitsDelayedByBuffLoop = new HashSet<UnitViewHandsEquipment>();

	private readonly Predicate<UnitViewHandsEquipment> m_DidUpdate;

	public UnitHandEquipmentController()
	{
		m_DidUpdate = DidUpdate;
	}

	public TickType GetTickType()
	{
		return TickType.Simulation;
	}

	public void Tick()
	{
		if (!Game.Instance.IsPaused)
		{
			m_UnitsToUpdate.RemoveAll(m_DidUpdate);
		}
	}

	private bool DidUpdate(UnitViewHandsEquipment equipment)
	{
		if (!TryUpdate(equipment))
		{
			return false;
		}
		m_UnitsDelayedByBuffLoop.Remove(equipment);
		return true;
	}

	private bool TryUpdate(UnitViewHandsEquipment equipment)
	{
		BaseUnitEntity owner = equipment.Owner;
		UnitEntityView view = equipment.View;
		if (owner == null || owner.IsDisposed || owner.WillBeDestroyed || !view)
		{
			return true;
		}
		if (owner.LifeState.IsFinallyDead)
		{
			return true;
		}
		if (owner.IsSleeping)
		{
			return false;
		}
		if (!owner.State.CanAct)
		{
			return false;
		}
		if (equipment.IsCombatStateConsistent)
		{
			return true;
		}
		if (equipment.IsBuffLoopPlaying)
		{
			m_UnitsDelayedByBuffLoop.Add(equipment);
			return false;
		}
		if (m_UnitsDelayedByBuffLoop.Contains(equipment))
		{
			AbstractUnitCommand current = owner.Commands.Current;
			if (current != null && current.IsStarted)
			{
				equipment.MatchWithCurrentCombatStateImmediately();
				return true;
			}
		}
		return equipment.MatchWithCurrentCombatState();
	}

	public void ScheduleUpdate(UnitViewHandsEquipment unit)
	{
		if (!IsUpdatePendingFor(unit))
		{
			m_UnitsToUpdate.Add(unit);
		}
	}

	public bool IsUpdateShouldBeScheduledFor(UnitViewHandsEquipment unit)
	{
		if (IsUpdatePendingFor(unit))
		{
			return !unit.IsBuffLoopPlaying;
		}
		return false;
	}

	public bool IsUpdateDelayedByBuffLoop(UnitViewHandsEquipment unit)
	{
		if (IsUpdatePendingFor(unit))
		{
			return unit.IsBuffLoopPlaying;
		}
		return false;
	}

	private bool IsUpdatePendingFor(UnitViewHandsEquipment unit)
	{
		return m_UnitsToUpdate.HasItem(unit);
	}
}
