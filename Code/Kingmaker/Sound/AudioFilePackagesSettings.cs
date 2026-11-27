using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Kingmaker.Sound;

[CreateAssetMenu(menuName = "AudioFilePackagesSettings")]
public class AudioFilePackagesSettings : ScriptableObject
{
	public enum AudioChunk
	{
		MainGame,
		DLC1,
		DLC2,
		DLC3,
		DLC4
	}

	[Serializable]
	public class Mapping
	{
		[SerializeField]
		public List<string> Values;
	}

	private const string PathPrefix = "Packages";

	private static AudioFilePackagesSettings s_Instance;

	[SerializeField]
	private List<Mapping> m_PackageMapping;

	[SerializeField]
	private List<Mapping> m_BankMapping;

	public static AudioFilePackagesSettings Instance
	{
		get
		{
			if (s_Instance == null)
			{
				s_Instance = Resources.Load<AudioFilePackagesSettings>("AudioFilePackagesSettings");
			}
			if (s_Instance == null)
			{
				s_Instance = ScriptableObject.CreateInstance<AudioFilePackagesSettings>();
				PFLog.Audio.Warning("WwiseUnity: No platform specific settings were created. Default initialization settings will be used.");
			}
			return s_Instance;
		}
	}

	public void LoadPackagesChunk(AudioChunk chunk)
	{
		EnsureBaseInitialized();
		List<string> packagesForChunk = GetPackagesForChunk(chunk);
		if (packagesForChunk == null)
		{
			return;
		}
		foreach (string item in packagesForChunk)
		{
			SoundPackagesManager.LoadPackage(item);
		}
	}

	public void UnloadPackagesChunk(AudioChunk chunk)
	{
		List<string> list = GetPackagesMappingForChunk(chunk)?.Values;
		if (list == null)
		{
			return;
		}
		if (chunk == AudioChunk.MainGame)
		{
			list = GatherAllPackages(list);
		}
		foreach (string item in list)
		{
			SoundPackagesManager.UnloadPackage(item);
		}
	}

	private List<string> GetPackagesForChunk(AudioChunk chunk)
	{
		List<string> list = GetPackagesMappingForChunk(chunk)?.Values;
		if (list == null)
		{
			return null;
		}
		if (chunk == AudioChunk.MainGame && !DlcSoundPackagesUtils.IsStoredSeparated)
		{
			list = GatherAllPackages(list);
		}
		return list;
	}

	public Mapping GetPackagesMappingForChunk(AudioChunk chunk)
	{
		if (m_PackageMapping == null || m_PackageMapping.Count <= (int)chunk || chunk < AudioChunk.MainGame)
		{
			return null;
		}
		return m_PackageMapping[(int)chunk];
	}

	private List<string> GatherAllPackages(List<string> basePackages)
	{
		List<string> list = new List<string>(basePackages);
		for (int i = 1; i < m_PackageMapping.Count; i++)
		{
			List<string> list2 = m_PackageMapping[i]?.Values;
			if (list2 != null && list2.Count > 0)
			{
				list.AddRange(list2);
			}
		}
		return list;
	}

	public void LoadBanksChunk(AudioChunk chunk)
	{
		List<string> banksForChunk = GetBanksForChunk(chunk);
		if (banksForChunk == null)
		{
			return;
		}
		foreach (string item in banksForChunk)
		{
			SoundBanksManager.LoadBankSync(item);
		}
	}

	public void UnloadBanksChunk(AudioChunk chunk)
	{
		List<string> list = GetBanksMappingForChunk(chunk)?.Values;
		if (list != null)
		{
			if (chunk == AudioChunk.MainGame)
			{
				list = GatherAllBanks(list);
			}
			SoundBanksManager.MarkBanksToUnload(list);
		}
	}

	private List<string> GetBanksForChunk(AudioChunk chunk)
	{
		List<string> list = GetBanksMappingForChunk(chunk)?.Values;
		if (list == null)
		{
			return null;
		}
		if (chunk == AudioChunk.MainGame && !DlcSoundPackagesUtils.IsStoredSeparated)
		{
			list = GatherAllBanks(list);
		}
		return list;
	}

	private Mapping GetBanksMappingForChunk(AudioChunk chunk)
	{
		if (m_BankMapping == null || m_BankMapping.Count <= (int)chunk || chunk < AudioChunk.MainGame)
		{
			return null;
		}
		return m_BankMapping[(int)chunk];
	}

	private List<string> GatherAllBanks(List<string> baseBanks)
	{
		List<string> list = new List<string>(baseBanks);
		for (int i = 1; i < m_BankMapping.Count; i++)
		{
			List<string> list2 = m_BankMapping[i]?.Values;
			if (list2 != null && list2.Count > 0)
			{
				list.AddRange(list2);
			}
		}
		return list;
	}

	private static void EnsureBaseInitialized()
	{
		string text = Path.Combine(AkBasePathGetter.GetPlatformBasePath(), "Packages");
		Directory.CreateDirectory(text);
		AkSoundEngine.AddBasePath(text);
	}
}
