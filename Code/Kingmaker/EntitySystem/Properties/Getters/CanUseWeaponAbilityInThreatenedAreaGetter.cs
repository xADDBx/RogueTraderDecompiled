using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility.DotNetExtensions;
using UnityEngine;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("46fb17ac7170b8a4abd1f5a71f4880fe")]
public class CanUseWeaponAbilityInThreatenedAreaGetter : UnitPropertyGetter
{
	[SerializeField]
	private bool SecondWeapon;

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return (SecondWeapon ? "Second" : "First") + " weapon of " + FormulaTargetScope.Current + " can shoot in threatened area";
	}

	protected override int GetBaseValue()
	{
		ItemEntityWeapon itemEntityWeapon = (SecondWeapon ? base.CurrentEntity.Body.SecondaryHand.MaybeWeapon : base.CurrentEntity.Body.PrimaryHand.MaybeWeapon);
		if (itemEntityWeapon == null)
		{
			return 1;
		}
		AbilityData abilityData = (itemEntityWeapon.Shield?.Abilities.Get(0) ?? itemEntityWeapon.Abilities.Get(0))?.Data;
		if (abilityData == null)
		{
			return 1;
		}
		PartUnitCombatState combatState = base.CurrentEntity.CombatState;
		if (combatState == null || !combatState.IsEngagedInRealOrVirtualPosition || abilityData.IgnoreUsingInThreateningArea || abilityData.UsingInThreateningArea != BlueprintAbility.UsingInThreateningAreaType.CannotUse)
		{
			return 1;
		}
		return 0;
	}
}
