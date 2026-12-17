using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Designers;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.EventConditionActionSystem.ContextData;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.RuleSystem.Rules.Starships;
using Kingmaker.UI.SurfaceCombatHUD;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Abilities.Components.ProjectileAttack;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.UnitLogic.Mechanics.Damage;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.StatefulRandom;
using Owlcat.Runtime.Core.Logging;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;
using UnityEngine.Pool;
using Warhammer.SpaceCombat.StarshipLogic.Abilities;
using Warhammer.SpaceCombat.StarshipLogic.Weapon;

namespace Kingmaker.UnitLogic.Abilities;

public static class AbilityDataHelper
{
	private const int MaxCastSpellPredictionDepth = 1;

	private const int MaxDeliveredAbilityDepth = 4;

	public static bool HasIsAllyCondition(this ConditionsChecker conditionsChecker)
	{
		if (conditionsChecker.HasConditions)
		{
			Condition[] conditions = conditionsChecker.Conditions;
			for (int i = 0; i < conditions.Length; i++)
			{
				if (conditions[i] is ContextConditionIsAlly)
				{
					return true;
				}
			}
		}
		return false;
	}

	public static bool IsValidTargetForAttack(this AbilityData ability, MechanicEntity target)
	{
		if (target.GetHealthOptional() == null)
		{
			return false;
		}
		PartLifeState lifeStateOptional = target.GetLifeStateOptional();
		bool flag = lifeStateOptional == null || lifeStateOptional.IsConscious;
		if ((flag && !ability.Blueprint.CanCastToAliveTarget()) || (!flag && !ability.Blueprint.CanCastToDeadTarget))
		{
			return false;
		}
		AbilityCanTargetOnlyPetUnits canTargetOnlyPetUnitsComponent = ability.Blueprint.CanTargetOnlyPetUnitsComponent;
		if (canTargetOnlyPetUnitsComponent != null)
		{
			if (canTargetOnlyPetUnitsComponent.Inverted)
			{
				if (target is BaseUnitEntity { IsPet: not false })
				{
					return false;
				}
			}
			else
			{
				if (!(target is BaseUnitEntity { IsPet: not false } baseUnitEntity2))
				{
					return false;
				}
				if (canTargetOnlyPetUnitsComponent.CanTargetOnlyOwnersPet && baseUnitEntity2.Master != ability.Caster)
				{
					return false;
				}
			}
		}
		MechanicEntity caster = ability.Caster;
		if (caster != null && caster.IsAttackingGreenNPC(target))
		{
			return false;
		}
		if (AbstractUnitCommand.CommandTargetUntargetable(ability.Caster, target))
		{
			return false;
		}
		return true;
	}

	public static bool IsPatternRestrictionPassed(this AbilityData abilityData, TargetWrapper target, out AbilityData.UnavailabilityReasonType unavailabilityReason)
	{
		unavailabilityReason = AbilityData.UnavailabilityReasonType.None;
		return abilityData.Blueprint?.GetComponent<IAbilityPatternRestriction>()?.IsPatternRestrictionPassed(abilityData, abilityData.Caster, target, out unavailabilityReason) ?? true;
	}

	public static ReadonlyList<CustomGridNodeBase> GetSingleShotAffectedNodes(this AbilityData ability, TargetWrapper target)
	{
		if (ability.Blueprint.AttackType != AttackAbilityType.SingleShot || target?.Entity == null)
		{
			return TempList.Get<CustomGridNodeBase>();
		}
		return AbilityProjectileAttack.GetSingleShotAffectedNodes(ability, target.Entity).Nodes;
	}

	public static bool IsChainLighting(this AbilityData ability)
	{
		return ability.Blueprint.GetComponent<AbilityDeliverChain>() != null;
	}

	public static bool DeliversAttackPerTarget(this AbilityData ability)
	{
		foreach (AbilityEffectRunAction component in ability.Blueprint.GetComponents<AbilityEffectRunAction>())
		{
			if (PerformsWeaponAttack(component.Actions))
			{
				return true;
			}
		}
		return false;
	}

	private static bool PerformsWeaponAttack(ActionList actions)
	{
		GameAction[] actions2 = actions.Actions;
		foreach (GameAction gameAction in actions2)
		{
			if (gameAction is WarhammerContextActionPerformAttack)
			{
				return true;
			}
			if (gameAction is Conditional conditional && (PerformsWeaponAttack(conditional.IfTrue) || PerformsWeaponAttack(conditional.IfFalse)))
			{
				return true;
			}
		}
		return false;
	}

	public static HashSet<CustomGridNodeBase> GetChainLightingTargets(this AbilityData ability, TargetWrapper target)
	{
		if (ability?.Caster == null)
		{
			return TempHashSet.Get<CustomGridNodeBase>();
		}
		MechanicEntity mechanicEntity = target?.Entity;
		if (mechanicEntity == null || mechanicEntity.HasAbilityImmunity(ability.Blueprint))
		{
			return TempHashSet.Get<CustomGridNodeBase>();
		}
		AbilityDeliverChain component = ability.Blueprint.GetComponent<AbilityDeliverChain>();
		if (component == null)
		{
			return TempHashSet.Get<CustomGridNodeBase>();
		}
		HashSet<MechanicEntity> hashSet = new HashSet<MechanicEntity> { mechanicEntity };
		int num = component.TargetsCount.Calculate(ability.CreateExecutionContext(target));
		int num2 = 0;
		while (num2 < num)
		{
			num2++;
			if (num2 >= num)
			{
				continue;
			}
			mechanicEntity = SelectNextTarget(ability, component, target, hashSet);
			if (mechanicEntity != null)
			{
				hashSet.Add(mechanicEntity);
				if (mechanicEntity.HasAbilityImmunity(ability.Blueprint))
				{
					break;
				}
			}
		}
		return hashSet.SelectMany((MechanicEntity u) => u.GetOccupiedNodes()).ToTempHashSet();
	}

	public static PartAbilityPredictionForAreaEffect TryGetPatternDataFromAreaEffect(this AbilityData abilityData)
	{
		return abilityData.Caster.GetPartAbilityPredictionForAreaEffectOptional();
	}

	private static BaseUnitEntity SelectNextTarget(AbilityData abilityData, AbilityDeliverChain chainComponent, TargetWrapper originalTarget, HashSet<MechanicEntity> usedTargets)
	{
		Vector3 point = originalTarget.Point;
		float num = float.MaxValue;
		BaseUnitEntity result = null;
		foreach (BaseUnitEntity allBaseUnit in Game.Instance.State.AllBaseUnits)
		{
			if (abilityData.IsValidTargetForAttack(allBaseUnit))
			{
				float num2 = allBaseUnit.DistanceToInCells(point);
				if (CheckTarget(abilityData, chainComponent, allBaseUnit) && num2 <= (float)chainComponent.Radius && !usedTargets.Contains(allBaseUnit) && num2 < num)
				{
					num = num2;
					result = allBaseUnit;
				}
			}
		}
		return result;
	}

	private static bool CheckTarget(AbilityData abilityData, AbilityDeliverChain chainComponent, BaseUnitEntity unit)
	{
		if (abilityData.Caster == null)
		{
			return false;
		}
		if (unit.LifeState.IsDead && !chainComponent.TargetDead)
		{
			return false;
		}
		if ((chainComponent.TargetType == TargetType.Enemy && !abilityData.Caster.IsEnemy(unit)) || (chainComponent.TargetType == TargetType.Ally && abilityData.Caster.IsEnemy(unit)))
		{
			return false;
		}
		return true;
	}

	public static HealPredictionData GetHealPrediction(this AbilityData ability, MechanicEntity target)
	{
		AbilityEffectRunAction component = ability.Blueprint.GetComponent<AbilityEffectRunAction>();
		if (component == null)
		{
			return null;
		}
		try
		{
			return GetActionsHeal(ability, null, component.Actions, target);
		}
		catch (Exception ex)
		{
			LogChannel.Default.Error(ex);
		}
		return null;
	}

	private static HealPredictionData GetActionsHeal(AbilityData ability, [CanBeNull] AbilityExecutionContext context, ActionList actions, MechanicEntity target)
	{
		HealPredictionData healPredictionData = null;
		GameAction[] actions2 = actions.Actions;
		foreach (GameAction action in actions2)
		{
			if (context == null)
			{
				context = ability.CreateExecutionContext(target, ability.Caster.Position);
			}
			HealPredictionData healPredictionData2 = null;
			healPredictionData2 = TryGetHealPredictionFromAction(ability, context, target, action);
			if (healPredictionData2 != null)
			{
				if (healPredictionData == null)
				{
					healPredictionData = new HealPredictionData();
				}
				healPredictionData += healPredictionData2;
			}
		}
		return healPredictionData;
	}

	private static HealPredictionData TryGetHealPredictionFromAction(AbilityData ability, AbilityExecutionContext context, MechanicEntity target, GameAction action)
	{
		if (action is Conditional conditional)
		{
			bool flag = false;
			using (context.GetDataScope(target.ToITargetWrapper()))
			{
				flag = conditional.ConditionsChecker.Check();
			}
			if (!flag)
			{
				return GetActionsHeal(ability, context, conditional.IfFalse, target);
			}
			return GetActionsHeal(ability, context, conditional.IfTrue, target);
		}
		if (action is ContextActionHealTarget contextActionHealTarget)
		{
			return contextActionHealTarget.GetHealPrediction(context, target);
		}
		return null;
	}

	public static bool DeliversWeaponAttackTo([NotNull] this AbilityData ability, [CanBeNull] MechanicEntity target)
	{
		WarhammerAbilityAttackDelivery component = ability.Blueprint.GetComponent<WarhammerAbilityAttackDelivery>();
		if (component == null)
		{
			return false;
		}
		bool num = component.WeaponAttack != 0 && ability.Weapon != null;
		bool flag = !component.IsPattern || component.PatternProvider.CanTargetDueToType(ability.Caster, target);
		return num && flag;
	}

	public static bool CanTargetCovers([CanBeNull] this AbilityData ability)
	{
		if (ability != null && ReachesNonUnitTargets(ability))
		{
			return ability.IsDamaging();
		}
		return false;
	}

	private static bool ReachesNonUnitTargets(AbilityData ability)
	{
		if (!HasWeaponAttack(ability))
		{
			AbilitySelectTarget component = ability.Blueprint.GetComponent<AbilitySelectTarget>();
			return component == null || component.IncludesNonUnitTargets;
		}
		return true;
	}

	public static bool IsIntactDestructible([CanBeNull] this MechanicEntity entity)
	{
		if (entity is DestructibleEntity)
		{
			PartHealth healthOptional = entity.GetHealthOptional();
			if (healthOptional != null)
			{
				return healthOptional.HitPointsLeft > 0;
			}
			return false;
		}
		return false;
	}

	public static bool IsIntactCover([CanBeNull] this MechanicEntity entity)
	{
		if (entity is CoverEntity || entity is ThinCoverEntity)
		{
			return entity.IsIntactDestructible();
		}
		return false;
	}

	[CanBeNull]
	public static MechanicEntity GetIntactCover([CanBeNull] this CustomGridNodeBase node)
	{
		DestructibleEntity destructibleEntity = node?.GetDestructibleCover();
		if (destructibleEntity == null || !destructibleEntity.IsIntactCover())
		{
			return null;
		}
		return destructibleEntity;
	}

	public static bool IsTargetableCover([CanBeNull] this MechanicEntity entity, [CanBeNull] AbilityData ability)
	{
		if (entity.IsIntactCover())
		{
			return ability.CanTargetCovers();
		}
		return false;
	}

	public static bool IsCoverUnderCursor([CanBeNull] this MechanicEntity entity, [CanBeNull] AbilityData ability, Vector3 cursorPosition)
	{
		if (!entity.IsTargetableCover(ability))
		{
			return false;
		}
		CustomGridNodeBase nearestNodeXZUnwalkable = cursorPosition.GetNearestNodeXZUnwalkable();
		if (nearestNodeXZUnwalkable != null)
		{
			return entity.GetOccupiedNodes().Contains(nearestNodeXZUnwalkable);
		}
		return false;
	}

	public static bool IsDamaging([CanBeNull] this AbilityData ability)
	{
		if (ability != null)
		{
			if (!HasWeaponAttack(ability))
			{
				return HasDamagingEffect(ability.Blueprint, 0);
			}
			return true;
		}
		return false;
	}

	private static bool HasWeaponAttack(AbilityData ability)
	{
		if (HasWeaponDelivery(ability.Blueprint))
		{
			return ability.Weapon != null;
		}
		return false;
	}

	private static bool HasWeaponDelivery([CanBeNull] BlueprintAbility blueprint)
	{
		WarhammerAbilityAttackDelivery component = blueprint.GetComponent<WarhammerAbilityAttackDelivery>();
		if (component != null)
		{
			return component.WeaponAttack != WarhammerAbilityAttackDelivery.WeaponAttackType.None;
		}
		return false;
	}

	private static bool HasDamagingEffect([CanBeNull] BlueprintAbility blueprint, int deliveryDepth)
	{
		if (blueprint == null)
		{
			return false;
		}
		if (deliveryDepth > 0 && HasWeaponDelivery(blueprint))
		{
			return true;
		}
		if (blueprint.GetComponent<AbilityMeleeBurst>() != null)
		{
			return true;
		}
		foreach (AbilityEffectRunAction component in blueprint.GetComponents<AbilityEffectRunAction>())
		{
			if (HasDamagingAction(component.Actions, deliveryDepth))
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasDamagingAction([CanBeNull] ActionList actions, int deliveryDepth)
	{
		if (actions == null)
		{
			return false;
		}
		GameAction[] actions2 = actions.Actions;
		foreach (GameAction gameAction in actions2)
		{
			if (gameAction is IDamagePredictingAction || ((gameAction is Conditional conditional) ? (HasDamagingAction(conditional.IfTrue, deliveryDepth) || HasDamagingAction(conditional.IfFalse, deliveryDepth)) : ((gameAction is ContextActionSavingThrow contextActionSavingThrow) ? HasDamagingAction(contextActionSavingThrow.Actions, deliveryDepth) : ((gameAction is ContextActionConditionalSaved contextActionConditionalSaved) ? (HasDamagingAction(contextActionConditionalSaved.Failed, deliveryDepth) || HasDamagingAction(contextActionConditionalSaved.Succeed, deliveryDepth)) : (gameAction is ContextActionDeliverAbilityEffect contextActionDeliverAbilityEffect && deliveryDepth < 4 && HasDamagingEffect(contextActionDeliverAbilityEffect.Ability, deliveryDepth + 1))))))
			{
				return true;
			}
		}
		return false;
	}

	public static DamagePredictionData GetDamagePrediction(this AbilityData ability, [CanBeNull] MechanicEntity target, Vector3 casterPosition, AbilityExecutionContext context = null, [CanBeNull] DamageData overpenetrationDamage = null, int damagePercent = 100)
	{
		using (ContextData<DisableStatefulRandomContext>.Request())
		{
			using (context?.GetDataScope())
			{
				DamagePredictionData damagePredictionData = new DamagePredictionData
				{
					MinDamage = 0,
					MaxDamage = 0,
					Penetration = 0
				};
				DamageData weaponDamageData = null;
				bool flag = false;
				if (target is StarshipEntity && (ability.StarshipWeapon != null || (bool)ability.Blueprint.GetComponent<AbilityCustomStarshipRam>()))
				{
					return GetStarshipDamagePrediction(target as StarshipEntity, casterPosition, ability, ability.StarshipWeapon).resultDamage;
				}
				if (ability.DeliversWeaponAttackTo(target))
				{
					bool flag2 = Rulebook.Trigger(new RuleCalculateHitChances(ability.Caster, target, ability, 0)).RighteousFuryChanceRule.ResultChance >= 100;
					int enemyTargetCountInPattern = GetEnemyTargetCountInPattern(ability);
					using (ContextData<EnemyTargetsInPatternData>.Request().Setup(enemyTargetCountInPattern))
					{
						MechanicEntity caster = ability.Caster;
						OverpenetrationData? overpenetrationData = ((overpenetrationDamage != null) ? new OverpenetrationData?(new OverpenetrationData(overpenetrationDamage)) : null);
						bool forceCrit = flag2;
						bool calculatedOverpenetration = overpenetrationDamage != null;
						DamageData resultDamage = new CalculateDamageParams(caster, target, ability, null, null, null, null, overpenetrationData, forceCrit, calculatedOverpenetration, doNotUseCrModifier: false, unmodifiable: false, ignoreDamageTypeArmorReduction: false, damagePercent).Trigger().ResultDamage;
						if (resultDamage == null)
						{
							Debug.LogError("Weapon calculate damage is broken: RuleCalculateDamage == NULL");
							return null;
						}
						weaponDamageData = resultDamage;
						flag = IsDamageNullifyGuaranteed(ability, target, resultDamage);
						DamagePredictionData damagePredictionData2 = new DamagePredictionData
						{
							MinDamage = ((!flag) ? resultDamage.MinValue : 0),
							MaxDamage = ((!flag) ? resultDamage.MaxValue : 0),
							Penetration = resultDamage.Penetration.Value
						};
						damagePredictionData += damagePredictionData2;
					}
				}
				else if (ability.Blueprint.GetComponent<AbilityMeleeBurst>() != null)
				{
					bool flag3 = Rulebook.Trigger(new RuleCalculateHitChances(ability.Caster, target, ability, 0)).RighteousFuryChanceRule.ResultChance >= 100;
					int enemyTargetCountInPattern2 = GetEnemyTargetCountInPattern(ability);
					using (ContextData<EnemyTargetsInPatternData>.Request().Setup(enemyTargetCountInPattern2))
					{
						MechanicEntity caster2 = ability.Caster;
						bool forceCrit = flag3;
						DamageData resultDamage2 = new CalculateDamageParams(caster2, target, ability, null, null, null, null, null, forceCrit).Trigger().ResultDamage;
						if (resultDamage2 == null)
						{
							Debug.LogError("Weapon calculate damage is broken: RuleCalculateDamage == NULL");
							return null;
						}
						int rateOfFire = ability.Blueprint.GetComponent<AbilityMeleeBurst>().GetRateOfFire(ability.CreateExecutionContext(target));
						bool flag4 = IsDamageNullifyGuaranteed(ability, target, resultDamage2);
						DamagePredictionData damagePredictionData3 = new DamagePredictionData
						{
							MinDamage = ((!flag4) ? (resultDamage2.MinValue * rateOfFire) : 0),
							MaxDamage = ((!flag4) ? (resultDamage2.MaxValue * rateOfFire) : 0),
							Penetration = resultDamage2.Penetration.Value
						};
						damagePredictionData += damagePredictionData3;
					}
				}
				foreach (AbilityEffectRunAction component in ability.Blueprint.GetComponents<AbilityEffectRunAction>())
				{
					try
					{
						DamagePredictionData actionsDamage = GetActionsDamage(ability, component.Actions, context, casterPosition, target ?? Game.Instance.DefaultUnit);
						damagePredictionData += actionsDamage;
					}
					catch (Exception ex)
					{
						LogChannel.Default.Error(ex);
					}
				}
				if (damagePredictionData.MaxDamage == 0 && !flag)
				{
					return null;
				}
				damagePredictionData.WeaponDamageData = weaponDamageData;
				return damagePredictionData;
			}
		}
	}

	public static bool IsDamageNullifyGuaranteed([NotNull] AbilityData ability, [CanBeNull] MechanicEntity target, [NotNull] DamageData damage)
	{
		if (target == null)
		{
			return false;
		}
		return Rulebook.Trigger(new RuleCalculateDamageNullifyChance(ability.Caster, target, damage, ability)).IsNullifyGuaranteed;
	}

	private static int GetEnemyTargetCountInPattern(AbilityData abilityData)
	{
		if (abilityData == null)
		{
			return 0;
		}
		Game instance = Game.Instance;
		if (instance != null)
		{
			PointerController clickEventsController = instance.ClickEventsController;
			if (clickEventsController != null)
			{
				ClickWithSelectedAbilityHandler selectedAbilityHandler = instance.SelectedAbilityHandler;
				if (selectedAbilityHandler != null)
				{
					TargetWrapper target = selectedAbilityHandler.GetTarget(clickEventsController.PointerOn, clickEventsController.WorldPosition, abilityData, abilityData.Caster.Position);
					target = ((target != null) ? target : ((TargetWrapper)clickEventsController.WorldPosition));
					OrientedPatternData pattern = abilityData.GetPattern(target, abilityData.Caster.Position);
					int num = 0;
					{
						foreach (CustomGridNodeBase node in pattern.Nodes)
						{
							BaseUnitEntity unit = node.GetUnit();
							if (unit != null && unit != abilityData.Caster && !unit.IsAlly(abilityData.Caster))
							{
								num++;
							}
						}
						return num;
					}
				}
			}
		}
		return 0;
	}

	public static (DamagePredictionData resultDamage, ShieldDamageData resultShields) GetStarshipDamagePrediction(StarshipEntity target, Vector3 casterPosition, AbilityData ability, ItemEntityStarshipWeapon weapon)
	{
		DamagePredictionData damagePredictionData = new DamagePredictionData();
		DamagePredictionData damagePredictionData2 = new DamagePredictionData();
		ShieldDamageData shieldDamageData = new ShieldDamageData();
		ShieldDamageData shieldDamageData2 = new ShieldDamageData();
		StarshipEntity starship = ability.Caster as StarshipEntity;
		AbilityCustomStarshipRam component = ability.Blueprint.GetComponent<AbilityCustomStarshipRam>();
		RuleStarshipCalculateHitChances hitChanceRule;
		RuleStarshipCalculateHitLocation hitLocationRule;
		int defaultInstances;
		if (component != null)
		{
			AbilityCustomStarshipRam.RamDamagePrediction ramDamagePrediction = new AbilityCustomStarshipRam.RamDamagePrediction();
			component.EvaluateRamPrediction(starship, casterPosition, target, ramDamagePrediction);
			damagePredictionData = ramDamagePrediction.targetDamage;
			shieldDamageData = ramDamagePrediction.targetShields;
		}
		else
		{
			hitChanceRule = Rulebook.Trigger(new RuleStarshipCalculateHitChances(starship, target, ability.StarshipWeapon));
			hitLocationRule = Rulebook.Trigger(new RuleStarshipCalculateHitLocation(starship, target));
			defaultInstances = weapon.Blueprint.DamageInstances;
			SingleRun(-20, damagePredictionData2, shieldDamageData2);
			SingleRun(20 + hitChanceRule.ResultCritChance / 2, damagePredictionData, shieldDamageData);
			damagePredictionData.MinDamage = damagePredictionData2.MinDamage;
			shieldDamageData.MinDamage = shieldDamageData2.MinDamage;
		}
		return (resultDamage: damagePredictionData, resultShields: shieldDamageData);
		void SingleRun(int delta, DamagePredictionData resultDamage, ShieldDamageData resultShields)
		{
			RuleStarshipPerformAttack[] array = new RuleStarshipPerformAttack[Math.Clamp((defaultInstances * hitChanceRule.ResultHitChance * (100 + delta) / 100 + 50) / 100, 0, defaultInstances * 3 / 2)];
			RuleStarshipPerformAttack ruleStarshipPerformAttack = null;
			RuleStarshipPerformAttack ruleStarshipPerformAttack2 = null;
			for (int i = 0; i < array.Length; i++)
			{
				RuleStarshipPerformAttack ruleStarshipPerformAttack3 = (array[i] = new RuleStarshipPerformAttack(starship, target, ability, ability.StarshipWeapon, hitLocationRule));
				if (ruleStarshipPerformAttack == null)
				{
					ruleStarshipPerformAttack = ruleStarshipPerformAttack3;
				}
				ruleStarshipPerformAttack3.FirstAttackInBurst = ruleStarshipPerformAttack;
				if (ruleStarshipPerformAttack2 != null)
				{
					ruleStarshipPerformAttack2.NextAttackInBurst = ruleStarshipPerformAttack3;
				}
				ruleStarshipPerformAttack2 = ruleStarshipPerformAttack3;
			}
			RuleStarshipPerformAttack[] array2 = array;
			foreach (RuleStarshipPerformAttack obj in array2)
			{
				obj.EvaluatePrediction();
				RuleStarshipCalculateDamageForTarget calculateDamageRule = obj.CalculateDamageRule;
				if (calculateDamageRule != null)
				{
					resultDamage.MinDamage += calculateDamageRule.ResultMinDamage;
					resultDamage.MaxDamage += calculateDamageRule.ResultMaxDamage;
				}
				RuleStarshipRollShieldAbsorption shieldAbsorptionRollRule = obj.ShieldAbsorptionRollRule;
				if (shieldAbsorptionRollRule != null)
				{
					resultShields.MinDamage += shieldAbsorptionRollRule.ResultAbsorbedOnFail;
					resultShields.MaxDamage += shieldAbsorptionRollRule.ResultAbsorbedDamage;
				}
				if (obj.NextAttackInBurst == null && shieldAbsorptionRollRule != null)
				{
					resultShields.CurrentShield = shieldAbsorptionRollRule.ResultShields;
					resultShields.MaxShield = shieldAbsorptionRollRule.ResultMaxShields;
				}
			}
		}
	}

	public static int GetShipHitChancePrediction(this AbilityData ability, [CanBeNull] StarshipEntity caster, [CanBeNull] StarshipEntity target)
	{
		if (caster == null || target == null || ability.StarshipWeapon == null)
		{
			return 0;
		}
		return new RuleStarshipCalculateHitChances(caster, target, ability.StarshipWeapon).ResultHitChance;
	}

	private static DamagePredictionData GetActionsDamage([NotNull] AbilityData ability, [NotNull] ActionList actions, [CanBeNull] AbilityExecutionContext context, Vector3 casterPosition, [NotNull] TargetWrapper target)
	{
		DamagePredictionData damagePredictionData = null;
		GameAction[] actions2 = actions.Actions;
		foreach (GameAction gameAction in actions2)
		{
			DamagePredictionData damagePredictionData2 = null;
			if (gameAction is Conditional conditional)
			{
				if (context == null)
				{
					context = ability.CreateExecutionContext(target, casterPosition);
				}
				using (ContextData<MechanicsContext.Data>.Request().Setup(context, target))
				{
					bool flag = false;
					using (context.GetDataScope(target))
					{
						flag = conditional.ConditionsChecker.Check();
					}
					damagePredictionData2 = (flag ? GetActionsDamage(ability, conditional.IfTrue, context, casterPosition, target) : GetActionsDamage(ability, conditional.IfFalse, context, casterPosition, target));
				}
			}
			else if (gameAction is ContextActionSavingThrow contextActionSavingThrow)
			{
				if (context == null)
				{
					context = ability.CreateExecutionContext(target, casterPosition);
				}
				using (ContextData<MechanicsContext.Data>.Request().Setup(context, target))
				{
					DamagePredictionData actionsDamage;
					using (ContextData<SavingThrowData>.Request().Setup(new RulePerformSavingThrow(target.Entity, contextActionSavingThrow.Type, 0, ability.Caster)))
					{
						actionsDamage = GetActionsDamage(ability, contextActionSavingThrow.Actions, context, casterPosition, target);
					}
					DamagePredictionData actionsDamage2;
					using (ContextData<SavingThrowData>.Request().Setup(new RulePerformSavingThrow(target.Entity, contextActionSavingThrow.Type, 100, ability.Caster)))
					{
						actionsDamage2 = GetActionsDamage(ability, contextActionSavingThrow.Actions, context, casterPosition, target);
					}
					damagePredictionData2 = DamagePredictionData.Merge(actionsDamage, actionsDamage2);
				}
			}
			else if (gameAction is ContextActionConditionalSaved contextActionConditionalSaved)
			{
				if (context == null)
				{
					context = ability.CreateExecutionContext(target, casterPosition);
				}
				using (ContextData<MechanicsContext.Data>.Request().Setup(context, target))
				{
					DamagePredictionData actionsDamage3 = GetActionsDamage(ability, contextActionConditionalSaved.Failed, context, casterPosition, target);
					DamagePredictionData actionsDamage4 = GetActionsDamage(ability, contextActionConditionalSaved.Succeed, context, casterPosition, target);
					damagePredictionData2 = DamagePredictionData.Merge(actionsDamage3, actionsDamage4);
				}
			}
			else if (gameAction is IDamagePredictingAction damagePredictingAction)
			{
				if (context == null)
				{
					context = ability.CreateExecutionContext(target, casterPosition);
				}
				using (ContextData<MechanicsContext.Data>.Request().Setup(context, target))
				{
					damagePredictionData2 = damagePredictingAction.GetDamagePrediction(context, target.Entity, casterPosition);
				}
			}
			else if (gameAction is ContextActionDeliverAbilityEffect { Ability: not null } contextActionDeliverAbilityEffect)
			{
				damagePredictionData2 = new AbilityData(contextActionDeliverAbilityEffect.Ability, ability.Caster).GetDamagePrediction(target.Entity, casterPosition);
			}
			if (damagePredictionData2 != null)
			{
				if (damagePredictionData == null)
				{
					damagePredictionData = new DamagePredictionData();
				}
				damagePredictionData += damagePredictionData2;
			}
		}
		return damagePredictionData;
	}

	public static void GatherAffectedTargetsData(this AbilityData ability, in OrientedPatternData pattern, Vector3 casterPosition, [CanBeNull] TargetWrapper clickedTarget, in List<AbilityTargetUIData> listToFill, [CanBeNull] MechanicEntity targetEntity = null)
	{
		if (clickedTarget == null)
		{
			return;
		}
		AbilityExecutionContext context = ability.CreateExecutionContext(clickedTarget);
		OverpenetrationUIData overpenetrationUIData = default(OverpenetrationUIData);
		overpenetrationUIData.CountOverpenetration = false;
		overpenetrationUIData.OverpenetrationDamagePercent = 100;
		overpenetrationUIData.OverpenetrationHitChance = 100f;
		OverpenetrationUIData overpenetrationData = overpenetrationUIData;
		int sidePatternDamagePercent = AoEPatternHelper.GetSidePatternDamagePercent(ability);
		HashSet<MechanicEntity> value;
		if (ability.IsSingleShot)
		{
			using (CollectionPool<HashSet<MechanicEntity>, MechanicEntity>.Get(out value))
			{
				bool flag = ability.CanTargetCovers();
				foreach (CustomGridNodeBase item in pattern.Nodes.OrderBy((CustomGridNodeBase node) => node.CellDistanceTo(casterPosition.GetNearestNodeXZ())))
				{
					BaseUnitEntity baseUnitEntity = item.GetAllUnits().FirstOrDefault(ability.IsValidTargetForAttack);
					MechanicEntity mechanicEntity = baseUnitEntity;
					if (mechanicEntity == null && flag)
					{
						DestructibleEntity destructibleCover = item.GetDestructibleCover();
						if (destructibleCover.IsIntactCover() && ability.IsValidTargetForAttack(destructibleCover))
						{
							mechanicEntity = destructibleCover;
						}
					}
					if (mechanicEntity != null && !value.Contains(mechanicEntity) && (targetEntity == null || targetEntity == mechanicEntity) && (baseUnitEntity == null || !baseUnitEntity.IsExtra) && CheckAffectedEntity(context, in pattern, casterPosition, mechanicEntity, sidePatternDamagePercent, out var uiData, ref overpenetrationData))
					{
						value.Add(mechanicEntity);
						listToFill.Add(uiData);
						ObjectExtensions.Or(AbilityTargetUIDataCache.Instance, null)?.AddOrReplace(uiData);
					}
				}
				return;
			}
		}
		foreach (BaseUnitEntity item2 in from u in Game.Instance.State.AllBaseUnits
			where u != null && ability.IsValidTargetForAttack(u)
			orderby u.SqrDistanceTo(casterPosition) descending
			select u)
		{
			if ((targetEntity == null || targetEntity == item2) && !item2.IsExtra && CheckAffectedEntity(context, in pattern, casterPosition, item2, sidePatternDamagePercent, out var uiData2, ref overpenetrationData))
			{
				listToFill.Add(uiData2);
				ObjectExtensions.Or(AbilityTargetUIDataCache.Instance, null)?.AddOrReplace(uiData2);
			}
		}
		if (!ReachesNonUnitTargets(ability))
		{
			return;
		}
		IAbilityAoEPatternProvider patternSettings = ability.GetPatternSettings();
		bool flag2 = patternSettings != null && !patternSettings.IncludesDestructiblesInPattern;
		MechanicEntity mechanicEntity2 = (flag2 ? clickedTarget.Point.GetNearestNodeXZUnwalkable().GetIntactCover() : null);
		foreach (DestructibleEntity destructibleEntity in Game.Instance.State.DestructibleEntities)
		{
			if ((targetEntity == null || targetEntity == destructibleEntity) && destructibleEntity.IsIntactDestructible() && (!flag2 || mechanicEntity2 == destructibleEntity) && CheckAffectedEntity(context, in pattern, casterPosition, destructibleEntity, sidePatternDamagePercent, out var uiData3, ref overpenetrationData))
			{
				listToFill.Add(uiData3);
				ObjectExtensions.Or(AbilityTargetUIDataCache.Instance, null)?.AddOrReplace(uiData3);
			}
		}
	}

	public static void CollectContourPreview(this AbilityData ability, OrientedPatternData corePattern, Vector3 casterPosition, [CanBeNull] TargetWrapper clickedTarget, in List<CustomGridNodeBase> contourCellsOut, in List<AbilityTargetUIData> affectedTargets)
	{
		MechanicEntity caster = ability.Caster;
		if (caster == null || corePattern.IsEmpty)
		{
			return;
		}
		using (ContextData<DisableStatefulRandomContext>.Request())
		{
			List<IContourCoreProvider> value;
			using (CollectionPool<List<IContourCoreProvider>, IContourCoreProvider>.Get(out value))
			{
				List<IContourProvider> value2;
				using (CollectionPool<List<IContourProvider>, IContourProvider>.Get(out value2))
				{
					CollectCasterContourProviders(ability, caster, value);
					CollectAbilityActionsContourProviders(ability, casterPosition, clickedTarget, value2);
					if ((value.Count == 0 && value2.Count == 0) || clickedTarget == null || !ability.CanTargetFromNode(casterPosition.GetNearestNodeXZUnwalkable(), null, clickedTarget, out var _, out var _))
					{
						return;
					}
					int targetsCount;
					(int, int) castDamageSum = SumPredictedCastDamageForContour(in affectedTargets, out targetsCount);
					List<MechanicEntity> value3;
					using (CollectionPool<List<MechanicEntity>, MechanicEntity>.Get(out value3))
					{
						if (value2.Count > 0)
						{
							CopyAbilityAffectedTargets(in affectedTargets, value3);
						}
						HashSet<CustomGridNodeBase> value4;
						using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value4))
						{
							RuleCalculatePatternContour contourRule = RuleCalculatePatternContour.Calculate(caster, ability);
							foreach (IContourCoreProvider item in value)
							{
								CollectCasterContour(ability, item, contourRule, corePattern, casterPosition, clickedTarget, castDamageSum, targetsCount, value4, in affectedTargets);
							}
							foreach (IContourProvider item2 in value2)
							{
								CollectActionContour(ability, item2, contourRule, corePattern, casterPosition, value3, clickedTarget, castDamageSum, targetsCount, value4, in affectedTargets);
							}
							foreach (CustomGridNodeBase item3 in value4)
							{
								contourCellsOut.Add(item3);
							}
						}
					}
				}
			}
		}
	}

	private static void CollectCasterContour(AbilityData ability, IContourCoreProvider contourProvider, RuleCalculatePatternContour contourRule, OrientedPatternData corePattern, Vector3 casterPosition, [CanBeNull] TargetWrapper clickedTarget, (int SumMin, int SumMax) castDamageSum, int castTargetsCount, HashSet<CustomGridNodeBase> contourCellsOut, in List<AbilityTargetUIData> affectedTargetsOut)
	{
		List<AbilityData> value;
		using (CollectionPool<List<AbilityData>, AbilityData>.Get(out value))
		{
			CollectContourAbilities(contourProvider, ability.Caster, value);
			HashSet<CustomGridNodeBase> value2;
			using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value2))
			{
				contourProvider.CollectContourCore(corePattern, ability.Caster, clickedTarget, value2);
				HandleContourPrediction(ability, value, contourRule, value2, corePattern, casterPosition, castDamageSum, castTargetsCount, contourCellsOut, in affectedTargetsOut);
			}
		}
	}

	private static void CollectActionContour(AbilityData ability, IContourProvider contourProvider, RuleCalculatePatternContour contourRule, OrientedPatternData corePattern, Vector3 casterPosition, List<MechanicEntity> abilityAffectedTargets, [CanBeNull] TargetWrapper clickedTarget, (int SumMin, int SumMax) castDamageSum, int castTargetsCount, HashSet<CustomGridNodeBase> contourCellsOut, in List<AbilityTargetUIData> affectedTargetsOut)
	{
		List<AbilityData> value;
		using (CollectionPool<List<AbilityData>, AbilityData>.Get(out value))
		{
			CollectContourAbilities(contourProvider, ability.Caster, value);
			List<TargetWrapper> value2;
			using (CollectionPool<List<TargetWrapper>, TargetWrapper>.Get(out value2))
			{
				foreach (MechanicEntity abilityAffectedTarget in abilityAffectedTargets)
				{
					value2.Add((clickedTarget != null && clickedTarget.Entity == abilityAffectedTarget) ? clickedTarget : new TargetWrapper(abilityAffectedTarget));
				}
				if (value2.Count == 0 && clickedTarget != null)
				{
					value2.Add(clickedTarget);
				}
				if (!(contourProvider is IContourCoreProvider contourProvider2))
				{
					if (contourProvider is IContourCellsProvider cellsProvider)
					{
						CollectCellsContourProviderPrediction(ability, cellsProvider, value, corePattern, casterPosition, value2, castDamageSum, castTargetsCount, contourCellsOut, in affectedTargetsOut);
					}
				}
				else
				{
					CollectContourProviderPrediction(ability, contourProvider2, value, contourRule, corePattern, casterPosition, value2, castDamageSum, castTargetsCount, contourCellsOut, in affectedTargetsOut);
				}
			}
		}
	}

	private static void CollectContourProviderPrediction(AbilityData ability, IContourCoreProvider contourProvider, List<AbilityData> contourAbilities, RuleCalculatePatternContour contourRule, OrientedPatternData corePattern, Vector3 casterPosition, List<TargetWrapper> actionTargets, (int SumMin, int SumMax) castDamageSum, int castTargetsCount, HashSet<CustomGridNodeBase> contourCellsOut, in List<AbilityTargetUIData> affectedTargetsOut)
	{
		HashSet<CustomGridNodeBase> value;
		using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			foreach (TargetWrapper actionTarget in actionTargets)
			{
				value.Clear();
				contourProvider.CollectContourCore(corePattern, ability.Caster, actionTarget, value);
				HandleContourPrediction(ability, contourAbilities, contourRule, value, corePattern, casterPosition, castDamageSum, castTargetsCount, contourCellsOut, in affectedTargetsOut);
			}
		}
	}

	private static void CollectCellsContourProviderPrediction(AbilityData ability, IContourCellsProvider cellsProvider, List<AbilityData> contourAbilities, OrientedPatternData corePattern, Vector3 casterPosition, List<TargetWrapper> actionTargets, (int SumMin, int SumMax) castDamageSum, int castTargetsCount, HashSet<CustomGridNodeBase> contourCellsOut, in List<AbilityTargetUIData> affectedTargetsOut)
	{
		foreach (TargetWrapper actionTarget in actionTargets)
		{
			HandleCellsContourPrediction(ability, cellsProvider, contourAbilities, actionTarget, corePattern, casterPosition, castDamageSum, castTargetsCount, contourCellsOut, in affectedTargetsOut);
		}
	}

	private static void HandleCellsContourPrediction(AbilityData ability, IContourCellsProvider cellsProvider, List<AbilityData> contourAbilities, [CanBeNull] TargetWrapper target, OrientedPatternData corePattern, Vector3 casterPosition, (int SumMin, int SumMax) castDamageSum, int castTargetsCount, HashSet<CustomGridNodeBase> contourCellsOut, in List<AbilityTargetUIData> affectedTargetsOut)
	{
		MechanicEntity caster = ability.Caster;
		List<CustomGridNodeBase> value;
		using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			List<TargetWrapper> value2;
			using (CollectionPool<List<TargetWrapper>, TargetWrapper>.Get(out value2))
			{
				cellsProvider.CollectContourCells(caster, casterPosition, ability, target, value, value2);
				foreach (CustomGridNodeBase item in value)
				{
					if (!corePattern.Contains(item))
					{
						contourCellsOut.Add(item);
					}
				}
				AddContourDeliveriesPredict(ability, contourAbilities, value2, casterPosition, castDamageSum, castTargetsCount, in affectedTargetsOut);
			}
		}
	}

	private static void HandleContourPrediction(AbilityData ability, List<AbilityData> contourAbilities, RuleCalculatePatternContour contourRule, HashSet<CustomGridNodeBase> contourCore, OrientedPatternData corePattern, Vector3 casterPosition, (int SumMin, int SumMax) castDamageSum, int castTargetsCount, HashSet<CustomGridNodeBase> contourCellsOut, in List<AbilityTargetUIData> affectedTargetsOut)
	{
		if (contourCore.Count == 0)
		{
			return;
		}
		using PatternContour patternContour = PatternContour.Build(contourRule, contourCore, casterPosition);
		if (patternContour.IsEmpty)
		{
			return;
		}
		foreach (CustomGridNodeBase cell in patternContour.Cells)
		{
			if (!corePattern.Contains(cell))
			{
				contourCellsOut.Add(cell);
			}
		}
		List<TargetWrapper> value;
		using (CollectionPool<List<TargetWrapper>, TargetWrapper>.Get(out value))
		{
			patternContour.CollectCellDeliveriesTargets(value);
			AddContourDeliveriesPredict(ability, contourAbilities, value, casterPosition, castDamageSum, castTargetsCount, in affectedTargetsOut);
		}
	}

	private static void AddContourDeliveriesPredict(AbilityData ability, List<AbilityData> contourAbilities, List<TargetWrapper> deliveries, Vector3 casterPosition, (int SumMin, int SumMax) castDamageSum, int castTargetsCount, in List<AbilityTargetUIData> affectedTargetsOut)
	{
		Dictionary<MechanicEntity, int> value;
		using (CollectionPool<Dictionary<MechanicEntity, int>, KeyValuePair<MechanicEntity, int>>.Get(out value))
		{
			foreach (TargetWrapper delivery in deliveries)
			{
				MechanicEntity entity = delivery.Entity;
				if (entity != null)
				{
					value.TryGetValue(entity, out var value2);
					value[entity] = value2 + 1;
				}
			}
			foreach (var (entity2, hits) in value)
			{
				AddContourDamagePredict(ability, contourAbilities, entity2, casterPosition, castDamageSum, castTargetsCount, hits, in affectedTargetsOut);
			}
		}
	}

	private static void CopyAbilityAffectedTargets(in List<AbilityTargetUIData> affectedTargets, List<MechanicEntity> abilityAffectedTargetsCopy)
	{
		foreach (AbilityTargetUIData affectedTarget in affectedTargets)
		{
			abilityAffectedTargetsCopy.Add(affectedTarget.Target);
		}
	}

	private static void CollectCasterContourProviders(AbilityData ability, MechanicEntity caster, List<IContourCoreProvider> providersOut)
	{
		foreach (BlueprintComponent component in caster.Facts.GetComponents<BlueprintComponent>())
		{
			if (component is IContourCoreProvider contourCoreProvider && contourCoreProvider.MatchesForPreview(ability))
			{
				providersOut.Add(contourCoreProvider);
			}
		}
	}

	private static void CollectAbilityActionsContourProviders(AbilityData ability, Vector3 casterPosition, [CanBeNull] TargetWrapper clickedTarget, List<IContourProvider> actionsOut)
	{
		BlueprintComponentsEnumerator<AbilityEffectRunAction> components = ability.Blueprint.GetComponents<AbilityEffectRunAction>();
		AbilityExecutionContext context = null;
		foreach (AbilityEffectRunAction item in components)
		{
			CollectAbilityActionsContourProviders(ability, item.Actions, ref context, casterPosition, clickedTarget, actionsOut, 0);
		}
	}

	private static void CollectAbilityActionsContourProviders([NotNull] AbilityData ability, [NotNull] ActionList actions, [CanBeNull] ref AbilityExecutionContext context, Vector3 casterPosition, [CanBeNull] TargetWrapper clickedTarget, List<IContourProvider> actionsOut, int castDepth)
	{
		GameAction[] actions2 = actions.Actions;
		foreach (GameAction gameAction in actions2)
		{
			GameAction gameAction2 = gameAction;
			if (!(gameAction2 is Conditional conditional))
			{
				if (!(gameAction2 is ContextActionSavingThrow contextActionSavingThrow))
				{
					if (!(gameAction2 is ContextActionConditionalSaved contextActionConditionalSaved))
					{
						if (gameAction2 is ContextActionCastSpell contextActionCastSpell && castDepth < 1 && contextActionCastSpell.Spell != null)
						{
							foreach (AbilityEffectRunAction component in contextActionCastSpell.Spell.GetComponents<AbilityEffectRunAction>())
							{
								CollectAbilityActionsContourProviders(ability, component.Actions, ref context, casterPosition, clickedTarget, actionsOut, castDepth + 1);
							}
						}
						else if (gameAction is IContourProvider contourProvider && contourProvider.MatchesForPreview(ability))
						{
							actionsOut.Add(contourProvider);
						}
					}
					else
					{
						CollectAbilityActionsContourProviders(ability, contextActionConditionalSaved.Failed, ref context, casterPosition, clickedTarget, actionsOut, castDepth);
						CollectAbilityActionsContourProviders(ability, contextActionConditionalSaved.Succeed, ref context, casterPosition, clickedTarget, actionsOut, castDepth);
					}
				}
				else
				{
					CollectAbilityActionsContourProviders(ability, contextActionSavingThrow.Actions, ref context, casterPosition, clickedTarget, actionsOut, castDepth);
				}
			}
			else
			{
				HandleAbilityConditionalActionForContourProvider(ability, conditional, ref context, casterPosition, clickedTarget, actionsOut, castDepth);
			}
		}
	}

	private static void HandleAbilityConditionalActionForContourProvider([NotNull] AbilityData ability, [NotNull] Conditional conditional, [CanBeNull] ref AbilityExecutionContext context, Vector3 casterPosition, [CanBeNull] TargetWrapper clickedTarget, List<IContourProvider> actionsOut, int castDepth)
	{
		if (!HasContourProvider(ability, conditional.IfTrue, castDepth) && !HasContourProvider(ability, conditional.IfFalse, castDepth))
		{
			return;
		}
		bool flag = false;
		if (clickedTarget != null)
		{
			if (context == null)
			{
				context = ability.CreateExecutionContext(clickedTarget, casterPosition);
			}
			using (ContextData<MechanicsContext.Data>.Request().Setup(context, clickedTarget))
			{
				using (context.GetDataScope(clickedTarget))
				{
					flag = conditional.ConditionsChecker.Check();
				}
			}
		}
		CollectAbilityActionsContourProviders(ability, flag ? conditional.IfTrue : conditional.IfFalse, ref context, casterPosition, clickedTarget, actionsOut, castDepth);
	}

	private static bool HasContourProvider([NotNull] AbilityData ability, [CanBeNull] ActionList actions, int castDepth)
	{
		if (actions == null)
		{
			return false;
		}
		GameAction[] actions2 = actions.Actions;
		foreach (GameAction gameAction in actions2)
		{
			GameAction gameAction2 = gameAction;
			if (!(gameAction2 is Conditional conditional))
			{
				if (!(gameAction2 is ContextActionSavingThrow contextActionSavingThrow))
				{
					if (!(gameAction2 is ContextActionConditionalSaved contextActionConditionalSaved))
					{
						if (gameAction2 is ContextActionCastSpell contextActionCastSpell && castDepth < 1 && contextActionCastSpell.Spell != null)
						{
							foreach (AbilityEffectRunAction component in contextActionCastSpell.Spell.GetComponents<AbilityEffectRunAction>())
							{
								if (HasContourProvider(ability, component.Actions, castDepth + 1))
								{
									return true;
								}
							}
						}
						else if (gameAction is IContourProvider contourProvider && contourProvider.MatchesForPreview(ability))
						{
							return true;
						}
					}
					else if (HasContourProvider(ability, contextActionConditionalSaved.Failed, castDepth) || HasContourProvider(ability, contextActionConditionalSaved.Succeed, castDepth))
					{
						return true;
					}
				}
				else if (HasContourProvider(ability, contextActionSavingThrow.Actions, castDepth))
				{
					return true;
				}
			}
			else if (HasContourProvider(ability, conditional.IfTrue, castDepth) || HasContourProvider(ability, conditional.IfFalse, castDepth))
			{
				return true;
			}
		}
		return false;
	}

	public static OrientedPatternData BuildCoreHighlight(OrientedPatternData core)
	{
		if (core.IsEmpty)
		{
			return core;
		}
		CustomGridNodeBase customGridNodeBase = core.ApplicationNode;
		Dictionary<CustomGridNodeBase, PatternCellDataAccumulator> dictionary = new Dictionary<CustomGridNodeBase, PatternCellDataAccumulator>();
		foreach (CustomGridNodeBase node in core.Nodes)
		{
			if (customGridNodeBase == null)
			{
				customGridNodeBase = node;
			}
			dictionary[node] = new PatternCellDataAccumulator(new float[1] { 1f }, 0f, 0f, 0f, mainCell: true);
		}
		if (customGridNodeBase == null || dictionary.Count == 0)
		{
			return core;
		}
		return new OrientedPatternData(dictionary, customGridNodeBase);
	}

	private static void CollectContourAbilities(IContourProvider contourProvider, MechanicEntity caster, List<AbilityData> abilitiesOut)
	{
		foreach (BlueprintAbility contourAbility in contourProvider.ContourAbilities)
		{
			if (contourAbility != null)
			{
				abilitiesOut.Add(new AbilityData(contourAbility, caster));
			}
		}
	}

	private static void AddContourDamagePredict(AbilityData ability, List<AbilityData> contourAbilities, MechanicEntity entity, Vector3 casterPosition, (int SumMin, int SumMax) castDamage, int targetsCount, int hits, in List<AbilityTargetUIData> affectedTargets)
	{
		int num = -1;
		for (int i = 0; i < affectedTargets.Count; i++)
		{
			if (affectedTargets[i].Target == entity)
			{
				num = i;
				break;
			}
		}
		DamagePredictionData damagePredictionData = null;
		DamagePredictionData damagePredictionData2 = null;
		try
		{
			damagePredictionData = PredictContourDamage(contourAbilities, entity, casterPosition, castDamage.SumMin, targetsCount);
			damagePredictionData2 = ((castDamage.SumMax == castDamage.SumMin) ? damagePredictionData : PredictContourDamage(contourAbilities, entity, casterPosition, castDamage.SumMax, targetsCount));
		}
		catch (Exception ex)
		{
			LogChannel.Default.Error(ex);
		}
		if (damagePredictionData == null)
		{
			damagePredictionData = damagePredictionData2;
		}
		if (damagePredictionData2 == null)
		{
			damagePredictionData2 = damagePredictionData;
		}
		int num2 = ((damagePredictionData2 != null) ? (Math.Min(damagePredictionData.MinDamage, damagePredictionData2.MinDamage) * hits) : 0);
		int num3 = ((damagePredictionData2 != null) ? (Math.Max(damagePredictionData.MaxDamage, damagePredictionData2.MaxDamage) * hits) : 0);
		AbilityTargetUIData abilityTargetUIData2;
		if (num >= 0)
		{
			AbilityTargetUIData abilityTargetUIData = affectedTargets[num];
			int? minDamageOverride = abilityTargetUIData.MinDamage + num2;
			int? maxDamageOverride = abilityTargetUIData.MaxDamage + num3;
			abilityTargetUIData2 = abilityTargetUIData.CopyWithOverride(null, null, null, null, null, null, minDamageOverride, maxDamageOverride);
			affectedTargets[num] = abilityTargetUIData2;
		}
		else
		{
			abilityTargetUIData2 = new AbilityTargetUIData(ability, entity, casterPosition, hitAlways: true, 100f, 100f, num2, num3, 1, 1, null, 0f, 0f, 0f, isContourTarget: true);
			affectedTargets.Add(abilityTargetUIData2);
		}
		ObjectExtensions.Or(AbilityTargetUIDataCache.Instance, null)?.AddOrReplace(abilityTargetUIData2);
	}

	[CanBeNull]
	private static DamagePredictionData PredictContourDamage(List<AbilityData> contourAbilities, MechanicEntity target, Vector3 casterPosition, int castDamage, int castTargetsCount)
	{
		DamagePredictionData damagePredictionData = null;
		foreach (AbilityData contourAbility in contourAbilities)
		{
			AbilityExecutionContext abilityExecutionContext = contourAbility.CreateExecutionContext(new TargetWrapper(target ?? contourAbility.Caster));
			abilityExecutionContext.HandedCast = new HandedCastData
			{
				DealtDamage = castDamage,
				DamagedTargetsCount = castTargetsCount
			};
			DamagePredictionData damagePrediction = contourAbility.GetDamagePrediction(target, casterPosition, abilityExecutionContext);
			if (damagePrediction != null)
			{
				if (damagePredictionData == null)
				{
					damagePredictionData = new DamagePredictionData();
				}
				damagePredictionData += damagePrediction;
			}
		}
		return damagePredictionData;
	}

	private static (int SumMin, int SumMax) SumPredictedCastDamageForContour(in List<AbilityTargetUIData> affectedTargets, out int targetsCount)
	{
		int num = 0;
		int num2 = 0;
		targetsCount = 0;
		foreach (AbilityTargetUIData affectedTarget in affectedTargets)
		{
			if (!affectedTarget.IsContourTarget && affectedTarget.Target != null)
			{
				int num3 = ((affectedTarget.Ability.Blueprint.GetComponent<AbilityMeleeBurst>() != null) ? 1 : Math.Max(1, affectedTarget.BurstIndex));
				num += affectedTarget.MinDamage * num3;
				num2 += affectedTarget.MaxDamage * num3;
				targetsCount++;
			}
		}
		return (SumMin: num, SumMax: num2);
	}

	private static bool IsEntityAffected(AbilityExecutionContext context, MechanicEntity entity, in OrientedPatternData pattern, Vector3? desiredPosition = null)
	{
		foreach (CustomGridNodeBase item in desiredPosition.HasValue ? entity.GetOccupiedNodes(desiredPosition.Value) : entity.GetOccupiedNodes())
		{
			if (pattern.Contains(item))
			{
				return true;
			}
		}
		return context.GetAdditionalTargets().Contains(entity);
	}

	private static IEnumerable<MechanicEntity> GetAdditionalTargets(this AbilityExecutionContext context)
	{
		using (context.GetDataScope())
		{
			return ((context.Ability.Blueprint.GetComponent<AbilityEffectRunAction>()?.Actions.Actions.OfType<ContextActionOnOathOfVengeanceEnemies>().FirstOrDefault())?.GetTargets()).EmptyIfNull();
		}
	}

	private static bool CheckAffectedEntity(AbilityExecutionContext context, in OrientedPatternData pattern, Vector3 casterPosition, MechanicEntity entity, int sidePatternDamagePercent, out AbilityTargetUIData uiData, ref OverpenetrationUIData overpenetrationData)
	{
		AbilityData ability = context.Ability;
		if (!IsEntityAffected(context, entity, in pattern, (ability.Caster == entity) ? new Vector3?(casterPosition) : null))
		{
			uiData = default(AbilityTargetUIData);
			return false;
		}
		if (ability.IsAOE || ability.IsCharge || ability.IsStarshipAttack)
		{
			int damagePercent = AoEPatternHelper.GetDamagePercent(entity, in pattern, sidePatternDamagePercent);
			using (context.GetDataScope())
			{
				uiData = new AbilityTargetUIData(ability, entity, casterPosition, ref overpenetrationData, isAbilityRedirected: false, damagePercent);
			}
			return true;
		}
		if (ability.IsSingleShot)
		{
			if ((overpenetrationData.CountOverpenetration && overpenetrationData.OverpenetrationDamagePercent <= 0) || overpenetrationData.OverpenetrationHitChance <= 0.1f)
			{
				uiData = default(AbilityTargetUIData);
				return false;
			}
			uiData = new AbilityTargetUIData(ability, entity, casterPosition, ref overpenetrationData);
			return true;
		}
		if (ability.IsChainLighting() && ability.DeliversAttackPerTarget())
		{
			uiData = new AbilityTargetUIData(ability, entity, casterPosition, ref overpenetrationData);
			return true;
		}
		float num = 0f;
		float num2 = 0f;
		int num3 = 1;
		bool flag = false;
		float num4 = 0f;
		float num5 = 0f;
		float num6 = 0f;
		List<float> list = TempList.Get<float>();
		NodeList occupiedNodes = entity.GetOccupiedNodes();
		foreach (CustomGridNodeBase item in occupiedNodes)
		{
			if (!pattern.TryGet(item, out var data2))
			{
				continue;
			}
			if (ability.IsScatter)
			{
				num += data2.ProbabilitiesSum;
				num2 += data2.InitialAverageProbability;
				if (data2.Lines > num3)
				{
					num3 = data2.Lines;
				}
			}
			flag = flag || data2.AlwaysHit;
			num4 += data2.DodgeProbability;
			num5 += data2.CoverProbability;
			num6 += data2.EvasionProbability;
			for (int i = 0; i < data2.InitialProbabilities.Length; i++)
			{
				float num7 = data2.InitialProbabilities[i];
				if (list.Count <= i)
				{
					list.Add(num7 * 100f);
				}
				else
				{
					list[i] += num7 * 100f;
				}
			}
		}
		DamagePredictionData damagePrediction = ability.GetDamagePrediction(entity, casterPosition, context);
		int num8 = Math.Max(1, occupiedNodes.Count());
		num = Mathf.Clamp01(num) * 100f;
		num2 = Mathf.Clamp01(num2) * 100f;
		num4 = Mathf.Clamp01(num4 / (float)num8) * 100f;
		num5 = Mathf.Clamp01(num5 / (float)num8) * 100f;
		num6 = Mathf.Clamp01(num6 / (float)num8) * 100f;
		int minDamage = damagePrediction?.MinDamage ?? 0;
		int maxDamage = damagePrediction?.MaxDamage ?? 0;
		uiData = new AbilityTargetUIData(ability, entity, casterPosition, flag, num2, num, minDamage, maxDamage, num3, ability.BurstAttacksCount, list, num4, num5, num6);
		return true;
	}

	public static bool RollAndTrySpend(this AbilityData abilityData)
	{
		RuleCalculateNotSpendItemChance ruleCalculateNotSpendItemChance = new RuleCalculateNotSpendItemChance(abilityData.Caster, abilityData);
		Rulebook.Trigger(ruleCalculateNotSpendItemChance);
		if (ruleCalculateNotSpendItemChance.Success)
		{
			return false;
		}
		abilityData.Spend();
		return true;
	}
}
