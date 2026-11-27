namespace Kingmaker.Controllers.Units;

public readonly struct ForcedMoveParams
{
	public readonly bool ProvokeAttackOfOpportunity;

	public readonly bool IgnoreThreateningArea;

	public readonly bool PassThroughUnits;

	public ForcedMoveParams(bool provokeAttackOfOpportunity, bool ignoreThreateningArea, bool passThroughUnits)
	{
		ProvokeAttackOfOpportunity = provokeAttackOfOpportunity;
		IgnoreThreateningArea = ignoreThreateningArea;
		PassThroughUnits = passThroughUnits;
	}
}
