using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;

namespace Kingmaker.UnitLogic.Parts;

public static class UnitPartPassThroughMarkedUnitsExtensions
{
	public static bool CanPassThroughUnit([CanBeNull] this MechanicEntity thisEntity, [CanBeNull] MechanicEntity otherEntity)
	{
		if (thisEntity != null && !thisEntity.IsDisposed)
		{
			return thisEntity.GetOptional<UnitPartPassThroughMarkedUnits>()?.CanPassThrough(otherEntity) ?? false;
		}
		return false;
	}
}
