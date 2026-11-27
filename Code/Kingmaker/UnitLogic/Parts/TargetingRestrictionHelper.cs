using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;

namespace Kingmaker.UnitLogic.Parts;

public static class TargetingRestrictionHelper
{
	public static bool IsForbiddenForInteractor([CanBeNull] Entity interactor, [NotNull] MechanicEntity target)
	{
		if (!Forbids(target, interactor))
		{
			return Forbids(interactor, target);
		}
		return true;
	}

	private static bool Forbids([CanBeNull] Entity holder, [CanBeNull] Entity interactor)
	{
		if (holder is MechanicEntity mechanicEntity && !holder.IsDisposed)
		{
			UnitPartInteractsOnlyWith optional = mechanicEntity.GetOptional<UnitPartInteractsOnlyWith>();
			if (optional != null)
			{
				return !optional.Allows(interactor);
			}
		}
		return false;
	}

	public static bool IsUntargetableFor([NotNull] this MechanicEntity target, [CanBeNull] Entity interactor)
	{
		if (!target.Features.IsUntargetable)
		{
			return IsForbiddenForInteractor(interactor, target);
		}
		return true;
	}
}
