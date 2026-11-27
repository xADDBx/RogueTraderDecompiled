using System;
using System.IO;

namespace Kingmaker.EntitySystem.Persistence;

public static class SafeSaveUtils
{
	public static string GetSafePath(string rootFolder, string name)
	{
		if (!TryGetSafePath(rootFolder, name, out var fullPath))
		{
			throw new InvalidDataException("Rejected unsafe save path '" + name + "': path traversal attempt!");
		}
		return fullPath;
	}

	public static void EnsureSafePath(string rootFolder, string name)
	{
		GetSafePath(rootFolder, name);
	}

	public static bool TryGetSafePath(string rootFolder, string name, out string fullPath)
	{
		string text = Path.GetFullPath(rootFolder);
		if (!text.EndsWith(Path.DirectorySeparatorChar))
		{
			string text2 = text;
			char directorySeparatorChar = Path.DirectorySeparatorChar;
			text = text2 + directorySeparatorChar;
		}
		fullPath = text;
		if (string.IsNullOrEmpty(name))
		{
			return true;
		}
		string fullPath2;
		try
		{
			fullPath2 = Path.GetFullPath(Path.Combine(text, name));
		}
		catch (Exception)
		{
			return false;
		}
		if (!fullPath2.StartsWith(text, StringComparison.Ordinal))
		{
			return false;
		}
		fullPath = fullPath2;
		return true;
	}

	public static bool IsSafePath(string rootFolder, string name)
	{
		string fullPath;
		return TryGetSafePath(rootFolder, name, out fullPath);
	}
}
