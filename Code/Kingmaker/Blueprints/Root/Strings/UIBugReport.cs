using System;
using Kingmaker.Localization;
using Owlcat.Runtime.Core.Utility.EditorAttributes;

namespace Kingmaker.Blueprints.Root.Strings;

[Serializable]
public class UIBugReport
{
	public LocalizedString DesctiptionHeader;

	public LocalizedString Header;

	public LocalizedString AspectHeader;

	public LocalizedString ContextHeader;

	public LocalizedString SendButton;

	public LocalizedString HintText;

	public LocalizedString SuggestionTogle;

	public LocalizedString NormalTogle;

	public LocalizedString CriticalTogle;

	public LocalizedString EmailHeader;

	public LocalizedString ButtomDescription;

	public LocalizedString PrivacyCheckBoxDescription;

	public LocalizedString EmailUpdatesCheckBoxDescription;

	public LocalizedString DiscordHeader;

	public LocalizedString OpenBugReportText;

	public LocalizedString EditScreenShotTitleText;

	public LocalizedString DuplicateBugsShortTitleText;

	public LocalizedString DuplicateBugsTitleText;

	public LocalizedString LoadingProcessDuplicatesListText;

	public LocalizedString DuplicatesListIsEmptyText;

	public LocalizedString ClearButtonText;

	public LocalizedString SaveButtonText;

	public LocalizedString SendindIsNotAvailable;

	public LocalizedString BugReportStartingMessagePC;

	public LocalizedString BugReportStartingMessageConsole;

	public LocalizedString BugReportContinue;

	public LocalizedString AdditionalPlaceholderText;

	public LocalizedString OpenJiraTask;

	public LocalizedString OpenMet;

	[InfoBox("Warning above the bug description field in the bug report window: asks the player not to include personal data in the report.")]
	public LocalizedString PersonalDataWarning;
}
