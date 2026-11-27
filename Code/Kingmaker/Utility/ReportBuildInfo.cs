using System.Text.RegularExpressions;
using Kingmaker.GameInfo;
using Kingmaker.Utility.Reporting.Base;
using UnityEngine;

namespace Kingmaker.Utility;

internal static class ReportBuildInfo
{
	private static readonly Regex BuildInfoRegex;

	private static string _Revision;

	public static string DateTime { get; private set; }

	public static string Revision
	{
		get
		{
			if (Application.isEditor && ReportVersionManager.IsUnknownRevision(_Revision))
			{
				_Revision = ReportVersionManager.GetCommitOrRevision();
			}
			return _Revision;
		}
	}

	public static string Version { get; private set; }

	public static string Branch { get; private set; }

	static ReportBuildInfo()
	{
		BuildInfoRegex = new Regex("^(?<time>\\d{4}-[A-Za-z]{3}-\\d{2} \\d{2}:\\d{2}) (?<revision>[a-fA-F0-9]{40}) (?<version>\\S+) (?<branch>\\S+)$", RegexOptions.Compiled);
		_Revision = "";
		DateTime = "";
		Version = "";
		Branch = "";
		if (Application.isEditor)
		{
			DateTime = "";
			Version = "Editor";
			Branch = "";
		}
		Match match = BuildInfoRegex.Match(GameVersion.Revision);
		if (match.Success)
		{
			DateTime = match.Groups["time"].Value;
			_Revision = match.Groups["revision"].Value;
			Version = match.Groups["version"].Value;
			Branch = match.Groups["branch"].Value;
		}
	}
}
