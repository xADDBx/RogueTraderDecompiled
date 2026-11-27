using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Visual.Particles;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.Visual.CutsceneAura;

public sealed class CutsceneAuraFxInstance : MonoBehaviour, FxFadeOut.IOpacitySource
{
	private readonly List<Transform> _scaleTargets = new List<Transform>();

	private readonly List<Vector3> _baseScales = new List<Vector3>();

	private readonly List<ParticleSystem> _mutedParticles = new List<ParticleSystem>();

	private FxFadeOut _fadeOut;

	private float _scale = 1f;

	private bool _isReleased;

	public float Opacity { get; set; }

	public float FadeOutSpeed { get; set; }

	public bool IsAlive => !_isReleased;

	[NotNull]
	public static CutsceneAuraFxInstance Attach([NotNull] GameObject fx, bool suppressOneShotParticles, float opacity)
	{
		CutsceneAuraFxInstance cutsceneAuraFxInstance = fx.AddComponent<CutsceneAuraFxInstance>();
		cutsceneAuraFxInstance.hideFlags |= HideFlags.DontSave;
		cutsceneAuraFxInstance.Opacity = opacity;
		cutsceneAuraFxInstance.CollectScaleTargets(fx.transform);
		if (suppressOneShotParticles)
		{
			cutsceneAuraFxInstance.MuteOneShotParticles(fx);
		}
		if (!fx.TryGetComponent<FxFadeOut>(out cutsceneAuraFxInstance._fadeOut))
		{
			cutsceneAuraFxInstance._fadeOut = fx.AddComponent<FxFadeOut>();
			cutsceneAuraFxInstance._fadeOut.hideFlags |= HideFlags.DontSave;
		}
		cutsceneAuraFxInstance._fadeOut.AddOpacitySource(cutsceneAuraFxInstance);
		if (cutsceneAuraFxInstance._fadeOut.isActiveAndEnabled)
		{
			cutsceneAuraFxInstance._fadeOut.DoUpdate();
		}
		return cutsceneAuraFxInstance;
	}

	public float GetOpacity()
	{
		return Opacity;
	}

	public void SetScale(float scale)
	{
		if (Mathf.Approximately(scale, _scale))
		{
			return;
		}
		_scale = scale;
		for (int i = 0; i < _scaleTargets.Count; i++)
		{
			Transform transform = _scaleTargets[i];
			if (transform != null)
			{
				transform.localScale = _baseScales[i] * scale;
			}
		}
	}

	public void Release()
	{
		if (!_isReleased)
		{
			GameObject obj = base.gameObject;
			if (!obj.activeInHierarchy)
			{
				Restore();
			}
			FxHelper.Destroy(obj, immediate: true);
			_isReleased = true;
		}
	}

	private void OnDisable()
	{
		Restore();
	}

	private void Restore()
	{
		if (_isReleased)
		{
			return;
		}
		_isReleased = true;
		if (_fadeOut != null)
		{
			_fadeOut.RemoveOpacitySource(this);
		}
		for (int i = 0; i < _scaleTargets.Count; i++)
		{
			Transform transform = _scaleTargets[i];
			if (transform != null)
			{
				transform.localScale = _baseScales[i];
			}
		}
		foreach (ParticleSystem mutedParticle in _mutedParticles)
		{
			if (mutedParticle != null)
			{
				ParticleSystem.EmissionModule emission = mutedParticle.emission;
				emission.enabled = true;
			}
		}
		_scaleTargets.Clear();
		_baseScales.Clear();
		_mutedParticles.Clear();
		Object.Destroy(this);
	}

	private void CollectScaleTargets(Transform root)
	{
		if (root.TryGetComponent<SnapToLocator>(out var component) && !component.DontScale && !component.DontUpdate)
		{
			for (int i = 0; i < root.childCount; i++)
			{
				CollectScaleTargets(root.GetChild(i));
			}
		}
		else
		{
			_scaleTargets.Add(root);
			_baseScales.Add(root.localScale);
		}
	}

	private void MuteOneShotParticles(GameObject fx)
	{
		List<ParticleSystem> value;
		using (CollectionPool<List<ParticleSystem>, ParticleSystem>.Get(out value))
		{
			HashSet<ParticleSystem> value2;
			using (CollectionPool<HashSet<ParticleSystem>, ParticleSystem>.Get(out value2))
			{
				fx.GetComponentsInChildren(includeInactive: true, value);
				foreach (ParticleSystem item in value)
				{
					ParticleSystem.SubEmittersModule subEmitters = item.subEmitters;
					for (int i = 0; i < subEmitters.subEmittersCount; i++)
					{
						ParticleSystem subEmitterSystem = subEmitters.GetSubEmitterSystem(i);
						if (subEmitterSystem != null)
						{
							value2.Add(subEmitterSystem);
						}
					}
				}
				foreach (ParticleSystem item2 in value)
				{
					ParticleSystem.MainModule main = item2.main;
					if (!main.loop && main.ringBufferMode == ParticleSystemRingBufferMode.Disabled && !value2.Contains(item2))
					{
						ParticleSystem.EmissionModule emission = item2.emission;
						if (emission.enabled)
						{
							emission.enabled = false;
							_mutedParticles.Add(item2);
						}
						item2.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
					}
				}
			}
		}
	}
}
