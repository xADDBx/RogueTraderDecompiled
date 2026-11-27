using System.Threading.Tasks;

namespace Kingmaker.EntitySystem.Persistence.FogMaskStorages;

public interface IFogMaskStorage
{
	Task WriteAllBytesAsync(string path, byte[] data);

	Task<byte[]> ReadAllBytesAsync(string path);
}
