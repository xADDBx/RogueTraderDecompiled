using System.IO;
using UnityEngine;

namespace Kingmaker.Utility.Reporting.Base;

public class FileReportVersionSource : IReportVersionSource
{
	private const string VersionFileName = "Version.info";

	private const int CommitFieldIndex = 2;

	public string GetCommitOrRevision(bool shortHash)
	{
		return ReadVersionFile().Split(' ')[2];
	}

	public string GetBuildInfo()
	{
		return ReadVersionFile();
	}

	private static string ReadVersionFile()
	{
		return File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Version.info"));
	}
}
