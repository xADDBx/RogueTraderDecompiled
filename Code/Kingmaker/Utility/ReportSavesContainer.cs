using System.Collections.Generic;

namespace Kingmaker.Utility;

public class ReportSavesContainer
{
	private readonly Dictionary<string, string> _saves = new Dictionary<string, string>();

	public IReadOnlyDictionary<string, string> Saves => _saves;

	public IEnumerable<string> SourcePaths => _saves.Values;

	public string Add(string entryName, string sourcePath)
	{
		_saves.TryAdd(entryName, sourcePath);
		return sourcePath;
	}

	public bool ContainsEntry(string entryName)
	{
		return _saves.ContainsKey(entryName);
	}

	public void Clear()
	{
		_saves.Clear();
	}
}
