using System.Threading.Tasks;
using Kingmaker.Utility.Serialization;

namespace Kingmaker.EntitySystem.Persistence.FogMaskStorages;

public abstract class BaseFogMaskStorage : IFogMaskStorage
{
	public abstract Task WriteAllBytesAsync(string path, byte[] data);

	public Task<byte[]> ReadAllBytesAsync(string path)
	{
		return GZipUtils.ReadDecompressedBytesAsync(path);
	}
}
