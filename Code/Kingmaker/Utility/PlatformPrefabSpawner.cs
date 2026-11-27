using Kingmaker.ResourceLinks;
using UnityEngine;

namespace Kingmaker.Utility;

[HelpURL("https://confluence.owlcat.games/spaces/WH40K/pages/228986555/Вырезание+GameObject+ов+из+билдов")]
public class PlatformPrefabSpawner : MonoBehaviour
{
	public PrefabLink Prefab;

	[Tooltip("Префаб не будет загружаться и спавниться на указанных платформах")]
	public BuildPlatformFlags SkipOnPlatforms;

	private void Awake()
	{
		if ((SkipOnPlatforms & BuildPlatformFlagsUtility.Current) == 0)
		{
			GameObject gameObject = Prefab?.Load();
			if (gameObject == null)
			{
				PFLog.TechArt.Error("PlatformPrefabSpawner on '" + base.name + "' has no prefab to spawn");
			}
			else
			{
				Object.Instantiate(gameObject, base.transform);
			}
		}
	}
}
