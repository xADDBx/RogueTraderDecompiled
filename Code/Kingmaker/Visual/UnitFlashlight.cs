using System;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.Visual.DayNightCycle;
using UnityEngine;

namespace Kingmaker.Visual;

[DisallowMultipleComponent]
public class UnitFlashlight : MonoBehaviour, IAreaActivationHandler, ISubscriber, IAreaLoadingStagesHandler
{
	[Serializable]
	public class UnitFlashlightConfig
	{
		public bool MainLightEnabled = true;

		public Color MainColor = new Color(1f, 0.91494745f, 67f / 85f, 1f);

		public float MainIntensity = 99f;

		public float MainRange = 14f;

		[Space]
		public bool PointLightEnabled = true;

		public Color PointColor = new Color(0.3529412f, 1f, 0.3372549f, 1f);

		public float PointIntensity = 20.36f;

		public float PointRange = 0.5101364f;
	}

	[Tooltip("Main flashlight cone. Left empty, the first spot light among the children is used")]
	[SerializeField]
	private Light _mainSpotlight;

	[Tooltip("Short range point light. Left empty, the first point light among the children is used")]
	[SerializeField]
	private Light _pointLight;

	public void ApplyFlashlightConfig(UnitFlashlightConfig config)
	{
		if (config == null)
		{
			return;
		}
		if (_mainSpotlight != null)
		{
			_mainSpotlight.enabled = config.MainLightEnabled;
			if (_mainSpotlight.enabled)
			{
				_mainSpotlight.color = config.MainColor;
				_mainSpotlight.intensity = config.MainIntensity;
				_mainSpotlight.range = config.MainRange;
			}
		}
		if (_pointLight != null)
		{
			_pointLight.enabled = config.PointLightEnabled;
			if (_pointLight.enabled)
			{
				_pointLight.color = config.PointColor;
				_pointLight.intensity = config.PointIntensity;
				_pointLight.range = config.PointRange;
			}
		}
	}

	public void OnAreaActivated()
	{
		if (Application.isPlaying)
		{
			ApplySceneOverride();
		}
	}

	public void OnAreaLoadingComplete()
	{
		if (Application.isPlaying)
		{
			ApplySceneOverride();
		}
	}

	public void OnAreaScenesLoaded()
	{
	}

	private void OnEnable()
	{
		if (Application.isPlaying)
		{
			EventBus.Subscribe(this);
			ApplySceneOverride();
		}
	}

	private void OnDisable()
	{
		if (Application.isPlaying)
		{
			EventBus.Unsubscribe(this);
		}
	}

	private void ApplySceneOverride()
	{
		ResolveLights();
		LightController.Active?.ApplyFlashlightConfig(this);
	}

	private void ResolveLights()
	{
		if (_mainSpotlight != null && _pointLight != null)
		{
			return;
		}
		Light[] componentsInChildren = GetComponentsInChildren<Light>(includeInactive: true);
		foreach (Light light in componentsInChildren)
		{
			if (_mainSpotlight == null && light.type == LightType.Spot)
			{
				_mainSpotlight = light;
			}
			else if (_pointLight == null && light.type == LightType.Point)
			{
				_pointLight = light;
			}
		}
	}
}
