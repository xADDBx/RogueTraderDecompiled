using System;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ResourceLinks;
using UnityEngine;

namespace Kingmaker.Visual.CutsceneAura;

[TypeId("886efb743723041449f26abc791e1963")]
public class BlueprintCutsceneAuraVisual : BlueprintScriptableObject
{
	public enum AuraVisualMode
	{
		Scale,
		Crossfade
	}

	[Serializable]
	public class Layer
	{
		[Tooltip("Scale mode: the FX of the layer. Crossfade mode: fallback for levels without their own prefab.")]
		public PrefabLink Prefab;

		[Tooltip("Exactly 5 entries, index = level 0..4. Level 0 is the hidden state.")]
		public Level[] Levels = Array.Empty<Level>();
	}

	[Serializable]
	public class Level
	{
		[Tooltip("Crossfade mode only: FX of this level. Empty = layer Prefab.")]
		public PrefabLink Prefab;

		[Tooltip("Scale multiplier of the FX at this level.")]
		public float Scale = 1f;
	}

	[Serializable]
	public class Reference : BlueprintReference<BlueprintCutsceneAuraVisual>
	{
	}

	public const int MaxLevel = 4;

	public const int LevelsCount = 5;

	[Tooltip("Scale: one FX per layer, scaled and faded by level (level 0 = hidden). Crossfade: one FX per level of each layer, neighbouring levels crossfade.")]
	public AuraVisualMode Mode;

	[Tooltip("Stops and clears non-looping particle systems (bursts) of every spawned FX, so they never show.")]
	public bool SuppressOneShotParticles = true;

	[Tooltip("Transition time in seconds used when the action does not override it.")]
	public float DefaultDuration = 2f;

	[Tooltip("Independent FX layers. Each layer lists its levels 0..4 (index = level).")]
	public Layer[] Layers = Array.Empty<Layer>();

	[CanBeNull]
	public static Level GetLevel([NotNull] Layer layer, int level)
	{
		if (layer.Levels == null || level < 0 || level >= layer.Levels.Length)
		{
			return null;
		}
		return layer.Levels[level];
	}

	[CanBeNull]
	public static PrefabLink GetLevelPrefab([NotNull] Layer layer, int level)
	{
		PrefabLink prefabLink = GetLevel(layer, level)?.Prefab;
		if (!(prefabLink != null) || !prefabLink.Exists())
		{
			return layer.Prefab;
		}
		return prefabLink;
	}

	public static float GetLevelScale([NotNull] Layer layer, int level)
	{
		return GetLevel(layer, level)?.Scale ?? 1f;
	}
}
