using Core.Cheats;
using Owlcat.Runtime.Core.Logging;

namespace Kingmaker.Utility;

public class ReportingUtilsCheats
{
	private static readonly LogChannel Logger = LogChannelFactory.GetOrCreate("Console");

	[Cheat(Name = "resend_reports", Description = "Sets the report-sending mode (used to resend queued reports).", Category = "Reporting")]
	public static void ResendReports(ReportSendingMode mode)
	{
		ReportingUtils.Instance.SetMode(mode);
	}
}
