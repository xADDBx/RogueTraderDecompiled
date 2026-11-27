using Kingmaker.Blueprints.Root;
using Kingmaker.Utility.BuildModeUtils;
using Owlcat.Runtime.Core.Utility.Locator;

namespace Kingmaker.Utility;

public class LowMemoryModeService : IService
{
	public ServiceLifetimeType Lifetime => ServiceLifetimeType.Game;

	public bool IsActive { get; private set; }

	public void UpdateBeforeAreaLoad()
	{
		if (!BuildModeUtility.EnableTextureQualityLoweringToReduceMemoryUsage || BlueprintRoot.Instance == null)
		{
			IsActive = false;
			return;
		}
		MemoryUsageHelper.MemoryStatsProvider stats = MemoryUsageHelper.Stats;
		IsActive = stats.SystemMemoryLeftMb < BlueprintRoot.Instance.SettingsValues.AreaPreloadLowMemoryThresholdMb;
		PFLog.System.Log($"Memory before area load {stats.SystemMemoryUsedMb} Mb/{stats.SystemMemoryLimitMb} Mb " + $"({stats.SystemMemoryLeftMb} Mb left), low-memory mode: {IsActive}");
	}

	public void Reset()
	{
		IsActive = false;
	}
}
