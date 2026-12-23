using Kingmaker.Settings.Difficulty;
using Kingmaker.Settings.Graphics;
using Kingmaker.Utility;
using Kingmaker.Visual.CharacterSystem;
using UnityEngine;

namespace Kingmaker.Settings;

[CreateAssetMenu(menuName = "Settings/Settings values")]
public class SettingsValues : ScriptableObject
{
	public SettingsDefaultValues SettingsDefaultValues;

	public DifficultyPresetsList DifficultiesPresets;

	public GraphicsPresetsList GraphicsPresetsList;

	public PlatformSettings<TexturesQualityController.Settings> TexturesQualityControllerSettings;

	public CharacterAtlasService.Settings CharacterAtlasServiceSettings;

	public PlatformSettings<LowMemoryModeService.Settings> LowMemoryModeServiceSettings;

	private void OnValidate()
	{
		SettingsDefaultValues.OnValidate();
	}
}
