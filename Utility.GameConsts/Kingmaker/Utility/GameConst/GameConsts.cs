using UnityEngine;

namespace Kingmaker.Utility.GameConst;

public static class GameConsts
{
	public const int MaxCharacterLevel = 90;

	public const int MaxMythicLevel = 10;

	public const int HitPointsPerMythicClassLevel = 5;

	public const float RoundDuration = 5f;

	public const float HalfRoundDuration = 2.5f;

	public const float UnitVisionRange = 8.5f;

	public const float StarshipVisionRange = 100f;

	public const float FogOfWarVisionRadius = 22f;

	public const float FogOfWarEnemyVisionRadius = 1f;

	public const int DefaultDialogDistance = 2;

	public const float MainPlayerInteractionRelativeDistance = 5f;

	public const float MainPlayerInteractionAbsoluteDistance = 15f;

	public const int LootDistance = 1;

	public const int AreaTransitionProximityDistance = 5;

	public const int UnitQuickSlotsCount = 4;

	public const int UnitHandsEquipmentSetsCount = 2;

	public const string PartyMemberUnitGroup = "<directly-controllable-unit>";

	public const float MinUnitSpeedMps = 0.01f;

	public const float WalkSpeedCoeff = 0.5f;

	public const float ChargeSpeedCoeff = 1.2f;

	public const float FastSpeedCoeff = 1.8f;

	public const float PathLengthThresholdToAccelerate = 23f;

	public const float ConsoleMovementOnStickSpeedMultiplier = 1.25f;

	public const float UnitMemoryDuration = 7.5f;

	public const float UnitGroupLeaveCombatDelay = 2.5f;

	public const float UnitProneMinDuration = 1f;

	public const float UnitProneEndDelay = 2.5f;

	public const float UnitPanickedCooldownDuration = 2.5f;

	public const float UnitMinCorpulence = 0.3f;

	public const float UnitDefaultHeight = 1.8f;

	public static readonly Vector3 UnitDefaultBounds = new Vector3(0.3f, 1.8f, 0.3f);

	public const int MinWeaponRange = 1;

	public const string DefaultUnitUniqueId = "<default-unit>";

	public const int DefaultInCombatInteractionActionPointsCost = 2;

	public const string ExtraUnitsGroup = "<optimized-units>";

	public const int GroupMaxCount = 6;
}
