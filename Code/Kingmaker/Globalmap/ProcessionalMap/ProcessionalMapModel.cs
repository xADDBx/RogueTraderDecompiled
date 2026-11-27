using JetBrains.Annotations;

namespace Kingmaker.Globalmap.ProcessionalMap;

public static class ProcessionalMapModel
{
	[CanBeNull]
	public static IProcessionalMapModel Current
	{
		get
		{
			if (!Game.HasInstance)
			{
				return null;
			}
			return Game.Instance.ProcessionalMapController;
		}
	}
}
