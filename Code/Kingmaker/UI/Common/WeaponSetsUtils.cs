using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.View.Mechadendrites;

namespace Kingmaker.UI.Common;

public static class WeaponSetsUtils
{
	public static bool CanSwitchWeaponSets(this BaseUnitEntity unit)
	{
		if (!IsLimitedToFirstWeaponSet(unit))
		{
			return !unit.HasMechanicFeature(MechanicsFeatureType.WeaponSetChangeForbidden);
		}
		return false;
	}

	public static bool IsWeaponSetVisible(this BaseUnitEntity unit, int setIndex)
	{
		if (IsLimitedToFirstWeaponSet(unit))
		{
			return setIndex == 0;
		}
		return true;
	}

	public static bool IsWeaponSetAvailable(this BaseUnitEntity unit, int setIndex)
	{
		if (!unit.IsWeaponSetVisible(setIndex))
		{
			return false;
		}
		if (!unit.CanSwitchWeaponSets())
		{
			return setIndex == unit.Body.CurrentHandEquipmentSetIndex;
		}
		return true;
	}

	private static bool IsLimitedToFirstWeaponSet(BaseUnitEntity unit)
	{
		if (!unit.HasMechadendrites())
		{
			return unit.Blueprint.GetComponent<UniqueEogannCompanionComponent>() != null;
		}
		return true;
	}
}
