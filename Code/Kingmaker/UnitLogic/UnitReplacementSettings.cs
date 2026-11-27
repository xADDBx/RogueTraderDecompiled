using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Buffs;

namespace Kingmaker.UnitLogic;

public struct UnitReplacementSettings
{
	public BlueprintUnit TargetUnit;

	public UnitReplacementPolicy Policy;

	public bool DoNotShareFaction;

	public bool DoNotShareCombatGroup;

	[CanBeNull]
	public string CombatGroupId;

	public bool DoNotShareSummonPools;

	public bool SuppressCombatTriggers;

	public bool RerollInitiative;

	public bool SnapToNearestLegalCell;

	[CanBeNull]
	public Polymorph.VisualTransitionSettings VisualSettings;
}
