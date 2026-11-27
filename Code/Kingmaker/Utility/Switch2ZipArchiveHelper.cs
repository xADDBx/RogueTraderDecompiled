using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Owlcat.Plugins.DotNetExtensions;

namespace Kingmaker.Utility;

public static class Switch2ZipArchiveHelper
{
	private const int BufferSize = 1048576;

	public static void CreateFromDirectory(string sourceDirectoryName, string destinationArchiveFileName, ReportSavesContainer savesContainer = null)
	{
		CreateFromDirectory(sourceDirectoryName, destinationArchiveFileName, includeBaseDirectory: false, null, savesContainer);
	}

	private static void CreateFromDirectory(string sourceDirectoryName, string destinationArchiveFileName, bool includeBaseDirectory, Encoding entryNameEncoding, ReportSavesContainer savesContainer)
	{
		sourceDirectoryName = Path.GetFullPath(sourceDirectoryName);
		destinationArchiveFileName = Path.GetFullPath(destinationArchiveFileName);
		using ZipArchive zipArchive = OpenZipArchive(destinationArchiveFileName, ZipArchiveMode.Create, entryNameEncoding);
		DirectoryInfo directoryInfo = new DirectoryInfo(sourceDirectoryName);
		string fullName = directoryInfo.FullName;
		if (includeBaseDirectory && directoryInfo.Parent != null)
		{
			fullName = directoryInfo.Parent.FullName;
		}
		bool flag = DoCreateFromDirectory(fullName, directoryInfo, zipArchive);
		DoCreateFromSaveContainer(savesContainer, zipArchive);
		if (includeBaseDirectory && flag)
		{
			string text = EntryFromPath(directoryInfo.Name, 0, directoryInfo.Name.Length);
			zipArchive.CreateEntry(text + "/");
		}
	}

	public static ZipArchive OpenZipArchive(string archiveFileName, ZipArchiveMode mode, Encoding entryNameEncoding)
	{
		FileMode mode2;
		FileAccess access;
		FileShare share;
		switch (mode)
		{
		case ZipArchiveMode.Read:
			mode2 = FileMode.Open;
			access = FileAccess.Read;
			share = FileShare.Read;
			break;
		case ZipArchiveMode.Create:
			mode2 = FileMode.CreateNew;
			access = FileAccess.Write;
			share = FileShare.None;
			break;
		case ZipArchiveMode.Update:
			mode2 = FileMode.OpenOrCreate;
			access = FileAccess.ReadWrite;
			share = FileShare.None;
			break;
		default:
			throw new ArgumentOutOfRangeException("mode");
		}
		FileStream fileStream = null;
		try
		{
			fileStream = new FileStream(archiveFileName, mode2, access, share, 1048576);
			return new ZipArchive(fileStream, mode, leaveOpen: false, entryNameEncoding);
		}
		catch
		{
			fileStream?.Dispose();
			throw;
		}
	}

	private static bool IsDirEmpty(DirectoryInfo possiblyEmptyDir)
	{
		using (IEnumerator<FileSystemInfo> enumerator = possiblyEmptyDir.EnumerateFileSystemInfos("*", SearchOption.AllDirectories).GetEnumerator())
		{
			if (enumerator.MoveNext())
			{
				_ = enumerator.Current;
				return false;
			}
		}
		return true;
	}

	internal static bool DoCreateFromDirectory(string fullName, DirectoryInfo directoryInfo, ZipArchive destination)
	{
		bool result = true;
		foreach (FileSystemInfo item in directoryInfo.EnumerateFileSystemInfos("*", SearchOption.AllDirectories))
		{
			result = false;
			int length = item.FullName.Length - fullName.Length;
			string text = EntryFromPath(item.FullName, fullName.Length, length);
			if (item is FileInfo)
			{
				DoCreateEntryFromFile(destination, item.FullName, text);
			}
			else if (item is DirectoryInfo possiblyEmptyDir && IsDirEmpty(possiblyEmptyDir))
			{
				destination.CreateEntry(text + "/");
			}
		}
		return result;
	}

	internal static void DoCreateFromSaveContainer(ReportSavesContainer savesContainer, ZipArchive destination)
	{
		IReadOnlyDictionary<string, string> readOnlyDictionary = savesContainer?.Saves;
		if (readOnlyDictionary == null)
		{
			return;
		}
		foreach (var (text3, text4) in readOnlyDictionary)
		{
			if (!text3.IsNullOrEmpty() && !text4.IsNullOrEmpty() && File.Exists(text4))
			{
				DoCreateEntryFromFile(destination, text4, text3, CompressionLevel.NoCompression);
			}
		}
	}

	internal static ZipArchiveEntry DoCreateEntryFromFile(ZipArchive destination, string sourceFileName, string entryName)
	{
		return DoCreateEntryFromFile(destination, sourceFileName, entryName, CompressionLevel.Optimal);
	}

	internal static ZipArchiveEntry DoCreateEntryFromFile(ZipArchive destination, string sourceFileName, string entryName, CompressionLevel compressionLevel)
	{
		if (destination == null)
		{
			throw new ArgumentNullException("destination");
		}
		if (sourceFileName == null)
		{
			throw new ArgumentNullException("sourceFileName");
		}
		if (entryName == null)
		{
			throw new ArgumentNullException("entryName");
		}
		using Stream stream = File.Open(sourceFileName, FileMode.Open, FileAccess.Read, FileShare.Read);
		ZipArchiveEntry zipArchiveEntry = destination.CreateEntry(entryName, compressionLevel);
		DateTime dateTime = File.GetLastWriteTime(sourceFileName);
		if (dateTime.Year < 1980 || dateTime.Year > 2107)
		{
			dateTime = new DateTime(1980, 1, 1, 0, 0, 0);
		}
		zipArchiveEntry.LastWriteTime = dateTime;
		using (Stream destination2 = zipArchiveEntry.Open())
		{
			stream.CopyTo(destination2, 1048576);
		}
		return zipArchiveEntry;
	}

	private static string EntryFromPath(string entry, int offset, int length)
	{
		while (length > 0 && (entry[offset] == Path.DirectorySeparatorChar || entry[offset] == Path.AltDirectorySeparatorChar))
		{
			offset++;
			length--;
		}
		if (length == 0)
		{
			return string.Empty;
		}
		char[] array = entry.ToCharArray(offset, length);
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == Path.DirectorySeparatorChar || array[i] == Path.AltDirectorySeparatorChar)
			{
				array[i] = '/';
			}
		}
		return new string(array);
	}
}
