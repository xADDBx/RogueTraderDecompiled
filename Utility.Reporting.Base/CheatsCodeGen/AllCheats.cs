using System;
using System.Collections.Generic;
using Core.Cheats;
using Kingmaker.Utility.Reporting.Base;

namespace CheatsCodeGen;

public static class AllCheats
{
	public static readonly List<CheatMethodInfoInternal> Methods = new List<CheatMethodInfoInternal>();

	public static readonly List<CheatPropertyInfoInternal> Properties = new List<CheatPropertyInfoInternal>
	{
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => ReportingCheats.IsDebugSaveFileChecksumEnabled),
			Setter = (Action<bool>)delegate(bool value)
			{
				ReportingCheats.IsDebugSaveFileChecksumEnabled = value;
			}
		}, "is_debug_savefilechecksum_enabled", "Toggles verifying the save-file checksum when building bug reports.", "", ExecutionPolicy.PlayMode, "bool", "Reporting"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => ReportingCheats.IsDebugOpenReportLastIssueInBrowser),
			Setter = (Action<bool>)delegate(bool value)
			{
				ReportingCheats.IsDebugOpenReportLastIssueInBrowser = value;
			}
		}, "is_debug_open_report_last_issue_in_browser_enabled", "Toggles auto-opening the last submitted issue in the browser after reporting.", "", ExecutionPolicy.All, "bool", "Reporting"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => ReportingCheats.IsNetReport),
			Setter = (Action<bool>)delegate(bool value)
			{
				ReportingCheats.IsNetReport = value;
			}
		}, "net_report", "Toggles including network/multiplayer data in bug reports.", "", ExecutionPolicy.PlayMode, "bool", "Reporting")
	};

	public static readonly List<(ArgumentConverter.ConvertDelegate, int)> ArgConverters = new List<(ArgumentConverter.ConvertDelegate, int)>();

	public static readonly List<(ArgumentConverter.PreprocessDelegate, int)> ArgPreprocessors = new List<(ArgumentConverter.PreprocessDelegate, int)>();
}
