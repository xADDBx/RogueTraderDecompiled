using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.View.Mechanics;
using Kingmaker.Visual.Particles;
using Owlcat.Runtime.Core.Updatables;
using UnityEngine;

namespace Kingmaker.Visual.CutsceneAura;

public class CutsceneAuraVisualController : UpdateableBehaviour
{
	private UnitPartCutsceneAuraVisual _part;

	private MechanicEntityView _view;

	private BlueprintCutsceneAuraVisual _config;

	private int _transitionId;

	private float _currentLevel;

	private float _fromLevel;

	private float _targetLevel;

	private float _transitionDuration;

	private float _transitionElapsed;

	private bool _isTransitioning;

	private float _configBlend = 1f;

	private float _configBlendSpeed;

	private CutsceneAuraFxInstance[] _instances = Array.Empty<CutsceneAuraFxInstance>();

	private bool[] _spawnFailed = Array.Empty<bool>();

	private readonly List<CutsceneAuraFxInstance> _fadingOut = new List<CutsceneAuraFxInstance>();

	public void Setup([NotNull] UnitPartCutsceneAuraVisual part)
	{
		_part = part;
		_view = GetComponent<MechanicEntityView>();
		SwitchConfig(part.Config, fadeOut: false);
		_transitionId = part.TransitionId;
		_currentLevel = part.Level;
		_targetLevel = part.Level;
		_isTransitioning = false;
		UpdateInstances();
	}

	public void Teardown()
	{
		ReleaseAll();
		_part = null;
		_config = null;
	}

	public override void DoUpdate()
	{
		if (_part != null)
		{
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			if (_part.Config != _config)
			{
				SwitchConfig(_part.Config, fadeOut: true);
			}
			if (_part.TransitionId != _transitionId)
			{
				StartTransition();
			}
			AdvanceTransition(unscaledDeltaTime);
			AdvanceConfigBlend(unscaledDeltaTime);
			UpdateInstances();
			UpdateFadingOut(unscaledDeltaTime);
		}
	}

	private void OnDestroy()
	{
		ReleaseAll();
	}

	private void SwitchConfig([CanBeNull] BlueprintCutsceneAuraVisual config, bool fadeOut)
	{
		float duration = _part.Duration;
		bool flag = fadeOut && duration > 0f;
		bool flag2 = false;
		CutsceneAuraFxInstance[] instances = _instances;
		foreach (CutsceneAuraFxInstance cutsceneAuraFxInstance in instances)
		{
			if (IsAlive(cutsceneAuraFxInstance))
			{
				if (flag)
				{
					cutsceneAuraFxInstance.FadeOutSpeed = 1f / duration;
					_fadingOut.Add(cutsceneAuraFxInstance);
					flag2 = true;
				}
				else
				{
					cutsceneAuraFxInstance.Release();
				}
			}
		}
		_config = config;
		int num = (config?.Layers?.Length).GetValueOrDefault() * 5;
		_instances = new CutsceneAuraFxInstance[num];
		_spawnFailed = new bool[num];
		_configBlend = ((!flag2) ? 1 : 0);
		_configBlendSpeed = (flag2 ? (1f / duration) : 0f);
	}

	private void StartTransition()
	{
		_transitionId = _part.TransitionId;
		_fromLevel = _currentLevel;
		_targetLevel = _part.Level;
		_transitionDuration = _part.Duration;
		_transitionElapsed = 0f;
		_isTransitioning = true;
	}

	private void AdvanceTransition(float deltaTime)
	{
		if (_isTransitioning)
		{
			_transitionElapsed += deltaTime;
			float num = ((_transitionDuration > 0f) ? Mathf.Clamp01(_transitionElapsed / _transitionDuration) : 1f);
			_currentLevel = Mathf.Lerp(_fromLevel, _targetLevel, num);
			if (num >= 1f)
			{
				_currentLevel = _targetLevel;
				_isTransitioning = false;
			}
		}
	}

	private void AdvanceConfigBlend(float deltaTime)
	{
		if (_configBlend < 1f)
		{
			_configBlend = Mathf.Clamp01(_configBlend + deltaTime * _configBlendSpeed);
		}
	}

	private void UpdateInstances()
	{
		BlueprintCutsceneAuraVisual.Layer[] array = _config?.Layers;
		if (array == null)
		{
			return;
		}
		for (int i = 0; i < array.Length; i++)
		{
			BlueprintCutsceneAuraVisual.Layer layer = array[i];
			if (layer == null)
			{
				continue;
			}
			int num = i * 5;
			if (_config.Mode == BlueprintCutsceneAuraVisual.AuraVisualMode.Scale)
			{
				int num2 = Mathf.FloorToInt(_currentLevel);
				int level = Mathf.Min(num2 + 1, 4);
				float scale = Mathf.Lerp(BlueprintCutsceneAuraVisual.GetLevelScale(layer, num2), BlueprintCutsceneAuraVisual.GetLevelScale(layer, level), _currentLevel - (float)num2);
				UpdateSlot(num, layer.Prefab, Mathf.Clamp01(_currentLevel), scale);
			}
			else
			{
				for (int j = 1; j <= 4; j++)
				{
					float weight = Mathf.Max(0f, 1f - Mathf.Abs(_currentLevel - (float)j));
					UpdateSlot(num + j, BlueprintCutsceneAuraVisual.GetLevelPrefab(layer, j), weight, BlueprintCutsceneAuraVisual.GetLevelScale(layer, j));
				}
			}
		}
	}

	private void UpdateSlot(int slot, [CanBeNull] PrefabLink prefab, float weight, float scale)
	{
		CutsceneAuraFxInstance cutsceneAuraFxInstance = _instances[slot];
		if (!IsAlive(cutsceneAuraFxInstance))
		{
			cutsceneAuraFxInstance = null;
		}
		float opacity = weight * _configBlend;
		if (cutsceneAuraFxInstance == null && weight > 0f && !_spawnFailed[slot])
		{
			cutsceneAuraFxInstance = Spawn(prefab, opacity);
			_spawnFailed[slot] = cutsceneAuraFxInstance == null;
		}
		if (cutsceneAuraFxInstance == null)
		{
			_instances[slot] = null;
		}
		else if (weight <= 0f && !_isTransitioning)
		{
			cutsceneAuraFxInstance.Release();
			_instances[slot] = null;
		}
		else
		{
			cutsceneAuraFxInstance.Opacity = opacity;
			cutsceneAuraFxInstance.SetScale(scale);
			_instances[slot] = cutsceneAuraFxInstance;
		}
	}

	[CanBeNull]
	private CutsceneAuraFxInstance Spawn([CanBeNull] PrefabLink prefabLink, float opacity)
	{
		if (_view == null || prefabLink == null || !prefabLink.Exists())
		{
			return null;
		}
		GameObject gameObject = FxHelper.SpawnFxOnEntity(prefabLink.Load(), _view);
		if (!(gameObject != null))
		{
			return null;
		}
		return CutsceneAuraFxInstance.Attach(gameObject, _config.SuppressOneShotParticles, opacity);
	}

	private void UpdateFadingOut(float deltaTime)
	{
		for (int num = _fadingOut.Count - 1; num >= 0; num--)
		{
			CutsceneAuraFxInstance cutsceneAuraFxInstance = _fadingOut[num];
			if (IsAlive(cutsceneAuraFxInstance))
			{
				cutsceneAuraFxInstance.Opacity -= deltaTime * cutsceneAuraFxInstance.FadeOutSpeed;
				if (cutsceneAuraFxInstance.Opacity > 0f)
				{
					continue;
				}
				cutsceneAuraFxInstance.Release();
			}
			_fadingOut.RemoveAt(num);
		}
	}

	private void ReleaseAll()
	{
		CutsceneAuraFxInstance[] instances = _instances;
		foreach (CutsceneAuraFxInstance cutsceneAuraFxInstance in instances)
		{
			if (IsAlive(cutsceneAuraFxInstance))
			{
				cutsceneAuraFxInstance.Release();
			}
		}
		foreach (CutsceneAuraFxInstance item in _fadingOut)
		{
			if (IsAlive(item))
			{
				item.Release();
			}
		}
		Array.Clear(_instances, 0, _instances.Length);
		_fadingOut.Clear();
	}

	private static bool IsAlive([CanBeNull] CutsceneAuraFxInstance instance)
	{
		if (instance != null)
		{
			return instance.IsAlive;
		}
		return false;
	}
}
