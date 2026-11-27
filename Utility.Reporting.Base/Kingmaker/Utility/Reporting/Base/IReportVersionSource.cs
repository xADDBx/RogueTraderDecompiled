namespace Kingmaker.Utility.Reporting.Base;

public interface IReportVersionSource
{
	string GetCommitOrRevision(bool shortHash);

	string GetBuildInfo();
}
