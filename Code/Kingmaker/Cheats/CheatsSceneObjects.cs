using System;
using System.Collections.Generic;
using System.Text;
using Core.Cheats;
using UnityEngine;

namespace Kingmaker.Cheats;

public static class CheatsSceneObjects
{
	[Cheat(Name = "scene_list", Description = "List scene objects whose name contains the substring", ExampleArgs = "Warp_Corraption", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "SceneObjects")]
	public static void ListObjects(string nameSubstring)
	{
		List<Transform> list = FindMatching(nameSubstring);
		StringBuilder stringBuilder = new StringBuilder($"[cheat] {list.Count} object(s) matching '{nameSubstring}':\n");
		foreach (Transform item in list)
		{
			stringBuilder.AppendLine("  " + (item.gameObject.activeInHierarchy ? "[on] " : "[off]") + " " + GetPath(item));
		}
		PFLog.Default.Log(stringBuilder.ToString());
	}

	[Cheat(Name = "scene_enable", Description = "SetActive(true) on scene objects whose name contains the substring", ExampleArgs = "Warp_Corraption", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "SceneObjects")]
	public static void EnableObjects(string nameSubstring, bool onlyFirst = false)
	{
		SetActive(nameSubstring, active: true, onlyFirst);
	}

	[Cheat(Name = "scene_disable", Description = "SetActive(false) on scene objects whose name contains the substring", ExampleArgs = "Warp_Corraption", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "SceneObjects")]
	public static void DisableObjects(string nameSubstring, bool onlyFirst = false)
	{
		SetActive(nameSubstring, active: false, onlyFirst);
	}

	[Cheat(Name = "scene_destroy", Description = "Destroy scene objects whose name contains the substring (irreversible)", ExampleArgs = "Warp_Corraption", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "SceneObjects")]
	public static void DestroyObjects(string nameSubstring, bool onlyFirst = false)
	{
		int num = 0;
		foreach (Transform item in FindMatching(nameSubstring))
		{
			UnityEngine.Object.Destroy(item.gameObject);
			num++;
			if (onlyFirst)
			{
				break;
			}
		}
		PFLog.Default.Log($"[cheat] destroyed {num} object(s) matching '{nameSubstring}'{FirstOnlySuffix(onlyFirst)}");
	}

	private static void SetActive(string nameSubstring, bool active, bool onlyFirst)
	{
		int num = 0;
		foreach (Transform item in FindMatching(nameSubstring))
		{
			if (item.gameObject.activeSelf != active)
			{
				item.gameObject.SetActive(active);
				num++;
				if (onlyFirst)
				{
					break;
				}
			}
		}
		PFLog.Default.Log($"[cheat] set active={active} on {num} object(s) matching '{nameSubstring}'{FirstOnlySuffix(onlyFirst)}");
	}

	private static List<Transform> FindMatching(string nameSubstring)
	{
		List<Transform> list = new List<Transform>();
		if (string.IsNullOrWhiteSpace(nameSubstring))
		{
			PFLog.Default.Warning("[cheat] empty name substring — nothing selected");
			return list;
		}
		Transform[] array = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (Transform transform in array)
		{
			if (transform.name.IndexOf(nameSubstring, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				list.Add(transform);
			}
		}
		return list;
	}

	private static string FirstOnlySuffix(bool onlyFirst)
	{
		if (!onlyFirst)
		{
			return string.Empty;
		}
		return " (first only)";
	}

	private static string GetPath(Transform transform)
	{
		StringBuilder stringBuilder = new StringBuilder(transform.name);
		Transform parent = transform.parent;
		while (parent != null)
		{
			stringBuilder.Insert(0, parent.name + "/");
			parent = parent.parent;
		}
		return stringBuilder.ToString();
	}
}
