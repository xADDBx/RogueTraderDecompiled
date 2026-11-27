using System.IO;
using System.Threading.Tasks;

namespace Kingmaker.EntitySystem.Persistence.FogMaskStorages;

public class RawFogMaskStorage : BaseFogMaskStorage
{
	public override Task WriteAllBytesAsync(string path, byte[] data)
	{
		return File.WriteAllBytesAsync(path, data);
	}
}
