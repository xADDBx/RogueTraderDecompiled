using System;
using System.Collections.Generic;
using Core.Cheats;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Utility;
using Kingmaker.Utility.BuildModeUtils;
using Owlcat.Runtime.Core.Logging;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.Core.Utility.Locator;
using UnityEngine;

namespace Kingmaker.Settings.Graphics;

public class TexturesQualityController : MonoSingleton<TexturesQualityController>
{
	[Serializable]
	public class Settings
	{
		[Tooltip("MipMap groups from Project Quality Settings Mipmap Limit Groups to use in automatic mip limit control. Groups will be processed in the order of the list.")]
		public List<string> MipMapGroups;

		[Tooltip("Maximum mip limit bias for each group.")]
		[Range(1f, 8f)]
		public int MaxMipmapLimit = 2;

		[Tooltip("If available system memory is lower than this value, mip limit bias will be increased (no higher than MaxMipmapLimit).")]
		public int MipLimitIncreaseThresholdMb = 500;

		[Tooltip("If available system memory is higher than this value, mip limit bias will be decreased (no lower than 0).")]
		public int MipLimitDecreaseThresholdMb = 1500;

		[Tooltip("Minimum time to wait to increase mip level after the last mip level change.")]
		public float MipLimitIncreaseTimeout = 1f;

		[Tooltip("Minimum time to wait to decrease mip level after the last mip level change.")]
		public float MipLimitDecreaseTimeout = 1f;
	}

	public class TexturesMipmapLevelController
	{
		private int m_CurrentMipmapLimit;

		private int m_LastChangedGroup = -1;

		private float m_LastChangeTime = -1f;

		private static int MaxMipmapLimit => ControllerSettings.MaxMipmapLimit;

		private static IReadOnlyList<string> MipmapLimitGroups => ControllerSettings.MipMapGroups;

		public bool CanIncreaseMipLimit
		{
			get
			{
				if (!IsAtMaxMipLimit)
				{
					return !IsWaitingForTimeout(ControllerSettings.MipLimitIncreaseTimeout);
				}
				return false;
			}
		}

		private bool IsAtMaxMipLimit
		{
			get
			{
				if (m_LastChangedGroup >= MipmapLimitGroups.Count - 1)
				{
					return m_CurrentMipmapLimit >= MaxMipmapLimit;
				}
				return false;
			}
		}

		public bool CanDecreaseMipLimit
		{
			get
			{
				if (m_CurrentMipmapLimit > 0)
				{
					return !IsWaitingForTimeout(ControllerSettings.MipLimitDecreaseTimeout);
				}
				return false;
			}
		}

		public bool HasMipLimit => m_CurrentMipmapLimit > 0;

		private bool IsWaitingForTimeout(float timeout)
		{
			if (m_LastChangeTime >= 0f)
			{
				return Time.realtimeSinceStartup < m_LastChangeTime + timeout;
			}
			return false;
		}

		public void IncreaseMipLimitToMax()
		{
			while (!IsAtMaxMipLimit)
			{
				IncreaseMipLimit();
			}
		}

		public void DecreaseMipLimitToZero()
		{
			while (HasMipLimit)
			{
				DecreaseMipLimit();
			}
		}

		public void IncreaseMipLimit()
		{
			if (IsAtMaxMipLimit)
			{
				Logger.Warning($"Can't increase mipmap limit, permitted maximum of {MaxMipmapLimit} reached");
				return;
			}
			if (m_LastChangedGroup < 0 || m_LastChangedGroup == MipmapLimitGroups.Count - 1)
			{
				m_CurrentMipmapLimit++;
			}
			m_LastChangedGroup = (m_LastChangedGroup + 1) % MipmapLimitGroups.Count;
			SetMipLimitBiasForGroup(MipmapLimitGroups[m_LastChangedGroup], m_CurrentMipmapLimit);
			m_LastChangeTime = Time.realtimeSinceStartup;
		}

		public void DecreaseMipLimit()
		{
			if (m_CurrentMipmapLimit == 0)
			{
				Logger.Warning("Can't decrease mipmap limit, already at 0");
				return;
			}
			SetMipLimitBiasForGroup(MipmapLimitGroups[m_LastChangedGroup], m_CurrentMipmapLimit - 1);
			if (m_LastChangedGroup == 0)
			{
				m_CurrentMipmapLimit--;
			}
			m_LastChangedGroup = (m_LastChangedGroup + MipmapLimitGroups.Count - 1) % MipmapLimitGroups.Count;
			m_LastChangeTime = Time.realtimeSinceStartup;
		}

		[Cheat(Name = "set_mipmap_level", Description = "Sets the texture mipmap limit level, optionally for a named texture group.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Graphics")]
		public static void CheatSetMipMapLevel(int level, [CanBeNull] string groupName = null)
		{
			if (groupName != null && TextureMipmapLimitGroups.HasGroup(groupName))
			{
				SetMipLimitBiasForGroup(groupName, level);
			}
			else
			{
				QualitySettings.globalTextureMipmapLimit = level;
			}
		}

		private static void SetMipLimitBiasForGroup(string groupName, int mipmapLevel)
		{
			if (string.IsNullOrEmpty(groupName) || !TextureMipmapLimitGroups.HasGroup(groupName))
			{
				Logger.Warning("Failed to set mipmap level for group \"" + (groupName ?? "<null>") + "\"");
				return;
			}
			TextureMipmapLimitSettings textureMipmapLimitSettings = QualitySettings.GetTextureMipmapLimitSettings(groupName);
			textureMipmapLimitSettings.limitBiasMode = TextureMipmapLimitBiasMode.OverrideGlobalLimit;
			textureMipmapLimitSettings.limitBias = mipmapLevel;
			QualitySettings.SetTextureMipmapLimitSettings(groupName, textureMipmapLimitSettings);
			Logger.Log($"Set mipmap level for group \"{groupName}\" to {mipmapLevel}");
		}
	}

	private static readonly LogChannel Logger = LogChannelFactory.GetOrCreate("TexturesQualityController");

	private readonly TexturesMipmapLevelController m_TexturesMipmapLevelController = new TexturesMipmapLevelController();

	private static Settings ControllerSettings => BlueprintRoot.Instance.SettingsValues.TexturesQualityControllerSettings;

	public static bool CanRestoreMipLimitAfterAreaLoad
	{
		get
		{
			if (BuildModeUtility.EnableTextureQualityLoweringToReduceMemoryUsage && BlueprintRoot.Instance != null && MonoSingleton<TexturesQualityController>.Instance.m_TexturesMipmapLevelController.HasMipLimit)
			{
				return ShouldDecreaseMipLimit(MemoryUsageHelper.Stats.SystemMemoryLeftMb);
			}
			return false;
		}
	}

	private static bool ShouldIncreaseMipLimit(int memoryLeftMb)
	{
		return memoryLeftMb < ControllerSettings.MipLimitIncreaseThresholdMb;
	}

	private static bool ShouldDecreaseMipLimit(int memoryLeftMb)
	{
		return memoryLeftMb > ControllerSettings.MipLimitDecreaseThresholdMb;
	}

	public static void CreateInstance()
	{
		_ = MonoSingleton<TexturesQualityController>.Instance;
	}

	public static void ApplyMipLimitBeforeAreaLoad()
	{
		if (BuildModeUtility.EnableTextureQualityLoweringToReduceMemoryUsage && BlueprintRoot.Instance != null)
		{
			TexturesMipmapLevelController texturesMipmapLevelController = MonoSingleton<TexturesQualityController>.Instance.m_TexturesMipmapLevelController;
			if (Services.GetInstance<LowMemoryModeService>().IsActive)
			{
				Logger.Log($"Low memory before area load, raise mipmap limit to its maximum {ControllerSettings.MaxMipmapLimit}");
				texturesMipmapLevelController.IncreaseMipLimitToMax();
			}
			else if (texturesMipmapLevelController.HasMipLimit)
			{
				Logger.Log("Enough memory before area load, reset mipmap limit to 0");
				texturesMipmapLevelController.DecreaseMipLimitToZero();
			}
		}
	}

	public static void RestoreMipLimitStepAfterAreaLoad()
	{
		MemoryUsageHelper.MemoryStatsProvider stats = MemoryUsageHelper.Stats;
		Logger.Log($"Memory after area load {stats.SystemMemoryUsedMb} Mb/{stats.SystemMemoryLimitMb} Mb " + $"({stats.SystemMemoryLeftMb} Mb left), decrease mipmap limit");
		MonoSingleton<TexturesQualityController>.Instance.m_TexturesMipmapLevelController.DecreaseMipLimit();
	}

	public void Update()
	{
		if (BuildModeUtility.EnableTextureQualityLoweringToReduceMemoryUsage && BlueprintRoot.Instance != null && !LoadingProcess.Instance.IsLoadingInProcess)
		{
			MemoryUsageHelper.MemoryStatsProvider stats = MemoryUsageHelper.Stats;
			int systemMemoryLeftMb = stats.SystemMemoryLeftMb;
			if (ShouldIncreaseMipLimit(systemMemoryLeftMb) && m_TexturesMipmapLevelController.CanIncreaseMipLimit)
			{
				Logger.Log($"Memory usage increased to {stats.SystemMemoryUsedMb} Mb/{stats.SystemMemoryLimitMb} Mb " + $"({systemMemoryLeftMb} Mb left), increase mipmap limit");
				m_TexturesMipmapLevelController.IncreaseMipLimit();
			}
			else if (ShouldDecreaseMipLimit(systemMemoryLeftMb) && m_TexturesMipmapLevelController.CanDecreaseMipLimit)
			{
				Logger.Log($"Memory usage dropped to {stats.SystemMemoryUsedMb} Mb/{stats.SystemMemoryLimitMb} Mb " + $"({systemMemoryLeftMb} Mb left), decrease mipmap limit");
				m_TexturesMipmapLevelController.DecreaseMipLimit();
			}
		}
	}

	[Cheat(Name = "enable_texture_quality_lowering_to_reduce_memory_usage", Description = "Enables automatic texture-quality lowering to reduce memory usage.", Category = "Graphics")]
	public static void EnableTextureQualityLoweringToReduceMemoryUsage()
	{
		CreateInstance();
		BuildModeUtility.Data.EnableTextureQualityLoweringToReduceMemoryUsage = true;
	}

	[Cheat(Name = "disable_texture_quality_lowering_to_reduce_memory_usage", Description = "Disables automatic texture-quality lowering (restores full mip levels).", Category = "Graphics")]
	public static void DisableTextureQualityLoweringToReduceMemoryUsage()
	{
		BuildModeUtility.Data.EnableTextureQualityLoweringToReduceMemoryUsage = false;
		MonoSingleton<TexturesQualityController>.Instance.m_TexturesMipmapLevelController.DecreaseMipLimitToZero();
	}
}
