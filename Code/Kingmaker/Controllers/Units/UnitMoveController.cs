using System;
using JetBrains.Annotations;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.GameModes;
using Kingmaker.Mechanics.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.Sound.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.CodeTimer;
using Kingmaker.View;
using Kingmaker.View.Mechanics.Entities;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.Controllers.Units;

public class UnitMoveController : IControllerEnable, IController, IControllerTick
{
	private class MoveHandlerWrapper
	{
		public AbstractUnitEntity Unit;

		public Action<IUnitMoveHandler> Handler { get; }

		public MoveHandlerWrapper()
		{
			Handler = delegate(IUnitMoveHandler h)
			{
				h.HandleUnitMovement(Unit);
			};
		}
	}

	private static bool s_IsStartRotate;

	private readonly MoveHandlerWrapper m_MoveHandlerWrapper = new MoveHandlerWrapper();

	void IControllerEnable.OnEnable()
	{
		foreach (AbstractUnitEntity allUnit in Game.Instance.State.AllUnits)
		{
			if (!(allUnit.View == null))
			{
				UnitMovementAgentBase movementAgent = allUnit.View.MovementAgent;
				if (!(movementAgent == null))
				{
					ObstaclesHelper.ConnectToGroups(movementAgent);
				}
			}
		}
	}

	TickType IControllerTick.GetTickType()
	{
		return TickType.Simulation;
	}

	void IControllerTick.Tick()
	{
		if (!Game.Instance.CurrentlyLoadedArea.IsNavmeshArea || ((bool)AstarPath.active && AstarPath.active.graphs.Length != 0))
		{
			float gameDeltaTime = Game.Instance.TimeController.GameDeltaTime;
			MovableEntitiesEnumerable.Enumerator enumerator = default(MovableEntitiesEnumerable).GetEnumerator();
			while (enumerator.MoveNext())
			{
				AbstractUnitEntity current = enumerator.Current;
				TickUnit(current, gameDeltaTime);
			}
		}
	}

	private void TickUnit([NotNull] AbstractUnitEntity unit, float dt)
	{
		UnitMovementAgentBase unitMovementAgentBase = unit.View?.MovementAgent;
		if (!(unitMovementAgentBase == null))
		{
			bool isReallyMoving = ApplyChangesByAgent(unit, unitMovementAgentBase, dt);
			TryUpdateTransformPosition(unit, isReallyMoving);
			TryUpdateTransformOrientation(unit);
			LogTransform(unit);
			UpdateAgentVelocity(unitMovementAgentBase);
		}
	}

	private bool ApplyChangesByAgent(AbstractUnitEntity unit, UnitMovementAgentBase agent, float dt)
	{
		bool flag = agent.IsReallyMoving && unit.CanMove;
		bool canRotate = unit.CanRotate;
		if (flag)
		{
			agent.TickMovement(dt);
			unit.Movable.LastMoveTime = Game.Instance.TimeController.GameTime;
			if (unit.Movable.HasMotionThisSimulationTick && canRotate && agent.IsReallyMoving && !agent.NodeLinkTraverser.IsTraverseNow && (!unit.View.HasOverriddenRotatablePart || !unit.Blueprint.VisualSettings.KeepTurretOrientation))
			{
				Vector3 forward = agent.MoveDirection.To3D();
				if (forward.sqrMagnitude > 0.01f)
				{
					unit.SetOrientation(Quaternion.LookRotation(forward).eulerAngles.y);
				}
			}
			using (ProfileScope.New("Unit move handlers"))
			{
				m_MoveHandlerWrapper.Unit = unit;
				EventBus.RaiseEvent((IAbstractUnitEntity)unit, m_MoveHandlerWrapper.Handler, isCheckRuntime: true);
				m_MoveHandlerWrapper.Unit = null;
			}
		}
		if (canRotate)
		{
			float num = ((Game.Instance.CurrentMode == GameModeType.Dialog) ? (Game.Instance.TimeController.DeltaTime * agent.m_AngularSpeed) : (dt * agent.m_AngularSpeed * unit.Movable.SlowMoSpeedMod));
			num *= Game.CombatAnimSpeedUp;
			unit.UpdateSlowRotation(num);
		}
		return flag;
	}

	private static void TryUpdateTransformPosition(AbstractUnitEntity unit, bool isReallyMoving)
	{
		AbstractUnitEntityView view = unit.View;
		float num = 0f;
		if (unit.Movable.PreviousSimulationTick.HasMotion)
		{
			Vector3 viewPosition = view.InterpolationHelper.GetViewPosition(unit.Movable.PreviousPosition);
			Transform transform = view.transform;
			num = (transform.position - viewPosition).sqrMagnitude;
			transform.position = viewPosition;
		}
		if (isReallyMoving)
		{
			return;
		}
		if (IsMovingNotByAgent(unit))
		{
			UnitPartJump optional = unit.GetOptional<UnitPartJump>();
			if (optional == null || !optional.IsFlying)
			{
				if (Game.Instance.SceneControllables.HasAwaitingSettle)
				{
					return;
				}
				view.ForcePlaceAboveGround();
			}
		}
		if (num >= 1f)
		{
			view.IkController?.GrounderIk?.ResetPosition();
		}
	}

	private static bool IsMovingNotByAgent(AbstractUnitEntity unit)
	{
		if (!unit.Movable.PreviousSimulationTick.HasMotion && (!(unit.View.AnimationManager != null) || !unit.View.AnimationManager.IsGoingProne))
		{
			return unit.Features.OnElevator;
		}
		return true;
	}

	private static void TryUpdateTransformOrientation(AbstractUnitEntity unit)
	{
		bool flag = !Mathf.Approximately(unit.Orientation, unit.Movable.PreviousOrientation) || unit.Movable.PreviousSimulationTick.HasRotation;
		if (unit.View.HasOverriddenRotatablePart)
		{
			if (flag)
			{
				if (!s_IsStartRotate && unit.View.gameObject != null && unit.Blueprint.VisualSettings?.TurettRotateStart != null)
				{
					SoundEventsManager.PostEvent(unit.Blueprint.VisualSettings.TurettRotateStart, unit.View.gameObject);
					s_IsStartRotate = true;
				}
				if (Mathf.Approximately(unit.Orientation, unit.DesiredOrientation) && unit.View.gameObject != null && unit.Blueprint.VisualSettings?.TurettRotateStop != null)
				{
					SoundEventsManager.PostEvent(unit.Blueprint.VisualSettings.TurettRotateStop, unit.View.gameObject);
					s_IsStartRotate = false;
				}
			}
		}
		else if (flag && !unit.View.ForbidRotation)
		{
			unit.View.transform.rotation = Quaternion.Euler(0f, unit.Movable.PreviousOrientation, 0f);
		}
	}

	private static void UpdateAgentVelocity(UnitMovementAgentBase agent)
	{
		if (!Game.Instance.IsPaused)
		{
			agent.UpdateVelocity();
		}
	}

	private static void LogTransform(AbstractUnitEntity unit)
	{
	}
}
