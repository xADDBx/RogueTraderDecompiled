using Kingmaker.EntitySystem.Entities;

namespace Kingmaker.AI;

public readonly struct AffectedTarget
{
	public readonly MechanicEntity Entity;

	public readonly int DamagePercent;

	public AffectedTarget(MechanicEntity entity, int damagePercent = 100)
	{
		Entity = entity;
		DamagePercent = damagePercent;
	}
}
