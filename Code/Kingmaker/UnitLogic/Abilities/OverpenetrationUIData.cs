using JetBrains.Annotations;
using Kingmaker.UnitLogic.Mechanics.Damage;

namespace Kingmaker.UnitLogic.Abilities;

public struct OverpenetrationUIData
{
	public bool CountOverpenetration;

	public int OverpenetrationDamagePercent;

	public float OverpenetrationHitChance;

	[CanBeNull]
	public DamageData CarriedDamage;
}
