using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.Bark;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.RuleSystem.Rules.AttackRedirection;
using Kingmaker.RuleSystem.Rules.Block;
using Kingmaker.RuleSystem.Rules.Modifiers;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Visual.Animation.Kingmaker;
using UnityEngine;

namespace Kingmaker.RuleSystem.Rules;

public class RulePerformAttackRoll : RulebookTargetEvent
{
	private readonly bool m_DisableDodgeForAlly;

	public readonly ValueModifiersManager HitChanceValueModifiers = new ValueModifiersManager();

	public readonly HashSet<CustomGridNodeBase> DangerArea = new HashSet<CustomGridNodeBase>();

	public AbilityData Ability { get; }

	public int BurstIndex { get; }

	public RuleCalculateHitChances HitChanceRule { get; }

	public bool IsControlledScatterAutoMiss { get; set; }

	public bool IsOverpenetration { get; set; }

	public bool IsRicochet { get; set; }

	public bool IsBlockPreviewScatterHit { get; set; }

	public bool IsRedirectPreviewScatterHit { get; set; }

	public bool IgnoreCover { get; set; }

	[CanBeNull]
	public HashSet<MechanicEntity> RedirectionExcludedTargets { get; set; }

	public bool OverrideAttackHitPolicy { get; set; }

	public AttackHitPolicyType AttackHitPolicyType { get; set; }

	[CanBeNull]
	public RulePerformDodge ResultDodgeRule { get; private set; }

	[CanBeNull]
	public RuleRollParry ResultParryRule { get; private set; }

	[CanBeNull]
	public RuleRollBlock ResultBlockRule { get; private set; }

	[CanBeNull]
	public RuleRollAttackRedirection ResultAttackRedirectionRule { get; private set; }

	public MechanicEntity ActualParryUnit { get; private set; }

	public RuleRollChance ResultChanceRule { get; private set; }

	[CanBeNull]
	public RuleRollCoverHit ResultRollCoverHitRule { get; private set; }

	[CanBeNull]
	public RuleRollD100 ResultRighteousFuryD100 { get; private set; }

	[CanBeNull]
	public RuleRollD100 ResultSecondRighteousFuryD100 { get; private set; }

	public HitLocation ResultHitLocation { get; private set; }

	public AttackResult Result { get; private set; }

	public bool ResultIsHit { get; private set; }

	public bool ResultIsCoverHit { get; private set; }

	public bool ResultDamageIsHalvedBecauseOfAoEMiss { get; private set; }

	[CanBeNull]
	public MechanicEntity ResultCoverEntity { get; private set; }

	public bool ResultIsRighteousFury { get; private set; }

	public float RighteousFuryAmount { get; private set; }

	public bool ShouldHaveBeenRighteousFury { get; private set; }

	public bool IsMelee => Ability.IsMelee;

	public RulePerformAttackRoll([NotNull] MechanicEntity initiator, [NotNull] MechanicEntity target, [NotNull] AbilityData ability, int burstIndex, bool disableDodgeForAlly, Vector3? effectiveCasterPosition, Vector3? abilityTargetPosition, float overpenetrationModifier = 1f)
		: base(initiator, target)
	{
		Ability = ability;
		BurstIndex = burstIndex;
		m_DisableDodgeForAlly = disableDodgeForAlly;
		ActualParryUnit = target;
		HitChanceRule = new RuleCalculateHitChances(initiator, target, ability, burstIndex, effectiveCasterPosition ?? initiator.Position, abilityTargetPosition ?? target.Position, overpenetrationModifier);
	}

	public RulePerformAttackRoll([NotNull] IMechanicEntity initiator, [NotNull] IMechanicEntity target, [NotNull] AbilityData ability, int burstIndex, bool disableDodgeForAlly, Vector3? effectiveCasterPosition, Vector3? abilityTargetPosition)
		: this((MechanicEntity)initiator, (MechanicEntity)target, ability, burstIndex, disableDodgeForAlly, effectiveCasterPosition, abilityTargetPosition)
	{
	}

	public override void OnTrigger(RulebookEventContext context)
	{
		Rulebook.Trigger(HitChanceRule);
		AttackHitPolicyType attackHitPolicyType = (OverrideAttackHitPolicy ? AttackHitPolicyType : (IsControlledScatterAutoMiss ? AttackHitPolicyType.AutoMiss : ((!Game.Instance.TurnController.TbActive && !(Target is BaseUnitEntity)) ? AttackHitPolicyType.AutoHit : AttackHitPolicyContextData.Current)));
		bool flag = attackHitPolicyType == AttackHitPolicyType.Default;
		HitChanceValueModifiers.CopyFrom(HitChanceRule.HitChanceValueModifiers);
		ResultChanceRule = RuleRollChance.Roll(Rulebook.CurrentContext.Current?.Initiator, HitChanceRule.ResultHitChance, RollType.Attack, RollChanceType.Untyped, Rulebook.CurrentContext.Current?.Initiator);
		bool flag2 = attackHitPolicyType switch
		{
			AttackHitPolicyType.Default => ResultChanceRule.Success, 
			AttackHitPolicyType.AutoHit => true, 
			AttackHitPolicyType.AutoMiss => false, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		if (!flag2 && Ability.IsAOE && flag)
		{
			flag2 = (ResultDamageIsHalvedBecauseOfAoEMiss = true);
		}
		ResultIsHit = flag2;
		if (!IgnoreCover && HitChanceRule.ResultCoverHitChanceRule != null)
		{
			RuleRollCoverHit ruleRollCoverHit2 = (ResultRollCoverHitRule = Rulebook.Trigger(new RuleRollCoverHit(HitChanceRule.ResultCoverHitChanceRule, this, HitChanceRule.IsAutoHit)));
			RuleRollCoverHit ruleRollCoverHit3 = ruleRollCoverHit2;
			ResultIsCoverHit = attackHitPolicyType switch
			{
				AttackHitPolicyType.Default => ruleRollCoverHit3.ResultIsHit, 
				AttackHitPolicyType.AutoHit => false, 
				AttackHitPolicyType.AutoMiss => false, 
				_ => throw new ArgumentOutOfRangeException(), 
			};
		}
		if (ResultIsCoverHit)
		{
			Result = AttackResult.CoverHit;
			ResultCoverEntity = HitChanceRule.ResultCoverEntity;
			CalculateCriticalRoll();
			return;
		}
		if (!ResultIsHit)
		{
			Result = AttackResult.Miss;
			return;
		}
		if (flag && Target is UnitEntity unitEntity)
		{
			TryRedirect(unitEntity);
			if (ResultIsHit)
			{
				TryDodge(unitEntity);
				TryParry(unitEntity, context);
				TryBlock(unitEntity);
			}
			if (!ResultIsHit)
			{
				return;
			}
			if (unitEntity.HasMechanicFeature(MechanicsFeatureType.CannotBeCriticallyHit))
			{
				ShouldHaveBeenRighteousFury = true;
			}
		}
		if (ResultHitLocation == HitLocation.Undefined)
		{
			int num = (int)ResultChanceRule / 10;
			num = (int)ResultChanceRule - num * 10;
			num = num * 10 + (int)ResultChanceRule / 10;
			ResultHitLocation = ((num <= 10) ? HitLocation.Head : ((num <= 30) ? HitLocation.Arms : ((num <= 70) ? HitLocation.Body : HitLocation.Legs)));
		}
		CalculateCriticalRoll();
		Result = ((!IsCritical() || ShouldHaveBeenRighteousFury) ? AttackResult.Hit : AttackResult.RighteousFury);
	}

	private void TryRedirect(UnitEntity defender)
	{
		if (AttackRedirectionHelper.IsRedirectableAttack(Ability))
		{
			ResultAttackRedirectionRule = Rulebook.Trigger(new RuleRollAttackRedirection(defender, base.ConcreteInitiator, Ability, IsRedirectPreviewScatterHit, RedirectionExcludedTargets));
			RuleRollAttackRedirection resultAttackRedirectionRule = ResultAttackRedirectionRule;
			if (resultAttackRedirectionRule != null && resultAttackRedirectionRule.Result)
			{
				Result = AttackResult.Redirected;
				ResultIsHit = false;
			}
		}
	}

	private void TryBlock(UnitEntity defender)
	{
		if (!(base.Initiator is UnitEntity unitEntity) || defender == null)
		{
			return;
		}
		RuleRollBlock resultBlockRule;
		if (Result != AttackResult.Dodge && Result != AttackResult.Parried)
		{
			UnitPartAeldariShields optional = defender.GetOptional<UnitPartAeldariShields>();
			if (optional != null)
			{
				foreach (Tuple<string, UnitPartAeldariShields.Entry> item in optional.ActiveEntries())
				{
					ResultBlockRule = Rulebook.Trigger(new RuleRollBlock(defender, item.Item2.BlockChance, unitEntity, Ability, isAutoBlock: false));
					resultBlockRule = ResultBlockRule;
					if (resultBlockRule != null && resultBlockRule.Result)
					{
						Result = AttackResult.Blocked;
						ResultIsHit = false;
						item.Item2.SpendCharge(Game.Instance.TurnController.CombatRound);
						EventBus.RaiseEvent((IBaseUnitEntity)defender, (Action<IAeldariShieldBlockHandle>)delegate(IAeldariShieldBlockHandle h)
						{
							h.HandleAeldariShieldBlock();
						}, isCheckRuntime: true);
						EventBus.RaiseEvent((IBaseUnitEntity)defender, (Action<IAeldariShieldBlockHandlerUI>)delegate(IAeldariShieldBlockHandlerUI h)
						{
							h.HandleAeldariShieldBlock();
						}, isCheckRuntime: true);
						BarkPlayer.Bark(defender, "Aeldari BLOCKED");
						return;
					}
				}
			}
		}
		bool hasShield = defender.Body.CurrentHandsEquipmentSet.SecondaryHand.HasShield;
		bool flag = defender.HasMechanicFeature(MechanicsFeatureType.CanBlockWithoutShield);
		if ((!hasShield && !flag) || (!IsMelee && Ability.IsAOE))
		{
			return;
		}
		bool flag2 = false;
		int blockChance = 0;
		if (hasShield)
		{
			ItemEntityShield maybeShield = defender.Body.SecondaryHand.MaybeShield;
			flag2 = maybeShield.Blueprint.EnableScatterAutoBlockAfterFirstBlock;
			blockChance = maybeShield.Blueprint.BlockChance;
		}
		ResultBlockRule = Rulebook.Trigger(new RuleRollBlock(defender, blockChance, unitEntity, Ability, IsBlockPreviewScatterHit && flag2));
		resultBlockRule = ResultBlockRule;
		if (resultBlockRule != null && resultBlockRule.Result)
		{
			Result = AttackResult.Blocked;
			ResultIsHit = false;
			defender.SetOrientation(defender.GetLookAtAngle(unitEntity.Position));
			EventBus.RaiseEvent((IBaseUnitEntity)defender, (Action<IShieldBlockHandle>)delegate(IShieldBlockHandle h)
			{
				h.HandleShieldBlock();
			}, isCheckRuntime: true);
			EventBus.RaiseEvent((IBaseUnitEntity)defender, (Action<IShieldBlockHandlerUI>)delegate(IShieldBlockHandlerUI h)
			{
				h.HandleShieldBlock();
			}, isCheckRuntime: true);
			EventBus.RaiseEvent(delegate(ICustomCombatText h)
			{
				h.HandleCustomCombatText(defender, UIStrings.Instance.BlockStrings.Blocked);
			});
			TryTriggerBlockAnimation(defender);
		}
	}

	private static void TryTriggerBlockAnimation(UnitEntity defender)
	{
		if (!(defender.View == null) && !(defender.View.AnimationManager == null) && !(defender.View.AnimationManager.CurrentAction?.Action is UnitAnimationAction { Type: UnitAnimationType.Block }))
		{
			UnitAnimationActionHandle unitAnimationActionHandle = defender.View.AnimationManager.CreateHandle(UnitAnimationType.Block);
			if (unitAnimationActionHandle != null)
			{
				unitAnimationActionHandle.CastInOffhand = defender.Body.CurrentHandsEquipmentSet.SecondaryHand.HasShield;
				defender.View.AnimationManager.Execute(unitAnimationActionHandle);
			}
		}
	}

	private void TryParry(UnitEntity targetUnit, RulebookEventContext context)
	{
		if (IsMelee && CanParryMelee(targetUnit))
		{
			RuleRollParry evt = new RuleRollParry(targetUnit, base.ConcreteInitiator, Ability, HitChanceRule.ResultSuperiorityNumber);
			ResultParryRule = Rulebook.Trigger(evt);
		}
		if (!IsMelee && CanParryRanged(targetUnit))
		{
			int hitChance;
			if (Ability.IsScatter)
			{
				RuleCalculateScatterShotHitDirectionProbability ruleCalculateScatterShotHitDirectionProbability = Rulebook.Trigger(new RuleCalculateScatterShotHitDirectionProbability(base.ConcreteInitiator, Ability, 1));
				hitChance = (base.ConcreteInitiator.InRangeInCells(targetUnit, Ability.Weapon?.Blueprint.AttackOptimalRange ?? 1) ? ruleCalculateScatterShotHitDirectionProbability.ResultMainLineNear : ruleCalculateScatterShotHitDirectionProbability.ResultMainLine);
			}
			else
			{
				if (Ability.IsAOE)
				{
					return;
				}
				hitChance = HitChanceRule.ResultHitChanceNoUpperLimit;
			}
			RuleRollParry evt2 = new RuleRollParry(targetUnit, base.ConcreteInitiator, Ability, HitChanceRule.ResultSuperiorityNumber, rangedParry: true, hitChance);
			ResultParryRule = Rulebook.Trigger(evt2);
		}
		RuleRollParry resultParryRule = ResultParryRule;
		if (resultParryRule != null && resultParryRule.Result)
		{
			Result = AttackResult.Parried;
			ResultIsHit = false;
			if (!IsMelee || IsInRangedParryStance(targetUnit) || !(targetUnit.View != null) || !(targetUnit.View.AnimationManager != null))
			{
				return;
			}
			UnitAnimationActionHandle unitAnimationActionHandle = targetUnit.View.AnimationManager.CreateHandle(UnitAnimationType.Parry);
			if (unitAnimationActionHandle != null)
			{
				if ((targetUnit.GetThreatHandMelee() != null || (targetUnit.Features.CanUseBallisticSkillToParry.Value && targetUnit.GetThreatHandRangedAnyHand() != null)) && ((targetUnit.GetThreatHandMelee() != null) ? targetUnit.GetThreatHandMelee() : ((targetUnit.Features.CanUseBallisticSkillToParry.Value && targetUnit.GetThreatHandRangedAnyHand() != null) ? targetUnit.GetThreatHandRangedAnyHand() : null)) is HandSlot handSlot)
				{
					unitAnimationActionHandle.CastInOffhand = !handSlot.IsPrimaryHand;
				}
				targetUnit.View.AnimationManager.Execute(unitAnimationActionHandle);
			}
			targetUnit.SetOrientation(targetUnit.GetLookAtAngle(base.ConcreteInitiator.Position));
			return;
		}
		List<EntityRef<BaseUnitEntity>> list = CombatEngagementHelper.CollectUnitsAround(targetUnit, (BaseUnitEntity entity) => entity.IsAlly(targetUnit) && entity.Facts.HasComponent<WarhammerAllyParry>());
		try
		{
			TryParryByAllies(list);
		}
		finally
		{
			CombatEngagementHelper.ReleaseList(list);
		}
	}

	private void TryParryByAllies(List<EntityRef<BaseUnitEntity>> allyDefenders)
	{
		foreach (EntityRef<BaseUnitEntity> allyDefender in allyDefenders)
		{
			BaseUnitEntity baseUnitEntity = allyDefender;
			WarhammerAllyParry warhammerAllyParry = baseUnitEntity.Facts.GetComponents<WarhammerAllyParry>().First();
			if (IsMelee && warhammerAllyParry.ParryMelee && CanParryMelee(baseUnitEntity))
			{
				RuleRollParry ruleRollParry = Rulebook.Trigger(new RuleRollParry(baseUnitEntity as UnitEntity, base.ConcreteInitiator, Ability, HitChanceRule.ResultSuperiorityNumber));
				if (ruleRollParry != null && ruleRollParry.Result)
				{
					ResultParryRule = ruleRollParry;
					Result = AttackResult.Parried;
					ResultIsHit = false;
					ActualParryUnit = baseUnitEntity;
					break;
				}
				if (ResultParryRule == null)
				{
					RuleRollParry ruleRollParry3 = (ResultParryRule = ruleRollParry);
				}
			}
			if (IsMelee || !warhammerAllyParry.ParryRanged || !CanParryRanged(baseUnitEntity))
			{
				continue;
			}
			int hitChance;
			if (Ability.IsScatter)
			{
				RuleCalculateScatterShotHitDirectionProbability ruleCalculateScatterShotHitDirectionProbability = Rulebook.Trigger(new RuleCalculateScatterShotHitDirectionProbability(base.ConcreteInitiator, Ability, 1));
				hitChance = (base.ConcreteInitiator.InRangeInCells(baseUnitEntity, Ability.Weapon?.Blueprint.AttackOptimalRange ?? 1) ? ruleCalculateScatterShotHitDirectionProbability.ResultMainLineNear : ruleCalculateScatterShotHitDirectionProbability.ResultMainLine);
			}
			else
			{
				if (Ability.IsAOE)
				{
					continue;
				}
				hitChance = HitChanceRule.ResultHitChanceNoUpperLimit;
			}
			RuleRollParry ruleRollParry4 = Rulebook.Trigger(new RuleRollParry(baseUnitEntity as UnitEntity, base.ConcreteInitiator, Ability, HitChanceRule.ResultSuperiorityNumber, rangedParry: true, hitChance));
			if (ruleRollParry4 != null && ruleRollParry4.Result)
			{
				ResultParryRule = ruleRollParry4;
				Result = AttackResult.Parried;
				ResultIsHit = false;
				ActualParryUnit = baseUnitEntity;
				break;
			}
			if (ResultParryRule == null)
			{
				RuleRollParry ruleRollParry3 = (ResultParryRule = ruleRollParry4);
			}
		}
	}

	private bool CanParryMelee(BaseUnitEntity unit)
	{
		if (unit.CanAct)
		{
			if (unit.GetThreatHandMelee() == null)
			{
				if (unit.Features.CanUseBallisticSkillToParry.Value)
				{
					return unit.GetThreatHandRangedAnyHand() != null;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private static bool IsInRangedParryStance(BaseUnitEntity unit)
	{
		if (unit.HasMechanicFeature(MechanicsFeatureType.RangedParry))
		{
			return unit.Facts.HasComponent<PlayLoopAnimationByBuff>();
		}
		return false;
	}

	private bool CanParryRanged(BaseUnitEntity unit)
	{
		if (unit.CanAct && unit.HasMechanicFeature(MechanicsFeatureType.RangedParry))
		{
			return base.ConcreteInitiator.Facts.HasComponent<WarhammerDeflectionTarget>((EntityFact f) => f.MaybeContext?.MaybeCaster == unit);
		}
		return false;
	}

	public static bool CanTryDodge(RulePerformDodge dodge, bool disableDodgeForAlly)
	{
		UnitEntity defender = dodge.Defender;
		bool flag = defender.IsAlly(dodge.Attacker);
		if (!defender.Features.AutoDodge && !((bool)defender.Features.AutoDodgeFriendlyFire && flag))
		{
			if (defender.State.CanDodge && !(disableDodgeForAlly && flag))
			{
				if (UnitPartJumpAsideDodge.NeedStepAsideDodge(defender, dodge))
				{
					return defender.CanMove;
				}
				return true;
			}
			return false;
		}
		return true;
	}

	private void TryDodge(UnitEntity targetUnit)
	{
		RulePerformDodge dodge = new RulePerformDodge(targetUnit, base.ConcreteInitiator, Ability, HitChanceRule.ResultLos, DangerArea, BurstIndex);
		if (!CanTryDodge(dodge, m_DisableDodgeForAlly))
		{
			return;
		}
		if (HitChanceRule.IsScatter)
		{
			dodge.ChancesRule.DodgeValueModifiers.Add(-10, this, ModifierDescriptor.ScatterShot);
		}
		ResultDodgeRule = Rulebook.Trigger(dodge);
		RulePerformDodge resultDodgeRule = ResultDodgeRule;
		if (resultDodgeRule == null || !resultDodgeRule.Result)
		{
			return;
		}
		Result = AttackResult.Dodge;
		if (dodge.IsJumpAside)
		{
			EventBus.RaiseEvent(delegate(IDodgeHandler h)
			{
				h.HandleJumpAsideDodge(dodge);
			});
		}
		else
		{
			EventBus.RaiseEvent(delegate(IDodgeHandler h)
			{
				h.HandleSimpleDodge(dodge);
			});
		}
		ResultIsHit = false;
	}

	public bool IsCritical()
	{
		if (!HitChanceRule.NeverCritMofifier.Value)
		{
			if (!ResultIsRighteousFury)
			{
				return HitChanceRule.AutoCritModifier.Value;
			}
			return true;
		}
		return false;
	}

	private void CalculateCriticalRoll()
	{
		if (CanBeCriticalAttack())
		{
			ResultRighteousFuryD100 = Dice.D100;
			ResultIsRighteousFury = ((int)ResultRighteousFuryD100 <= HitChanceRule.ResultRighteousFuryChance || HitChanceRule.AutoCritModifier.Value) && !ShouldHaveBeenRighteousFury;
			RighteousFuryAmount += (ResultIsRighteousFury ? 1 : 0);
		}
		if ((bool)(base.Initiator as UnitEntity)?.Features.SecondaryCriticalChance)
		{
			ResultSecondRighteousFuryD100 = Dice.D100;
			RighteousFuryAmount += (((int)ResultSecondRighteousFuryD100 <= HitChanceRule.ResultRighteousFuryChance - 50) ? 0.5f : 0f);
		}
		RighteousFuryAmount += base.InitiatorUnit.Facts.GetComponents<IncreaseCriticalHitMultiplier>().Count();
	}

	private bool CanBeCriticalAttack()
	{
		if (!HitChanceRule.NeverCritMofifier.Value)
		{
			if (HitChanceRule.ResultRighteousFuryChance <= 0)
			{
				return HitChanceRule.AutoCritModifier.Value;
			}
			return true;
		}
		return false;
	}
}
