using System.Reflection;
using Kingmaker.Controllers;
using Kingmaker.View;
using Kingmaker.View.Mechanics.Entities;
using Owlcat.Runtime.Visual.FogOfWar;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
public class ProcessionalMapFogPrototype : MonoBehaviour
{
	private static readonly FieldInfo _FogColorField = typeof(FogOfWarSettings).GetField("m_Color", BindingFlags.Instance | BindingFlags.NonPublic);

	[Tooltip("The scene's FogOfWarArea. Its mask is what the Lit shader samples.")]
	public FogOfWarArea Area;

	[Header("Fog colour")]
	[Tooltip("Tint the fog while this map is active instead of using the project-wide black. The original value is restored when the map is left, so tactical maps are unaffected.")]
	public bool OverrideFogColor;

	[Tooltip("RGB is the colour unexplored ground is tinted with. ALPHA IS NOT OPACITY: it is how much already-explored ground stays lit (FogOfWar.hlsl does max(revealedNow, exploredBefore * alpha)). 0 re-darkens everything behind the ship, 1 keeps it fully lit. The project default is 0.5.")]
	public Color FogColor = new Color(0.72f, 0.64f, 0.48f, 0.5f);

	private FogOfWarSettings _settings;

	private Color _originalFogColor;

	private bool _fogColorCaptured;

	private void OnDisable()
	{
		FogOfWarRevealer.All.Clear();
		RestoreFogColor();
	}

	private void ApplyFogColor()
	{
		FogOfWarSettings instance = FogOfWarSettings.Instance;
		if (!(instance == null) && !(_FogColorField == null))
		{
			if (!_fogColorCaptured)
			{
				_settings = instance;
				_originalFogColor = instance.Color;
				_fogColorCaptured = true;
			}
			Color color = (OverrideFogColor ? FogColor : _originalFogColor);
			if (instance.Color != color)
			{
				_FogColorField.SetValue(instance, color);
			}
		}
	}

	private void RestoreFogColor()
	{
		if (_fogColorCaptured && !(_settings == null) && !(_FogColorField == null))
		{
			_FogColorField.SetValue(_settings, _originalFogColor);
			_fogColorCaptured = false;
		}
	}

	private void Update()
	{
		if (Area != null && (object)FogOfWarArea.Active != Area)
		{
			FogOfWarArea.Active = Area;
		}
		ApplyFogColor();
		FogOfWarRevealer.All.Clear();
		FogOfWarRevealerSettings[] array = Object.FindObjectsByType<FogOfWarRevealerSettings>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
		foreach (FogOfWarRevealerSettings fogOfWarRevealerSettings in array)
		{
			if (!(fogOfWarRevealerSettings == null) && fogOfWarRevealerSettings.enabled && !fogOfWarRevealerSettings.TryGetComponent<AbstractUnitEntityView>(out var _))
			{
				((IUpdatable)fogOfWarRevealerSettings).Tick(0f);
				FogOfWarRevealer.All.Add(fogOfWarRevealerSettings.Revealer);
			}
		}
	}
}
