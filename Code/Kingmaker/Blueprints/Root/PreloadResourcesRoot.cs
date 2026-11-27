using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ResourceLinks;
using UnityEngine;

namespace Kingmaker.Blueprints.Root;

[Serializable]
[TypeId("a21e197960fd4fd685aafc3dcde51592")]
public class PreloadResourcesRoot : BlueprintScriptableObject
{
	[Serializable]
	public class PreloadResourcesForScene
	{
		public string SceneName;

		public AnimationClipWrapperLink[] Animations;
	}

	[Serializable]
	public sealed class Reference : BlueprintReference<PreloadResourcesRoot>
	{
	}

	public RuntimePlatform[] ScenePreloadPlatforms = new RuntimePlatform[1] { RuntimePlatform.Switch2 };

	public List<PreloadResourcesForScene> Scenes = new List<PreloadResourcesForScene>();
}
