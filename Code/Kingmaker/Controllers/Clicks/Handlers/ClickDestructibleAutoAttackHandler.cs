using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.MapObjects;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.Items;
using Kingmaker.UI;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.Utility;
using Kingmaker.View.Mechanics.Destructible;
using Kingmaker.View.Mechanics.Entities;
using Owlcat.Runtime.Core.Utility;
using UniRx;
using UnityEngine;

namespace Kingmaker.Controllers.Clicks.Handlers;

public sealed class ClickDestructibleAutoAttackHandler : IClickEventHandler, IDragClickEventHandler
{
	private readonly struct AutoAttack
	{
		[CanBeNull]
		public readonly AbilityData Ability;

		public readonly bool RangedWeaponMissing;

		public AutoAttack([CanBeNull] AbilityData ability, bool rangedWeaponMissing)
		{
			Ability = ability;
			RangedWeaponMissing = rangedWeaponMissing;
		}
	}

	private const float TargetPriority = 2f;

	private readonly Dictionary<GameObject, AutoAttack> m_FrameCache = new Dictionary<GameObject, AutoAttack>();

	private int m_CachedFrame = -1;

	private ClickGroundHandler m_GroundHandler;

	private ClickGroundHandler GroundHandler => m_GroundHandler ?? (m_GroundHandler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>());

	public PointerMode GetMode()
	{
		return PointerMode.Default;
	}

	public HandlerPriorityResult GetPriority(GameObject gameObject, Vector3 worldPosition)
	{
		AutoAttack autoAttack = GetAutoAttack(gameObject, worldPosition);
		return new HandlerPriorityResult((autoAttack.Ability != null || autoAttack.RangedWeaponMissing) ? 2f : 0f);
	}

	public bool OnClick(GameObject gameObject, Vector3 worldPosition, int button, bool simulate = false, bool muteEvents = false)
	{
		if (button != 0)
		{
			return false;
		}
		if (!TryAutoSelect(gameObject, worldPosition))
		{
			return WarnRangedWeaponMissing(gameObject, worldPosition, simulate);
		}
		ClickWithSelectedAbilityHandler selectedAbilityHandler = Game.Instance.SelectedAbilityHandler;
		if (selectedAbilityHandler.OnClick(gameObject, worldPosition, button, simulate, muteEvents))
		{
			return true;
		}
		if (selectedAbilityHandler.IsAutoSelected)
		{
			Game.Instance.ClickEventsController.ClearPointerMode();
		}
		return false;
	}

	private bool WarnRangedWeaponMissing(GameObject gameObject, Vector3 worldPosition, bool simulate)
	{
		if (!GetAutoAttack(gameObject, worldPosition).RangedWeaponMissing)
		{
			return false;
		}
		if (!simulate)
		{
			UIUtility.SendWarning(LocalizedTexts.Instance.Reasons.RangedWeaponRequired.Text);
		}
		return true;
	}

	public bool OnClick(GameObject gameObject, Vector3 startDrag, Vector3 endDrag)
	{
		return GroundHandler.OnClick(gameObject, startDrag, endDrag);
	}

	public bool OnDrag(GameObject gameObject, Vector3 startDrag, Vector3 endDrag)
	{
		return GroundHandler.OnDrag(gameObject, startDrag, endDrag);
	}

	public bool OnStartDrag(GameObject gameObject, Vector3 startDrag)
	{
		return GroundHandler.OnStartDrag(gameObject, startDrag);
	}

	public bool TryAutoSelect(GameObject gameObject, Vector3 worldPosition)
	{
		AbilityData ability = GetAutoAttack(gameObject, worldPosition).Ability;
		if (ability == null)
		{
			return false;
		}
		ClickWithSelectedAbilityHandler selectedAbilityHandler = Game.Instance.SelectedAbilityHandler;
		if (selectedAbilityHandler.RootAbility != null)
		{
			return selectedAbilityHandler.RootAbility == ability;
		}
		selectedAbilityHandler.SetAutoAbility(ability, gameObject);
		return true;
	}

	public bool IsAutoSelectionValid(Vector3 worldPosition)
	{
		ClickWithSelectedAbilityHandler selectedAbilityHandler = Game.Instance.SelectedAbilityHandler;
		AbilityData ability = GetAutoAttack(selectedAbilityHandler.AutoSelectedOn, worldPosition).Ability;
		if (ability != null)
		{
			return ability == selectedAbilityHandler.RootAbility;
		}
		return false;
	}

	private AutoAttack GetAutoAttack(GameObject gameObject, Vector3 worldPosition)
	{
		if (gameObject == null)
		{
			return default(AutoAttack);
		}
		if (m_CachedFrame != Time.frameCount)
		{
			m_CachedFrame = Time.frameCount;
			m_FrameCache.Clear();
		}
		if (!m_FrameCache.TryGetValue(gameObject, out var value))
		{
			value = FindAutoAttack(gameObject, worldPosition);
			m_FrameCache.Add(gameObject, value);
		}
		return value;
	}

	private static AutoAttack FindAutoAttack(GameObject gameObject, Vector3 worldPosition)
	{
		if (!IsAllowedNow())
		{
			return default(AutoAttack);
		}
		DestructibleEntityView componentNonAlloc = gameObject.GetComponentNonAlloc<DestructibleEntityView>();
		DestructibleEntity destructibleEntity = ObjectExtensions.Or(componentNonAlloc, null)?.Data;
		if (!IsAttackableTarget(componentNonAlloc, destructibleEntity))
		{
			return default(AutoAttack);
		}
		if (componentNonAlloc.GetComponentNonAlloc<DestructibleAttackOnClick>().RangedOnly)
		{
			return FindRangedAttack(gameObject, worldPosition, destructibleEntity);
		}
		BaseUnitEntity caster = UIAccess.SelectionManager?.GetNearestSelectedUnit(destructibleEntity.Position);
		return new AutoAttack(CanAct(caster) ? PickWeaponAttack(caster, gameObject, worldPosition, destructibleEntity, rangedOnly: false) : null, rangedWeaponMissing: false);
	}

	private static AutoAttack FindRangedAttack(GameObject gameObject, Vector3 worldPosition, MechanicEntity target)
	{
		ReactiveCollection<BaseUnitEntity> selectedUnits = Game.Instance.SelectionCharacter.SelectedUnits;
		if (UIAccess.SelectionManager == null || Game.Instance.PlayerInputInCombatController.IsLocked)
		{
			return default(AutoAttack);
		}
		AbilityData ability = null;
		float num = float.MaxValue;
		bool flag = false;
		foreach (BaseUnitEntity item in selectedUnits)
		{
			if (!CanAct(item) || PickWeaponAttack(item, null, default(Vector3), null, rangedOnly: true) == null)
			{
				continue;
			}
			flag = true;
			float num2 = item.DistanceTo(target.Position);
			if (!(num2 >= num))
			{
				AbilityData abilityData = PickWeaponAttack(item, gameObject, worldPosition, target, rangedOnly: true);
				if (!(abilityData == null))
				{
					ability = abilityData;
					num = num2;
				}
			}
		}
		return new AutoAttack(ability, !flag);
	}

	private static bool IsAllowedNow()
	{
		if (!TurnController.IsInTurnBasedCombat() && Game.Instance.CurrentMode != GameModeType.SpaceCombat)
		{
			return !(InteractionHighlightController.Instance?.IsHighlighting ?? false);
		}
		return false;
	}

	private static bool IsAttackableTarget([CanBeNull] DestructibleEntityView view, [CanBeNull] MechanicEntity target)
	{
		if (target != null && target.IsIntactDestructible() && view.GetComponentNonAlloc<DestructibleAttackOnClick>() != null && ClickMapObjectHandler.CheckMapObject(view))
		{
			return !ClickMapObjectHandler.HasAvailableInteractions(view.gameObject);
		}
		return false;
	}

	private static bool CanAct([CanBeNull] BaseUnitEntity caster)
	{
		if (caster != null && caster.IsDirectlyControllable && caster.LifeState.IsConscious && !Game.Instance.PlayerInputInCombatController.IsLocked)
		{
			if (UINetUtility.InLobbyAndPlaying)
			{
				return caster.IsMyNetRole();
			}
			return true;
		}
		return false;
	}

	[CanBeNull]
	public static AbilityData PickWeaponAttack([CanBeNull] BaseUnitEntity caster)
	{
		return PickWeaponAttack(caster, null, default(Vector3), null, rangedOnly: false);
	}

	[CanBeNull]
	private static AbilityData PickWeaponAttack([CanBeNull] BaseUnitEntity caster, [CanBeNull] GameObject gameObject, Vector3 worldPosition, [CanBeNull] MechanicEntity target, bool rangedOnly)
	{
		PartUnitBody partUnitBody = caster?.Body;
		if (partUnitBody == null)
		{
			return null;
		}
		ItemEntityWeapon maybeWeapon = partUnitBody.PrimaryHand.MaybeWeapon;
		ItemEntityWeapon maybeWeapon2 = partUnitBody.SecondaryHand.MaybeWeapon;
		AbilityData abilityData = PickWeaponAttack(maybeWeapon, melee: false, gameObject, worldPosition, target) ?? PickWeaponAttack(maybeWeapon2, melee: false, gameObject, worldPosition, target);
		if (abilityData != null || rangedOnly)
		{
			return abilityData;
		}
		return PickWeaponAttack(maybeWeapon, melee: true, gameObject, worldPosition, target) ?? PickWeaponAttack(maybeWeapon2, melee: true, gameObject, worldPosition, target);
	}

	[CanBeNull]
	private static AbilityData PickWeaponAttack([CanBeNull] ItemEntityWeapon weapon, bool melee, [CanBeNull] GameObject gameObject, Vector3 worldPosition, [CanBeNull] MechanicEntity target)
	{
		if (weapon == null)
		{
			return null;
		}
		foreach (Ability ability in weapon.Abilities)
		{
			AbilityData abilityData = ability?.Data;
			if (!(abilityData == null) && abilityData.IsMelee == melee && IsSimpleWeaponAttack(abilityData) && (target == null || CanAttackNow(abilityData, gameObject, worldPosition, target)))
			{
				return abilityData;
			}
		}
		return null;
	}

	private static bool IsSimpleWeaponAttack(AbilityData ability)
	{
		if (ability.Weapon != null && ability.TargetAnchor == AbilityTargetAnchor.Unit && ability.Blueprint.GetComponent<WarhammerAbilityAttackDelivery>() != null && ability.IsSingleShot && !ability.IsBurstAttack && !ability.IsAOE && !ability.IsScatter && !ability.IsCharge)
		{
			return !ability.IsUltimate;
		}
		return false;
	}

	private static bool CanAttackNow(AbilityData ability, GameObject gameObject, Vector3 worldPosition, MechanicEntity expectedTarget)
	{
		if (!ability.IsAvailable || ability.IsOnCooldown)
		{
			return false;
		}
		Vector3 desiredPosition = Game.Instance.VirtualPositionController.GetDesiredPosition(ability.Caster);
		TargetWrapper target = Game.Instance.SelectedAbilityHandler.GetTarget(gameObject, worldPosition, ability, desiredPosition);
		if (target?.Entity != expectedTarget || !ClickWithSelectedAbilityHandler.IsAcceptedTargetEntity(ability, expectedTarget))
		{
			return false;
		}
		if (!ability.CanTargetFromDesiredPosition(target, out var unavailabilityReason))
		{
			return unavailabilityReason == AbilityData.UnavailabilityReasonType.TargetTooFar;
		}
		return true;
	}
}
