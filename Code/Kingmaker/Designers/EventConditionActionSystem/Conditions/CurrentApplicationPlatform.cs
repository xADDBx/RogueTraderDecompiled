using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Utility;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Conditions;

[TypeId("5f9645a4066743caad16281bd5634e06")]
public class CurrentApplicationPlatform : Condition
{
	[SerializeField]
	private BuildPlatformFlags _platforms;

	protected override bool CheckCondition()
	{
		return (BuildPlatformFlagsUtility.Current & _platforms) != 0;
	}

	protected override string GetConditionCaption()
	{
		return $"Current platform is one of: {_platforms}";
	}
}
