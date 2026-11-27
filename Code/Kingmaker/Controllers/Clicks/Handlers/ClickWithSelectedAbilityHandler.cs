using System;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.WarningNotification;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.GameCommands;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.Settings;
using Kingmaker.UI.InputSystems;
using Kingmaker.UI.Sound;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.UnityExtensions;
using Kingmaker.View.MapObjects;
using Kingmaker.View.Mechanics;
using Newtonsoft.Json;
using Owlcat.Runtime.Core.Utility;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Controllers.Clicks.Handlers;

public class ClickWithSelectedAbilityHandler : IClickEventHandler
{
	public class ReturnToOriginPart : BaseUnitPart, IUnitCommandEndHandler, ISubscriber<IMechanicEntity>, ISubscriber, IHashable
	{
		[JsonProperty(IsReference = false)]
		public Vector3 Origin;

		public void HandleUnitCommandDidEnd(AbstractUnitCommand command)
		{
			if (base.Owner == command.Executor && command.Executor.Commands.Queue.Empty())
			{
				base.Owner.Position = Origin;
				base.Owner.Remove<ReturnToOriginPart>();
			}
		}

		public override Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			Hash128 val = base.GetHash128();
			result.Append(ref val);
			result.Append(ref Origin);
			return result;
		}
	}

	public AbilityData RootAbility { get; private set; }

	public AbilityData Ability { get; private set; }

	public AbilityMultiTargetSelectionHandler MultiTargetHandler { get; } = new AbilityMultiTargetSelectionHandler();


	public bool IsSelected => Ability != null;

	public bool IsAutoSelected { get; private set; }

	[CanBeNull]
	public GameObject AutoSelectedOn { get; private set; }

	public PointerMode GetMode()
	{
		return PointerMode.Ability;
	}

	public HandlerPriorityResult GetPriority(GameObject gameObject, Vector3 worldPosition)
	{
		return new HandlerPriorityResult(GetPriorityInternal(gameObject, worldPosition));
	}

	private float GetPriorityInternal(GameObject gameObject, Vector3 worldPosition)
	{
		if (Ability == null)
		{
			return 0f;
		}
		if (Input.GetMouseButtonUp(1))
		{
			return 1f;
		}
		bool flag = gameObject.IsLayerMask(Layers.WalkableMask);
		if (Ability.TargetAnchor == AbilityTargetAnchor.Point)
		{
			bool flag2 = KeyboardAccess.IsCtrlHold();
			if (!SettingsRoot.Controls.ConvertSnapLogic)
			{
				flag2 = !flag2;
			}
			if (flag2 && !flag)
			{
				return 0f;
			}
		}
		TargetWrapper targetForDesiredPosition = GetTargetForDesiredPosition(gameObject, worldPosition);
		UnitPartPersonalEnemy unitPartPersonalEnemy = targetForDesiredPosition?.Entity?.GetOptional<UnitPartPersonalEnemy>();
		if (unitPartPersonalEnemy != null && !unitPartPersonalEnemy.IsCurrentlyTargetable)
		{
			return 0f;
		}
		if (targetForDesiredPosition?.Entity != null && Ability.CanTargetFromDesiredPosition(targetForDesiredPosition))
		{
			float result = (Ability.CanTargetPoint ? 1f : 0f);
			if (!IsAcceptedTargetEntity(Ability, targetForDesiredPosition.Entity))
			{
				return result;
			}
			return 2f;
		}
		return 1f;
	}

	public static bool IsAcceptedTargetEntity([NotNull] AbilityData ability, [NotNull] MechanicEntity entity)
	{
		bool isDeadOrUnconscious = entity.IsDeadOrUnconscious;
		if (isDeadOrUnconscious && ability.Blueprint.CanCastToAliveTarget())
		{
			return false;
		}
		if (!isDeadOrUnconscious && ability.Blueprint.CanCastToDeadTarget)
		{
			return false;
		}
		if (entity.IsEnemy(ability.Caster) && !ability.CanTargetEnemies)
		{
			return false;
		}
		if (!entity.IsEnemy(ability.Caster) && !ability.CanTargetFriends && !ability.CanRedirectFromTarget(entity) && !entity.IsTargetableCover(ability))
		{
			return false;
		}
		AbilityCanTargetOnlyPetUnits canTargetOnlyPetUnitsComponent = ability.Blueprint.CanTargetOnlyPetUnitsComponent;
		if (canTargetOnlyPetUnitsComponent != null)
		{
			if (canTargetOnlyPetUnitsComponent.Inverted)
			{
				if (entity is BaseUnitEntity { IsPet: not false })
				{
					return false;
				}
			}
			else
			{
				if (!(entity is BaseUnitEntity { IsPet: not false } baseUnitEntity2))
				{
					return false;
				}
				if (canTargetOnlyPetUnitsComponent.CanTargetOnlyOwnersPet && baseUnitEntity2.Master != ability.Caster)
				{
					return false;
				}
			}
		}
		return true;
	}

	public TargetWrapper GetTargetForDesiredPosition(GameObject gameObject, Vector3 worldPosition)
	{
		return GetTarget(gameObject, worldPosition, Ability, Game.Instance.VirtualPositionController.GetDesiredPosition(Ability.Caster));
	}

	[CanBeNull]
	public TargetWrapper GetTarget(GameObject gameObject, Vector3 worldPosition, AbilityData ability, Vector3 casterPosition)
	{
		if (ability == null)
		{
			return null;
		}
		MechanicEntityView obj = ((gameObject != null) ? gameObject.GetComponentNonAlloc<MechanicEntityView>() : null);
		MechanicEntity mechanicEntity = obj.Or(null)?.Data;
		if (obj != null)
		{
			BaseUnitEntity baseUnitEntity = gameObject.GetComponentNonAlloc<MapObjectView>().Or(null)?.Data.GetOptional<InvisibleKittenHolderPart>()?.GetKitten();
			if (baseUnitEntity != null)
			{
				mechanicEntity = baseUnitEntity;
			}
		}
		CustomGridNodeBase nearestNodeXZUnwalkable = worldPosition.GetNearestNodeXZUnwalkable();
		if (mechanicEntity == null)
		{
			mechanicEntity = nearestNodeXZUnwalkable?.GetUnit();
		}
		if (mechanicEntity == null)
		{
			AbilityTargetAnchor targetAnchor = ability.TargetAnchor;
			if (targetAnchor == AbilityTargetAnchor.Unit || targetAnchor == AbilityTargetAnchor.Point)
			{
				mechanicEntity = ResolveCoverTarget(nearestNodeXZUnwalkable, ability);
			}
		}
		switch (ability.TargetAnchor)
		{
		case AbilityTargetAnchor.Owner:
			return ability.Caster;
		case AbilityTargetAnchor.Unit:
			if ((mechanicEntity == null || !mechanicEntity.CanBeAttackedDirectly) && !mechanicEntity.IsTargetableCover(ability))
			{
				return null;
			}
			return new TargetWrapper(mechanicEntity);
		case AbilityTargetAnchor.Point:
		{
			CustomGridNodeBase customGridNodeBase = casterPosition.GetNearestNodeXZUnwalkable();
			if (ability.TryGetCastNodeOverride(customGridNodeBase, out var node))
			{
				customGridNodeBase = node;
			}
			Vector3 vector = worldPosition;
			IAbilityAoEPatternProvider patternSettings = ability.GetPatternSettings();
			bool flag = patternSettings == null && ability.SnapTargetPointToRange;
			if (patternSettings != null || flag)
			{
				CustomGridNodeBase actualCastNode = AoEPatternHelper.GetActualCastNode(ability.Caster, customGridNodeBase, vector, ability.MinRangeCells, ability.RangeCells);
				vector = actualCastNode.Vector3Position;
				if (actualCastNode != nearestNodeXZUnwalkable && (flag || mechanicEntity.IsTargetableCover(ability)))
				{
					mechanicEntity = actualCastNode.GetUnit() ?? ResolveCoverTarget(actualCastNode, ability);
				}
			}
			else
			{
				vector = AoEPatternHelper.GetGridAdjustedPosition(vector, (ability.Caster.CanPassCovers() && ability.CanTargetPointWithDestructibleCovers()) ? ability.Caster : null);
				if (mechanicEntity.IsTargetableCover(ability) && nearestNodeXZUnwalkable != null)
				{
					vector = nearestNodeXZUnwalkable.Vector3Position;
				}
			}
			Vector3 vector2 = vector - customGridNodeBase.Vector3Position;
			Quaternion quaternion = ((vector2 != Vector3.zero) ? Quaternion.LookRotation(vector2) : Quaternion.identity);
			MechanicEntity entity = ((mechanicEntity.IsTargetableCover(ability) || (mechanicEntity != null && mechanicEntity.CanBeAttackedDirectly && (ability.IsCharge || !ability.CanTargetPoint || ability.KeepTargetEntityOnPointCast))) ? mechanicEntity : null);
			return new TargetWrapper(vector, quaternion.eulerAngles.y, entity);
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	[CanBeNull]
	private static MechanicEntity ResolveCoverTarget([CanBeNull] CustomGridNodeBase node, [CanBeNull] AbilityData ability)
	{
		DestructibleEntity destructibleCover = node.GetDestructibleCover();
		if (!destructibleCover.IsTargetableCover(ability))
		{
			return null;
		}
		return destructibleCover;
	}

	public bool OnClick(GameObject gameObject, Vector3 worldPosition, int button, bool simulate = false, bool muteEvents = false)
	{
		if (Ability == null)
		{
			return false;
		}
		Vector3 desiredPosition = Game.Instance.VirtualPositionController.GetDesiredPosition(Ability.Caster);
		TargetWrapper target = GetTarget(gameObject, worldPosition, Ability, desiredPosition);
		if (ShouldHandleAbilityCastFail(target, out var unavailabilityReason))
		{
			if (unavailabilityReason.HasValue)
			{
				string restrictionText = Ability.GetUnavailabilityReasonString(unavailabilityReason.Value, desiredPosition, target);
				EventBus.RaiseEvent(delegate(IWarningNotificationUIHandler h)
				{
					h.HandleWarning(restrictionText, addToLog: false, WarningNotificationFormat.Attention);
				});
				EventBus.RaiseEvent(delegate(IClickActionHandler h)
				{
					h.OnAbilityCastRefused(Ability, target, null);
				});
				UISounds.Instance.Sounds.Combat.CombatGridCantPerformActionClick.Play();
				return false;
			}
			IAbilityTargetRestriction failedRestriction = null;
			IAbilityTargetRestriction[] targetRestrictions = Ability.Blueprint.TargetRestrictions;
			foreach (IAbilityTargetRestriction abilityTargetRestriction in targetRestrictions)
			{
				if (!abilityTargetRestriction.IsTargetRestrictionPassed(Ability, target, Ability.Caster.Position))
				{
					failedRestriction = abilityTargetRestriction;
					string restrictionText = abilityTargetRestriction.GetAbilityTargetRestrictionUIText(Ability, target, desiredPosition);
					if (restrictionText.IsNullOrEmpty())
					{
						restrictionText = BlueprintRoot.Instance.LocalizedTexts.Reasons.UnavailableGeneric;
					}
					EventBus.RaiseEvent(delegate(IWarningNotificationUIHandler h)
					{
						h.HandleWarning(restrictionText, addToLog: false, WarningNotificationFormat.Attention);
					});
					break;
				}
			}
			EventBus.RaiseEvent(delegate(IClickActionHandler h)
			{
				h.OnAbilityCastRefused(Ability, target, failedRestriction);
			});
			UISounds.Instance.Sounds.Combat.CombatGridCantPerformActionClick.Play();
			return false;
		}
		AbilityData abilityData = MultiTargetHandler.AddTarget(target);
		if (abilityData != null)
		{
			SetCurrentTargetAbility(abilityData);
			UISounds.Instance.Sounds.Combat.CombatGridConfirmActionClick.Play();
			return true;
		}
		bool shouldApproach = unavailabilityReason == AbilityData.UnavailabilityReasonType.TargetTooFar;
		UnitCommandsRunner.TryUnitUseAbility(RootAbility, MultiTargetHandler.Targets[0], shouldApproach);
		UISounds.Instance.Sounds.Combat.CombatGridConfirmActionClick.Play();
		Game.Instance.GameCommandQueue.ClearPointerMode();
		return true;
	}

	private bool ShouldHandleAbilityCastFail(TargetWrapper target, out AbilityData.UnavailabilityReasonType? unavailabilityReason)
	{
		unavailabilityReason = null;
		if (target == null)
		{
			if (!Ability.CanTargetPoint)
			{
				unavailabilityReason = AbilityData.UnavailabilityReasonType.NullTarget;
				return true;
			}
			return true;
		}
		bool flag = Ability.CanTargetFromDesiredPosition(target, out unavailabilityReason);
		if (unavailabilityReason == AbilityData.UnavailabilityReasonType.TargetTooFar && !Game.Instance.Player.IsInCombat)
		{
			return false;
		}
		return !flag;
	}

	public void SetAbility([NotNull] AbilityData ability)
	{
		if (IsAutoSelected)
		{
			bool num = ability == RootAbility;
			ResetAutoSelection();
			if (num)
			{
				SetCurrentTargetAbility(Ability);
				return;
			}
		}
		SelectAbility(ability);
	}

	private void SelectAbility([NotNull] AbilityData ability)
	{
		if (RootAbility != null)
		{
			if (ability == RootAbility)
			{
				Game.Instance.ClickEventsController.ClearPointerMode();
				return;
			}
			DropAbility();
		}
		Game.Instance.ClickEventsController.SetPointerMode(PointerMode.Ability);
		RootAbility = ability;
		MultiTargetHandler.OnRootAbilitySelected(ability);
		SetCurrentTargetAbility(MultiTargetHandler.GetAbilityForNextTarget());
	}

	private void SetCurrentTargetAbility(AbilityData abilityData)
	{
		Ability = abilityData;
		EventBus.RaiseEvent(delegate(IAbilityTargetSelectionUIHandler h)
		{
			h.HandleAbilityTargetSelectionStart(Ability);
		});
	}

	public void SetAutoAbility([NotNull] AbilityData ability, [NotNull] GameObject hoveredObject)
	{
		if (RootAbility != null)
		{
			DropAbility();
		}
		IsAutoSelected = true;
		AutoSelectedOn = hoveredObject;
		SelectAbility(ability);
	}

	private void ResetAutoSelection()
	{
		IsAutoSelected = false;
		AutoSelectedOn = null;
	}

	public void DropAbility()
	{
		ResetAutoSelection();
		if (!(RootAbility == null))
		{
			AbilityData rootAbility = (Ability = null);
			RootAbility = rootAbility;
			MultiTargetHandler.OnRootAbilitySelected(null);
			EventBus.RaiseEvent(delegate(IAbilityTargetSelectionUIHandler h)
			{
				h.HandleAbilityTargetSelectionEnd(Ability);
			});
		}
	}
}
