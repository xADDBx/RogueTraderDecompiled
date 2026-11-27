using System.Collections.Generic;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
public class ProcessionalMapRevealAnimation : MonoBehaviour
{
	private static readonly int RevealId = Shader.PropertyToID("_Reveal");

	private static readonly int RevealCenterId = Shader.PropertyToID("_RevealCenter");

	[Tooltip("Seconds from the first speck to the full look.")]
	[SerializeField]
	[Min(0.01f)]
	private float m_Duration = 0.8f;

	[Tooltip("Seconds the look stays hidden before the circle starts to grow.")]
	[SerializeField]
	[Min(0f)]
	private float m_Delay;

	[Tooltip("World radius the circle reaches at the end. Has to cover every renderer of the look — whatever lies outside it pops in at the very end. Keep it equal on the visual and the name label.")]
	[SerializeField]
	[Min(0.01f)]
	private float m_Radius = 1.5f;

	[Tooltip("Progress over normalized time.")]
	[SerializeField]
	private AnimationCurve m_Curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	private const float MaxAppearWait = 10f;

	private static float _LatestFinishTime;

	private readonly List<Renderer> _renderers = new List<Renderer>();

	private MaterialPropertyBlock _block;

	private float _time;

	private bool _isPlaying;

	public static float RemainingAppearSeconds => Mathf.Clamp(_LatestFinishTime - Time.time, 0f, 10f);

	public float SecondsUntilGrowth
	{
		get
		{
			if (!_isPlaying)
			{
				return 0f;
			}
			return Mathf.Max(0f, 0f - _time);
		}
	}

	public void Play()
	{
		float num = m_Delay + ProcessionalMapRegionRevealAnimator.RemainingDrawSeconds;
		_time = 0f - num;
		_isPlaying = true;
		_LatestFinishTime = Mathf.Max(Mathf.Min(_LatestFinishTime, Time.time + 10f), Time.time + num + m_Duration);
		Apply(0f);
	}

	public void Stop()
	{
		if (_isPlaying)
		{
			_isPlaying = false;
			ClearBlocks();
		}
	}

	private void Update()
	{
		if (_isPlaying)
		{
			_time += Time.deltaTime;
			float num = Mathf.Clamp01(_time / m_Duration);
			if (num >= 1f)
			{
				Stop();
			}
			else
			{
				Apply(m_Curve.Evaluate(num));
			}
		}
	}

	private void OnDisable()
	{
		Stop();
	}

	private void Apply(float reveal)
	{
		if (_block == null)
		{
			_block = new MaterialPropertyBlock();
		}
		Vector3 position = base.transform.position;
		Vector4 value = new Vector4(position.x, position.y, position.z, m_Radius);
		GetComponentsInChildren(includeInactive: true, _renderers);
		foreach (Renderer renderer in _renderers)
		{
			renderer.GetPropertyBlock(_block);
			_block.SetFloat(RevealId, reveal);
			_block.SetVector(RevealCenterId, value);
			renderer.SetPropertyBlock(_block);
		}
		_renderers.Clear();
	}

	private void ClearBlocks()
	{
		GetComponentsInChildren(includeInactive: true, _renderers);
		foreach (Renderer renderer in _renderers)
		{
			if (renderer != null)
			{
				renderer.SetPropertyBlock(null);
			}
		}
		_renderers.Clear();
	}
}
