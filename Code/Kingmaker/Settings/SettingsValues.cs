using Kingmaker.Settings.Difficulty;
using Kingmaker.Settings.Graphics;
using Kingmaker.Visual.CharacterSystem;
using UnityEngine;

namespace Kingmaker.Settings;

[CreateAssetMenu(menuName = "Settings/Settings values")]
public class SettingsValues : ScriptableObject
{
	public SettingsDefaultValues SettingsDefaultValues;

	public DifficultyPresetsList DifficultiesPresets;

	public GraphicsPresetsList GraphicsPresetsList;

	public TexturesQualityController.Settings TexturesQualityControllerSettings;

	public CharacterAtlasService.Settings CharacterAtlasServiceSettings;

	[Tooltip("Available system memory before an area load: below this value the area is loaded in low-memory mode (mip limit raised to maximum, character atlas bakes spread over frames).")]
	public int AreaPreloadLowMemoryThresholdMb = 3500;

	private void OnValidate()
	{
		SettingsDefaultValues.OnValidate();
	}
}
