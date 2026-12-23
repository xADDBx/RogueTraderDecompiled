using System;
using System.Collections.Generic;
using Kingmaker.Utility;
using UnityEngine;

namespace Kingmaker.Settings;

[Serializable]
public class PlatformSettings<T> where T : class
{
	[Serializable]
	public class PlatformOverride
	{
		public BuildPlatformFlags Platforms;

		public T Settings;
	}

	public T Default;

	[Tooltip("Platform-specific settings. The first entry matching the current platform replaces Default entirely.")]
	public List<PlatformOverride> Overrides = new List<PlatformOverride>();

	[NonSerialized]
	private T _active;

	public T Active => _active ?? (_active = ResolveActive());

	private T ResolveActive()
	{
		BuildPlatformFlags current = BuildPlatformFlagsUtility.Current;
		foreach (PlatformOverride @override in Overrides)
		{
			if ((@override.Platforms & current) != 0)
			{
				return @override.Settings;
			}
		}
		return Default;
	}
}
