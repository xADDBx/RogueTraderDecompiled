using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Code.UI.MVVM.VM.ActionBar.Surface;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Templates;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.Controllers.Units;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UI.Models.UnitSettings.Blueprints;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.StatefulRandom;
using Newtonsoft.Json;
using Owlcat.Runtime.UI.Tooltips;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.UI.Models.UnitSettings;

public class MechanicActionBarSlotAbility : MechanicActionBarSlot, IHashable
{
	[JsonProperty]
	private EntityFactRef<Ability> m_AbilityRef;

	public virtual AbilityData Ability
	{
		get
		{
			return m_AbilityRef.Fact?.Data;
		}
		set
		{
			m_AbilityRef = value.Fact;
		}
	}

	private bool IsVariantAbility => Ability?.IsVariable ?? false;

	public override string KeyName
	{
		get
		{
			object obj = Ability?.Blueprint?.GetComponent<ActionPanelLogic>()?.UseKeyNameFromFact?.Get()?.name;
			if (obj == null)
			{
				AbilityData ability = Ability;
				if ((object)ability == null)
				{
					return null;
				}
				BlueprintAbility blueprint = ability.Blueprint;
				if (blueprint == null)
				{
					return null;
				}
				obj = blueprint.name;
			}
			return (string)obj;
		}
	}

	protected override bool IsNotAvailable
	{
		get
		{
			if (Ability == null)
			{
				return true;
			}
			if (Ability.Caster == null)
			{
				return true;
			}
			if (IsVariantAbility)
			{
				if (!Ability.IsOnCooldown)
				{
					return !Ability.IsAvailable;
				}
				return true;
			}
			return !Ability.IsAvailable;
		}
	}

	protected override bool IsPossibleToConvertWhileNotAvailable
	{
		get
		{
			if (Ability == null)
			{
				return false;
			}
			if (Ability.Caster == null)
			{
				return false;
			}
			return Ability.SummonedLimitOnlyRestrictionValue;
		}
	}

	public bool IsSameAbility(Ability other)
	{
		return m_AbilityRef == other;
	}

	public override bool IsBad()
	{
		if (!base.IsBad() && Ability?.Fact != null)
		{
			return Ability?.Caster == null;
		}
		return true;
	}

	public override bool IsDisabled(int resourceCount)
	{
		if (base.Unit.LifeState.IsConscious)
		{
			if (base.Unit.IsInCombat)
			{
				return base.Unit.View.IsMoving();
			}
			return false;
		}
		return true;
	}

	public override void OnClick()
	{
		base.OnClick();
		if (!IsPossibleActive)
		{
			return;
		}
		TrySetAbilityToPrediction(state: true);
		if (Ability.TargetAnchor != 0)
		{
			Game.Instance.SelectedAbilityHandler.SetAbility(Ability);
			return;
		}
		if (TurnController.IsInTurnBasedCombat())
		{
			UnitCommandsRunner.CancelMoveCommand();
		}
		UnitCommandsRunner.TryUnitUseAbility(Ability, base.Unit);
		EventBus.RaiseEvent(delegate(IAbilityOwnerTargetSelectionHandler h)
		{
			h.HandleOwnerAbilitySelected(Ability);
		});
	}

	public override void OnHover(bool state)
	{
		base.OnHover(state);
		if (Ability == null)
		{
			return;
		}
		using (ContextData<DisableStatefulRandomContext>.Request())
		{
			using (ContextData<UnitHelper.PreviewUnit>.Request())
			{
				using (ContextData<UnitHelper.DoNotCreateItems>.Request())
				{
					TriggerAbilityHoverEvents(Ability, state);
				}
			}
		}
	}

	public override int GetResource()
	{
		if (IsVariantAbility)
		{
			return -1;
		}
		return Ability?.GetAvailableForCastCount() ?? 0;
	}

	public override int GetResourceCost()
	{
		if (IsVariantAbility)
		{
			return -1;
		}
		return Ability?.GetResourceCost() ?? 0;
	}

	public override int GetResourceAmount()
	{
		if (IsVariantAbility)
		{
			return -1;
		}
		return Ability?.GetResourceAmount() ?? 0;
	}

	public override int ActionPointCost()
	{
		if (IsVariantAbility)
		{
			return -1;
		}
		return Ability?.CalculateActionPointCost() ?? 0;
	}

	public override bool IsWeaponAttackThatRequiresAmmo()
	{
		return Ability?.IsWeaponAttackThatRequiresAmmo ?? false;
	}

	public override int MaxAmmo()
	{
		return Ability?.Weapon?.Blueprint.WarhammerMaxAmmo ?? (-1);
	}

	public override int CurrentAmmo()
	{
		return Ability?.AmmoRequired ?? (-1);
	}

	public override Sprite GetIcon()
	{
		return Ability?.Icon;
	}

	public override string GetTitle()
	{
		return Ability?.Name;
	}

	public override string GetDescription()
	{
		return Ability?.ShortenedDescription;
	}

	public override bool HasWeaponAbilityGroup()
	{
		if (Ability == null)
		{
			return false;
		}
		foreach (BlueprintAbilityGroup abilityGroup in Ability.Blueprint.AbilityGroups)
		{
			if (abilityGroup.NameSafe() == "WeaponAttackAbilityGroup")
			{
				return true;
			}
		}
		return false;
	}

	public override bool IsCasting()
	{
		if (base.Unit?.Commands?.Current is UnitUseAbility unitUseAbility)
		{
			BlueprintAbility blueprintAbility = unitUseAbility.Ability?.Blueprint;
			BlueprintAbility blueprintAbility2 = Ability?.Blueprint;
			if (blueprintAbility == null || blueprintAbility2 == null)
			{
				return false;
			}
			if (blueprintAbility == blueprintAbility2 || blueprintAbility.Parent == blueprintAbility2)
			{
				return unitUseAbility.Result == AbstractUnitCommand.ResultType.None;
			}
			return false;
		}
		return false;
	}

	public override object GetContentData()
	{
		return Ability;
	}

	public override void TryShowWarning(Vector3 castPosition)
	{
		base.TryShowWarning(castPosition);
		if (!IsPossibleActive && string.IsNullOrEmpty(base.WarningMessage(castPosition)) && GrenadeBeltHelper.IsStoppedByEmptyBelt(Ability))
		{
			EventBus.RaiseEvent(delegate(IActionBarPartConsumablesHandler h)
			{
				h.HandleNoGrenadesOnBelt(base.Unit);
			});
		}
	}

	protected override string WarningMessage(Vector3 castPosition)
	{
		string text = base.WarningMessage(castPosition);
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		List<UnitFact> list = Ability.Caster.GetOptional<UnitPartForbiddenAbilities>()?.GetGroupLimitationBuffsForbidding(Ability).ToList();
		if (list != null && list.Count > 0)
		{
			return AbilityCasterHasNoFacts.GetCasterRestrictionUIText(Ability.Caster, list.Select((UnitFact f) => f.Blueprint));
		}
		return Ability?.GetUnavailableReason(castPosition);
	}

	public override IEnumerable<AbilityData> GetConvertedAbilityData()
	{
		if (!(Ability != null))
		{
			return base.GetConvertedAbilityData();
		}
		return Ability.GetConversions();
	}

	public override TooltipBaseTemplate GetTooltipTemplate()
	{
		if (!(Ability != null))
		{
			return null;
		}
		return new TooltipTemplateAbility(Ability);
	}

	public override int AmmoCost()
	{
		return Ability?.AmmoRequired ?? 0;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		EntityFactRef<Ability> obj = m_AbilityRef;
		Hash128 val2 = StructHasher<EntityFactRef<Kingmaker.UnitLogic.Abilities.Ability>>.GetHash128(ref obj);
		result.Append(ref val2);
		return result;
	}
}
