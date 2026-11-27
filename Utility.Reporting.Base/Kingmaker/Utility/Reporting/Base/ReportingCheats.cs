using Core.Cheats;

namespace Kingmaker.Utility.Reporting.Base;

public static class ReportingCheats
{
	[Cheat(Name = "is_debug_saveFileChecksum_enabled", Description = "Toggles verifying the save-file checksum when building bug reports.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static bool IsDebugSaveFileChecksumEnabled { get; set; } = true;


	[Cheat(Name = "is_debug_open_report_last_issue_in_browser_enabled", Description = "Toggles auto-opening the last submitted issue in the browser after reporting.", ExecutionPolicy = ExecutionPolicy.All)]
	public static bool IsDebugOpenReportLastIssueInBrowser { get; set; } = true;


	[Cheat(Name = "net_report", Description = "Toggles including network/multiplayer data in bug reports.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static bool IsNetReport { get; set; } = true;

}
