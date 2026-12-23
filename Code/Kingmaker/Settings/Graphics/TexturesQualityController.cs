using System;
using System.Collections.Generic;
using Core.Cheats;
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

		[Tooltip("Lowest texture quality the controller may reach, as an absolute mip limit (global mip limit set by the texture quality setting + group offset). Groups are not lowered when the texture quality setting is already at or below it.")]
		[Range(1f, 8f)]
		public int MaxMipmapLimit = 2;

		[Tooltip("If available system memory is lower than this value, mip limit bias will be increased (no higher than MaxMipmapLimit in total).")]
		public int MipLimitIncreaseThresholdMb = 500;

		[Tooltip("If available system memory is higher than this value, mip limit bias will be decreased (no lower than global mip limit).")]
		public int MipLimitDecreaseThresholdMb = 1500;

		[Tooltip("Minimum time to wait to increase mip level after the last mip level change.")]
		public float MipLimitIncreaseTimeout = 1f;

		[Tooltip("Minimum time to wait to decrease mip level after the last mip level change.")]
		public float MipLimitDecreaseTimeout = 1f;
	}

	public class TexturesMipmapLevelController
	{
		private int m_CurrentMipmapOffset;

		private int m_LastChangedGroup = -1;

		private float m_LastChangeTime = -1f;

		private static int MaxMipmapOffset => Mathf.Max(0, ControllerSettings.MaxMipmapLimit - QualitySettings.globalTextureMipmapLimit);

		private static IReadOnlyList<string> MipmapLimitGroups => ControllerSettings.MipMapGroups;

		public bool CanIncreaseMipOffset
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
				int maxMipmapOffset = MaxMipmapOffset;
				if (m_CurrentMipmapOffset <= maxMipmapOffset)
				{
					if (m_CurrentMipmapOffset == maxMipmapOffset)
					{
						if (maxMipmapOffset != 0)
						{
							return m_LastChangedGroup >= MipmapLimitGroups.Count - 1;
						}
						return true;
					}
					return false;
				}
				return true;
			}
		}

		public bool IsAboveMaxMipOffset => m_CurrentMipmapOffset > MaxMipmapOffset;

		public bool CanDecreaseMipOffset
		{
			get
			{
				if (m_CurrentMipmapOffset > 0)
				{
					return !IsWaitingForTimeout(ControllerSettings.MipLimitDecreaseTimeout);
				}
				return false;
			}
		}

		public bool MipLimitChanged => m_CurrentMipmapOffset > 0;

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

		public void DecreaseMipOffsetToZero()
		{
			while (MipLimitChanged)
			{
				DecreaseMipLimit();
			}
		}

		public void IncreaseMipLimit()
		{
			if (IsAtMaxMipLimit)
			{
				Logger.Warning($"Can't increase mipmap offset, permitted maximum of {MaxMipmapOffset} reached");
				return;
			}
			if (m_LastChangedGroup < 0 || m_LastChangedGroup == MipmapLimitGroups.Count - 1)
			{
				m_CurrentMipmapOffset++;
			}
			m_LastChangedGroup = (m_LastChangedGroup + 1) % MipmapLimitGroups.Count;
			SetMipLimitBiasForGroup(MipmapLimitGroups[m_LastChangedGroup], m_CurrentMipmapOffset);
			m_LastChangeTime = Time.realtimeSinceStartup;
		}

		public void DecreaseMipLimit()
		{
			if (m_CurrentMipmapOffset == 0)
			{
				Logger.Warning("Can't decrease mipmap limit, already at 0 ");
				return;
			}
			SetMipLimitBiasForGroup(MipmapLimitGroups[m_LastChangedGroup], m_CurrentMipmapOffset - 1);
			if (m_LastChangedGroup == 0)
			{
				m_CurrentMipmapOffset--;
			}
			m_LastChangedGroup = (m_LastChangedGroup + MipmapLimitGroups.Count - 1) % MipmapLimitGroups.Count;
			m_LastChangeTime = Time.realtimeSinceStartup;
		}

		[Cheat(Name = "set_global_mipmap", Description = "Sets the global texture mipmap limit.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Graphics")]
		public static void CheatSetGlobalMipmapLimit(int level)
		{
			QualitySettings.globalTextureMipmapLimit = level;
			Logger.Log($"Set global mipmap limit to {level}");
		}

		[Cheat(Name = "set_mipmap_group_offset", Description = "Sets the mipmap limit offset over the global limit for a named texture group.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Graphics")]
		public static void CheatSetMipmapGroupOffset(string groupName, int offset)
		{
			SetMipLimitBiasForGroup(groupName, offset);
		}

		private static void SetMipLimitBiasForGroup(string groupName, int mipmapLevel)
		{
			if (string.IsNullOrEmpty(groupName) || !TextureMipmapLimitGroups.HasGroup(groupName))
			{
				Logger.Warning("Failed to set mipmap offset for group \"" + (groupName ?? "<null>") + "\"");
				return;
			}
			TextureMipmapLimitSettings textureMipmapLimitSettings = QualitySettings.GetTextureMipmapLimitSettings(groupName);
			textureMipmapLimitSettings.limitBiasMode = TextureMipmapLimitBiasMode.OffsetGlobalLimit;
			textureMipmapLimitSettings.limitBias = mipmapLevel;
			QualitySettings.SetTextureMipmapLimitSettings(groupName, textureMipmapLimitSettings);
			Logger.Log($"Set mipmap offset for group \"{groupName}\" to {mipmapLevel}");
		}
	}

	private static readonly LogChannel Logger = LogChannelFactory.GetOrCreate("TexturesQualityController");

	private readonly TexturesMipmapLevelController m_TexturesMipmapLevelController = new TexturesMipmapLevelController();

	private static Settings ControllerSettings => BlueprintRoot.Instance.SettingsValues.TexturesQualityControllerSettings.Active;

	public static bool CanRestoreMipLimitAfterAreaLoad
	{
		get
		{
			if (BuildModeUtility.EnableTextureQualityLoweringToReduceMemoryUsage && BlueprintRoot.Instance != null && MonoSingleton<TexturesQualityController>.Instance.m_TexturesMipmapLevelController.MipLimitChanged)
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
			else if (texturesMipmapLevelController.MipLimitChanged)
			{
				Logger.Log("Enough memory before area load, reset mipmap limit to 0");
				texturesMipmapLevelController.DecreaseMipOffsetToZero();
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
		if (!BuildModeUtility.EnableTextureQualityLoweringToReduceMemoryUsage || BlueprintRoot.Instance == null || LoadingProcess.Instance.IsLoadingInProcess)
		{
			return;
		}
		if (m_TexturesMipmapLevelController.IsAboveMaxMipOffset)
		{
			Logger.Log($"Global mipmap limit changed to {QualitySettings.globalTextureMipmapLimit}, " + $"mipmap limit decreasing to stay within {ControllerSettings.MaxMipmapLimit}");
			m_TexturesMipmapLevelController.DecreaseMipLimit();
			return;
		}
		MemoryUsageHelper.MemoryStatsProvider stats = MemoryUsageHelper.Stats;
		int systemMemoryLeftMb = stats.SystemMemoryLeftMb;
		if (ShouldIncreaseMipLimit(systemMemoryLeftMb) && m_TexturesMipmapLevelController.CanIncreaseMipOffset)
		{
			Logger.Log($"Memory usage increased to {stats.SystemMemoryUsedMb} Mb/{stats.SystemMemoryLimitMb} Mb " + $"({systemMemoryLeftMb} Mb left), increase mipmap limit");
			m_TexturesMipmapLevelController.IncreaseMipLimit();
		}
		else if (ShouldDecreaseMipLimit(systemMemoryLeftMb) && m_TexturesMipmapLevelController.CanDecreaseMipOffset)
		{
			Logger.Log($"Memory usage dropped to {stats.SystemMemoryUsedMb} Mb/{stats.SystemMemoryLimitMb} Mb " + $"({systemMemoryLeftMb} Mb left), decrease mipmap limit");
			m_TexturesMipmapLevelController.DecreaseMipLimit();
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
		MonoSingleton<TexturesQualityController>.Instance.m_TexturesMipmapLevelController.DecreaseMipOffsetToZero();
	}
}
