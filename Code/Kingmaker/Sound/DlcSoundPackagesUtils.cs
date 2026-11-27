using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Root;
using Kingmaker.Stores.DlcInterfaces;
using Kingmaker.Utility.BuildModeUtils;

namespace Kingmaker.Sound;

public static class DlcSoundPackagesUtils
{
	public static bool IsStoredSeparated => BuildModeUtility.Data?.DlcAudioSeparated ?? false;

	public static IEnumerable<string> GetPackagesFor(IBlueprintDlc dlc)
	{
		AudioFilePackagesSettings.AudioChunk? audioChunk = GetAudioChunk(dlc.DlcNameEnum);
		if (!audioChunk.HasValue)
		{
			return Enumerable.Empty<string>();
		}
		List<string> list = AudioFilePackagesSettings.Instance.GetPackagesMappingForChunk(audioChunk.Value)?.Values;
		if (list != null)
		{
			return list.Where((string package) => !string.IsNullOrEmpty(package));
		}
		return Enumerable.Empty<string>();
	}

	public static HashSet<string> GetAllDlcPackages()
	{
		HashSet<string> hashSet = new HashSet<string>();
		IEnumerable<IBlueprintDlc> enumerable = BlueprintRoot.Instance?.DlcSettings?.Dlcs;
		if (enumerable == null)
		{
			return hashSet;
		}
		foreach (IBlueprintDlc item in enumerable)
		{
			foreach (string item2 in GetPackagesFor(item))
			{
				hashSet.Add(item2);
			}
		}
		return hashSet;
	}

	public static void LoadForMountedDlc(IBlueprintDlc dlc, string packagesBasePath)
	{
		if (!IsStoredSeparated || dlc == null || string.IsNullOrEmpty(packagesBasePath))
		{
			return;
		}
		AudioFilePackagesSettings.AudioChunk? audioChunk = GetAudioChunk(dlc.DlcNameEnum);
		if (audioChunk.HasValue)
		{
			List<string> list = AudioFilePackagesSettings.Instance.GetPackagesMappingForChunk(audioChunk.Value)?.Values;
			if (list != null && list.Count > 0)
			{
				AkSoundEngine.AddBasePath(packagesBasePath);
				AudioFilePackagesSettings.Instance.LoadPackagesChunk(audioChunk.Value);
				AudioFilePackagesSettings.Instance.LoadBanksChunk(audioChunk.Value);
			}
		}
	}

	private static AudioFilePackagesSettings.AudioChunk? GetAudioChunk(DlcNameEnum dlcName)
	{
		return dlcName switch
		{
			DlcNameEnum.None => null, 
			DlcNameEnum.DLC1VoidShadows => AudioFilePackagesSettings.AudioChunk.DLC1, 
			DlcNameEnum.DLC2LexImperialis => AudioFilePackagesSettings.AudioChunk.DLC2, 
			DlcNameEnum.DLC3TheInfiniteMuseion => AudioFilePackagesSettings.AudioChunk.DLC3, 
			DlcNameEnum.DLC4 => AudioFilePackagesSettings.AudioChunk.DLC4, 
			_ => throw new ArgumentOutOfRangeException("dlcName", dlcName, "Mounted dlc name wasn't found in audio chunks! Add support for this in AudioFilePackagesSettings!"), 
		};
	}
}
