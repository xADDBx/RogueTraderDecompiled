using System;
using Kingmaker.Blueprints.Root;
using Kingmaker.Utility.BuildModeUtils;
using Owlcat.Runtime.Core.Utility.Locator;
using UnityEngine;

namespace Kingmaker.Utility;

public class LowMemoryModeService : IService
{
	[Serializable]
	public class Settings
	{
		[Tooltip("Available system memory before an area load: below this value the area is loaded in low-memory mode (texture mip limit raised to maximum, character atlas bakes spread over frames). Above this value texture mip levels will return to normal quality.")]
		public int AreaPreloadLowMemoryThresholdMb = 3500;
	}

	public ServiceLifetimeType Lifetime => ServiceLifetimeType.Game;

	public bool IsActive { get; private set; }

	private static Settings ServiceSettings => BlueprintRoot.Instance.SettingsValues.LowMemoryModeServiceSettings.Active;

	public void UpdateBeforeAreaLoad()
	{
		if (!BuildModeUtility.EnableTextureQualityLoweringToReduceMemoryUsage || BlueprintRoot.Instance == null)
		{
			IsActive = false;
			return;
		}
		MemoryUsageHelper.MemoryStatsProvider stats = MemoryUsageHelper.Stats;
		IsActive = stats.SystemMemoryLeftMb < ServiceSettings.AreaPreloadLowMemoryThresholdMb;
		PFLog.System.Log($"Memory before area load {stats.SystemMemoryUsedMb} Mb/{stats.SystemMemoryLimitMb} Mb " + $"({stats.SystemMemoryLeftMb} Mb left), low-memory mode (TextureQualityLowering): {IsActive}");
	}

	public void Reset()
	{
		IsActive = false;
	}
}
