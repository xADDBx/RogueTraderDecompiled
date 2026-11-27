using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility.Locator;
using Pathfinding;

namespace Kingmaker.Pathfinding;

public class NodeBlockReservationService : IService, IDisposable
{
	private static ServiceProxy<NodeBlockReservationService> InstanceProxy;

	private readonly Dictionary<CustomGridNodeBase, NodeBlockReservation> _reservations = new Dictionary<CustomGridNodeBase, NodeBlockReservation>();

	public ServiceLifetimeType Lifetime => ServiceLifetimeType.GameSession;

	public static NodeBlockReservationService Instance
	{
		get
		{
			if (InstanceProxy?.Instance == null)
			{
				Services.RegisterServiceInstance(new NodeBlockReservationService());
				InstanceProxy = Services.GetProxy<NodeBlockReservationService>();
			}
			return InstanceProxy.Instance;
		}
	}

	public int ActiveCount => _reservations.Count;

	private NodeBlockReservationService()
	{
		AstarPath.OnGraphPreScan = (OnGraphDelegate)Delegate.Combine(AstarPath.OnGraphPreScan, new OnGraphDelegate(OnGraphPreScan));
	}

	public void Dispose()
	{
		AstarPath.OnGraphPreScan = (OnGraphDelegate)Delegate.Remove(AstarPath.OnGraphPreScan, new OnGraphDelegate(OnGraphPreScan));
		ReleaseAll();
	}

	public bool TryReserve([NotNull] BaseUnitEntity unit, [NotNull] CustomGridNodeBase node, out NodeBlockReservation reservation)
	{
		reservation = null;
		if (WarhammerBlockManager.Instance == null)
		{
			PFLog.Pathfinding.Error("Can't reserve node, WarhammerBlockManager is missing");
			return false;
		}
		UnitMovementAgentBase maybeMovementAgent = unit.MaybeMovementAgent;
		if (maybeMovementAgent == null)
		{
			return false;
		}
		if (_reservations.TryGetValue(node, out var value) && !value.IsReleased)
		{
			return false;
		}
		reservation = new NodeBlockReservation(unit, node, maybeMovementAgent.Blocker);
		_reservations[node] = reservation;
		return true;
	}

	public bool TryRetarget([NotNull] NodeBlockReservation reservation, [NotNull] CustomGridNodeBase node)
	{
		if (reservation.IsReleased)
		{
			PFLog.Pathfinding.Warning($"Trying to retarget a released reservation: {reservation}");
			return false;
		}
		if (reservation.Node == node)
		{
			return true;
		}
		if (_reservations.TryGetValue(node, out var value) && !value.IsReleased)
		{
			return false;
		}
		_reservations.Remove(reservation.Node);
		reservation.Rebind(node);
		_reservations[node] = reservation;
		return true;
	}

	public void Release([CanBeNull] NodeBlockReservation reservation)
	{
		if (reservation != null)
		{
			if (_reservations.TryGetValue(reservation.Node, out var value) && value == reservation)
			{
				_reservations.Remove(reservation.Node);
			}
			reservation.Release();
		}
	}

	public void ReleaseAll()
	{
		foreach (NodeBlockReservation value in _reservations.Values)
		{
			value.Release();
		}
		_reservations.Clear();
	}

	private void OnGraphPreScan(NavGraph graph)
	{
		if (_reservations.Count > 0)
		{
			PFLog.Pathfinding.Log($"Dropping {_reservations.Count} node reservation(s) on graph rescan");
		}
		ReleaseAll();
	}
}
