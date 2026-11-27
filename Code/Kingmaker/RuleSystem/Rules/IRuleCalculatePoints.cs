namespace Kingmaker.RuleSystem.Rules;

public interface IRuleCalculatePoints
{
	bool SetUpperLimit { get; set; }

	int UppLimitValue { get; set; }

	bool OverrideMaxPoints { get; set; }

	int MaxPointsOverrideValue { get; set; }
}
