using UnityEngine;

namespace Kingmaker.EntitySystem.Persistence.FogMaskStorages;

public static class FogMaskStorage
{
	public static readonly IFogMaskStorage Instance;

	static FogMaskStorage()
	{
		IFogMaskStorage instance = ((Application.platform != RuntimePlatform.Switch2) ? ((BaseFogMaskStorage)new RawFogMaskStorage()) : ((BaseFogMaskStorage)new GZipFogMaskStorage()));
		Instance = instance;
	}
}
