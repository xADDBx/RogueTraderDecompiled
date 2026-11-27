using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;

namespace Kingmaker.EntitySystem.Persistence.FogMaskStorages;

public class GZipFogMaskStorage : BaseFogMaskStorage
{
	public override async Task WriteAllBytesAsync(string path, byte[] data)
	{
		await using FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, ISaver.BuffersSize, FileOptions.SequentialScan);
		await using GZipStream gzip = new GZipStream(stream, CompressionLevel.Fastest);
		await gzip.WriteAsync(data, 0, data.Length);
	}
}
