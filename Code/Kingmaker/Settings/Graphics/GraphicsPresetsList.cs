using System;
using System.Collections.Generic;
using Owlcat.Runtime.Core.Utility.EditorAttributes;
using UnityEngine;

namespace Kingmaker.Settings.Graphics;

[CreateAssetMenu(menuName = "Settings/Graphics presets list")]
public class GraphicsPresetsList : ScriptableObject
{
	[Serializable]
	public struct UserControlledValues
	{
		public bool VSyncMode;

		public bool FrameRateLimitEnabled;

		public bool FrameRateLimit;

		public bool ShadowsQuality;

		public bool TexturesQuality;

		public bool DepthOfField;

		public bool Bloom;

		public bool ReflectionProbes;

		public bool ShadowsUpdateFrequency;

		public bool SSAOQuality;

		public bool SSRQuality;

		public bool AntialiasingMode;

		public bool AntialiasingQuality;

		public bool FootprintsMode;

		public bool UpscalerMode;

		public bool FsrMode;

		public bool FsrSharpness;

		public bool VolumetricLightingQuality;

		public bool ParticleSystemsLightingEnabled;

		public bool ParticleSystemsShadowsEnabled;

		public bool FilmGrainEnabled;

		public bool UIFrequentTimerInterval;

		public bool UIInfrequentTimerInterval;

		public bool CrowdQuality;
	}

	[SerializeField]
	private GraphicsPresetAsset[] m_GraphicsPresets;

	[SerializeField]
	private GraphicsPresetAsset m_ConsoleGraphicsPreset;

	[SerializeField]
	private GraphicsPresetAsset m_SteamDeckGraphicsPreset;

	[SerializeField]
	private GraphicsPresetAsset m_Switch2HandheldGraphicsPreset;

	[SerializeField]
	private GraphicsPresetAsset m_Switch2DockedGraphicsPreset;

	[SerializeField]
	[InfoBox("If you change the 'Console User Controlled Values' value, then change the 'Settings Platform' value in the corresponding UISetting in 'Assets/Mechanics/Blueprints/Root/Settings/Settings/GraphicsSettings'")]
	private UserControlledValues m_ConsoleUserControlledValues;

	[SerializeField]
	[InfoBox("If you change the 'Switch2 User Controlled Values' value, then change the 'Settings Platform' value in the corresponding UISetting in 'Assets/Mechanics/Blueprints/Root/Settings/Settings/GraphicsSettings'")]
	private UserControlledValues m_Switch2UserControlledValues;

	public IReadOnlyList<GraphicsPresetAsset> GraphicsPresets => m_GraphicsPresets;

	public GraphicsPresetAsset ConsoleGraphicsPreset => m_ConsoleGraphicsPreset;

	public GraphicsPresetAsset SteamDeckGraphicsPreset => m_SteamDeckGraphicsPreset;

	public GraphicsPresetAsset Switch2HandheldGraphicsPreset => m_Switch2HandheldGraphicsPreset;

	public GraphicsPresetAsset Switch2DockedGraphicsPreset => m_Switch2DockedGraphicsPreset;

	public UserControlledValues ConsoleUserControlledValues => m_ConsoleUserControlledValues;

	public UserControlledValues Switch2UserControlledValues => m_Switch2UserControlledValues;
}
