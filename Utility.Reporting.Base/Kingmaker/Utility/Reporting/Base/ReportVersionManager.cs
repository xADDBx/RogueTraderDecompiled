using System;
using System.Linq;

namespace Kingmaker.Utility.Reporting.Base;

public class ReportVersionManager
{
	private static readonly IReportVersionSource VersionSource = new FileReportVersionSource();

	public static string GetCommitOrRevision(bool shortHash = false)
	{
		try
		{
			return VersionSource.GetCommitOrRevision(shortHash);
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}

	public static bool IsUnknownRevision(string hash)
	{
		if (!string.IsNullOrEmpty(hash))
		{
			return hash.All((char c) => c == '0');
		}
		return true;
	}

	public static string GetBuildInfo()
	{
		try
		{
			return VersionSource.GetBuildInfo();
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}
}
