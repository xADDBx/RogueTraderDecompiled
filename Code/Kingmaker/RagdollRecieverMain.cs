using System.Collections;
using Kingmaker.Sound;
using Kingmaker.Sound.Base;
using Kingmaker.View;
using Kingmaker.Visual.HitSystem;
using UnityEngine;

namespace Kingmaker;

public class RagdollRecieverMain : MonoBehaviour
{
	private const string SoundString = "BodyfallsRagDoll_Play";

	public float TimerWait = 0.5f;

	public float TimerWaitStart = 0.05f;

	public float Impulse01 = 1.5f;

	public float Impulse02 = 5f;

	public UnitEntityView _UnitEntityView;

	private Coroutine m_CurrentDelayedStop;

	private bool m_FirstLaunch = true;

	private AkSwitchReference m_TestAkRef;

	private AkSwitchReference m_TestAkRef02;

	private void Awake()
	{
		FindRagdollSender();
	}

	public void FindRagdollSender()
	{
		RagdollSender[] componentsInChildren = GetComponentsInChildren<RagdollSender>();
		RagdollSender[] array = componentsInChildren;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Receiver = this;
		}
		_UnitEntityView = GetComponentInParent<UnitEntityView>();
		if (componentsInChildren.Length == 0 && _UnitEntityView != null)
		{
			PFLog.TechArt.Error("No Ragdoll sender scripts! Rebake prefab:" + _UnitEntityView.name);
		}
	}

	public void Send(string eventName, float value, SurfaceType? surface)
	{
		if (m_FirstLaunch)
		{
			m_FirstLaunch = false;
			m_CurrentDelayedStop = StartCoroutine(DelayedStop(TimerWaitStart));
		}
		if (!(value <= Impulse01) && m_CurrentDelayedStop == null && _UnitEntityView.EntityData.Health.LastHandledDamage != null)
		{
			if (_UnitEntityView != null)
			{
				m_TestAkRef = _UnitEntityView.Blueprint.VisualSettings.BodySizeSoundSwitch;
				m_TestAkRef02 = _UnitEntityView.Blueprint.VisualSettings.BodyTypeSoundSwitch;
				m_TestAkRef.Set(base.gameObject);
				m_TestAkRef02.Set(base.gameObject);
			}
			if (surface.HasValue)
			{
				AkSoundEngine.SetSwitch("Terrain", surface.ToString(), base.gameObject);
			}
			SoundEventsManager.PostEvent("BodyfallsRagDoll_Play", base.gameObject);
			m_CurrentDelayedStop = StartCoroutine(DelayedStop(TimerWait));
		}
	}

	private IEnumerator DelayedStop(float delay)
	{
		yield return new WaitForSeconds(delay);
		m_CurrentDelayedStop = null;
	}
}
