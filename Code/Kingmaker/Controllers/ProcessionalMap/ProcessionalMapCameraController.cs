using Kingmaker.Blueprints.Camera;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Controllers.Rest;
using Kingmaker.GameModes;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.View;
using UnityEngine;

namespace Kingmaker.Controllers.ProcessionalMap;

public class ProcessionalMapCameraController : CameraController, IAreaHandler, ISubscriber, IControllerStop, IController, IAdditiveAreaSwitchHandler
{
	private ProcessionalMapShipMover m_ShipMover;

	private bool m_ListenerOverridden;

	private Vector3 m_ListenerDefaultLocalPosition;

	public ProcessionalMapCameraController()
		: base(allowScroll: true, allowZoom: true, clamp: true, rotate: false)
	{
	}

	public override void Tick()
	{
		CameraRig instance = CameraRig.Instance;
		if (!(instance == null) && !instance.FixCamera)
		{
			Follower.TryFollow();
			if (m_ShipMover != null && m_ShipMover.IsMoving)
			{
				instance.ScrollTo(m_ShipMover.Target.position);
			}
			instance.TickScroll();
			instance.TickShake();
		}
	}

	public override void OnEnable()
	{
		base.OnEnable();
		CameraRig.Instance.SavedPosition = null;
		CameraRig.Instance.CameraZoom.ZoomToImmediate(0f);
	}

	public void OnAreaBeginUnloading()
	{
		m_ShipMover = null;
		CameraRig.Instance.UnLockCamera();
		RestoreListenerPosition();
	}

	void IControllerStop.OnStop()
	{
		m_ShipMover = null;
		CameraRig.Instance.UnLockCamera();
		RestoreListenerPosition();
	}

	public void OnAreaDidLoad()
	{
		SetupCamera();
	}

	public void OnAdditiveAreaBeginDeactivated()
	{
		m_ShipMover = null;
		CameraRig.Instance.UnLockCamera();
		RestoreListenerPosition();
	}

	public void OnAdditiveAreaDidActivated()
	{
		SetupCamera();
	}

	private void SetupCamera()
	{
		if (Game.Instance.CurrentMode != GameModeType.ProcessionalMap)
		{
			return;
		}
		CameraRig instance = CameraRig.Instance;
		instance.SetAttachPoint(instance.CameraProcessionalGlobalMapAttachPoint);
		OverrideListenerPosition();
		m_ShipMover = Object.FindFirstObjectByType<ProcessionalMapShipMover>();
		if (m_ShipMover != null)
		{
			instance.ScrollToImmediately(m_ShipMover.Target.position);
			return;
		}
		IAbstractUnitEntity entity = Game.Instance.Player.MainCharacter.Entity;
		if (entity != null)
		{
			instance.ScrollToImmediately(entity.Position);
		}
	}

	private void OverrideListenerPosition()
	{
		BlueprintCameraSettings blueprintCameraSettings = Game.Instance.CurrentlyLoadedArea?.CameraSettings;
		if (!m_ListenerOverridden && blueprintCameraSettings != null)
		{
			Transform listenerUpdater = CameraRig.Instance.ListenerUpdater;
			m_ListenerDefaultLocalPosition = listenerUpdater.localPosition;
			listenerUpdater.GetComponent<ListenerZoom>().enabled = false;
			listenerUpdater.localPosition = blueprintCameraSettings.ListenerPosition;
			m_ListenerOverridden = true;
		}
	}

	private void RestoreListenerPosition()
	{
		if (m_ListenerOverridden)
		{
			m_ListenerOverridden = false;
			Transform listenerUpdater = CameraRig.Instance.ListenerUpdater;
			listenerUpdater.localPosition = m_ListenerDefaultLocalPosition;
			listenerUpdater.GetComponent<ListenerZoom>().enabled = true;
		}
	}
}
