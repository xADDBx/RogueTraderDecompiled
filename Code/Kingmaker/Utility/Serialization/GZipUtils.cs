using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;

namespace Kingmaker.Utility.Serialization;

public static class GZipUtils
{
	private static readonly byte[] GZipMagic = new byte[2] { 31, 139 };

	private const int TrailerLength = 8;

	private const int MaxDeflateCompressionRatio = 1032;

	public static bool IsCompressed(byte[] content)
	{
		if (content.Length >= GZipMagic.Length && content[0] == GZipMagic[0])
		{
			return content[1] == GZipMagic[1];
		}
		return false;
	}

	public static bool IsCompressed(string path)
	{
		using FileStream content = File.OpenRead(path);
		return IsCompressed(content);
	}

	public static bool IsCompressed(Stream content)
	{
		byte[] array = new byte[GZipMagic.Length];
		if (content.Read(array, 0, array.Length) == array.Length)
		{
			return IsCompressed(array);
		}
		return false;
	}

	public static byte[] DecompressIfNeeded(byte[] content)
	{
		if (!IsCompressed(content))
		{
			return content;
		}
		return Decompress(content);
	}

	public static async Task<byte[]> ReadDecompressedBytesAsync(string path)
	{
		return DecompressIfNeeded(await File.ReadAllBytesAsync(path));
	}

	public static int GetDecompressedLength(Stream content, int contentLength)
	{
		if (!IsCompressed(content))
		{
			return contentLength;
		}
		byte[] array = new byte[contentLength - GZipMagic.Length];
		int i;
		int num;
		for (i = 0; i < array.Length; i += num)
		{
			num = content.Read(array, i, array.Length - i);
			if (num == 0)
			{
				break;
			}
		}
		if (i < 8)
		{
			throw new InvalidDataException($"Gzip content of {contentLength} bytes has no room for a trailer");
		}
		long num2 = (long)(array[i - 4] | ((ulong)array[i - 3] << 8) | ((ulong)array[i - 2] << 16) | ((ulong)array[i - 1] << 24));
		if (num2 > int.MaxValue || num2 > (long)contentLength * 1032L)
		{
			throw new InvalidDataException($"Gzip trailer declares {num2} bytes, unreachable from {contentLength} bytes");
		}
		return (int)num2;
	}

	private static byte[] Decompress(byte[] content)
	{
		using MemoryStream stream = new MemoryStream(content, writable: false);
		using GZipStream gZipStream = new GZipStream(stream, CompressionMode.Decompress);
		using MemoryStream memoryStream = new MemoryStream();
		gZipStream.CopyTo(memoryStream);
		return memoryStream.ToArray();
	}
}
