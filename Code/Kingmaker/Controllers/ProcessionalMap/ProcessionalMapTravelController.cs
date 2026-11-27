using Dreamteck.Splines;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.Sound.Base;
using UnityEngine;

namespace Kingmaker.Controllers.ProcessionalMap;

public class ProcessionalMapTravelController : IControllerTick, IController
{
	private ProcessionalMapRouteEntity m_Route;

	private bool m_Reverse;

	private ProcessionalMapObjectEntity m_To;

	private GameObject m_MoveSoundEmitter;

	public ProcessionalMapRouteEntity Route => m_Route;

	public ProcessionalMapObjectEntity To => m_To;

	public bool IsReverse => m_Reverse;

	public bool IsTravelling
	{
		get
		{
			if (m_To == null)
			{
				if (Mover != null)
				{
					return Mover.IsMoving;
				}
				return false;
			}
			return true;
		}
	}

	public bool IsFlightInProgress => m_To != null;

	private static ProcessionalMapShipMover Mover => Game.Instance.ProcessionalMapController.Mover;

	public TickType GetTickType()
	{
		return TickType.Simulation;
	}

	public void Tick()
	{
		ProcessionalMapShipMover mover = Mover;
		if (!(mover == null) && mover.IsMoving)
		{
			mover.Tick(Game.Instance.TimeController.GameDeltaTime);
		}
	}

	public void StartTravel(ProcessionalMapRouteEntity route, bool reverse, ProcessionalMapObjectEntity to)
	{
		ProcessionalMapShipMover mover = Mover;
		SplineComputer splineComputer = route?.View?.Spline;
		if (!(splineComputer == null) && to != null && !(mover == null))
		{
			m_Route = route;
			m_Reverse = reverse;
			m_To = to;
			ProcessionalMapRouteView view = route.View;
			mover.StartMove(splineComputer, reverse, view.FlightSpeed, HandleArrived, delegate(double percent)
			{
				view.SetFlightProgress(percent, reverse);
			});
			m_MoveSoundEmitter = mover.Target.gameObject;
			PostMoveSound(BlueprintRoot.Instance.FxRoot.ProcessionalShipMoveSoundStart);
			EventBus.RaiseEvent(delegate(IProcessionalMapTravelStartedHandler h)
			{
				h.HandleProcessionalMapTravelStarted();
			});
		}
	}

	public void StopTravel()
	{
		ProcessionalMapShipMover mover = Mover;
		if (mover != null)
		{
			mover.Stop();
		}
		m_Route?.View?.RefreshLineStyle();
		ClearTravel();
	}

	private void HandleArrived()
	{
		ProcessionalMapObjectEntity to = m_To;
		m_Route?.View?.MarkTraversed();
		ClearTravel();
		Game.Instance.ProcessionalMapController.CompleteTravel(to);
	}

	private void ClearTravel()
	{
		if (m_To != null)
		{
			PostMoveSound(BlueprintRoot.Instance.FxRoot.ProcessionalShipMoveSoundEnd);
		}
		m_MoveSoundEmitter = null;
		m_Route = null;
		m_Reverse = false;
		m_To = null;
	}

	private void PostMoveSound(string eventName)
	{
		if (!(m_MoveSoundEmitter == null) && !string.IsNullOrEmpty(eventName))
		{
			SoundEventsManager.PostEvent(eventName, m_MoveSoundEmitter);
		}
	}
}
