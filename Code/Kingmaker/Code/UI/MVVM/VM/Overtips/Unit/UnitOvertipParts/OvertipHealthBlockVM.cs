using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.Utils;
using Kingmaker.Code.UI.MVVM.VM.Common.UnitState;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.StatefulRandom;
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.Overtips.Unit.UnitOvertipParts;

public class OvertipHealthBlockVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IAbilityTargetSelectionUIHandler, ISubscriber, ICellAbilityHandler, IAbilityTargetHoverUIHandler
{
	public readonly UnitState UnitState;

	public readonly ReactiveProperty<int> MinDamage = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<int> MaxDamage = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<bool> CanDie = new ReactiveProperty<bool>(initialValue: false);

	public readonly ReactiveProperty<int> HitPointLeft = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<int> HitPointTemporary = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<int> HitPointTotalLeft = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<int> HitPointMax = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<int> HitPointTotalMax = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<bool> IsHealthHidden = new ReactiveProperty<bool>(initialValue: false);

	public readonly ReactiveProperty<int> ShieldMaxValue = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<int> Shield = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<int> ShieldMinDamage = new ReactiveProperty<int>(0);

	public readonly ReactiveProperty<int> ShieldMaxDamage = new ReactiveProperty<int>(0);

	private readonly ReactiveProperty<bool> m_HasAbility = new ReactiveProperty<bool>();

	private AbilityData m_Ability;

	private bool m_ShowAbility;

	private readonly ReactiveProperty<AbilityTargetUIData> m_TargetPrecalculatedData = new ReactiveProperty<AbilityTargetUIData>();

	private MechanicEntity Unit => UnitState.Unit.MechanicEntity;

	private MechanicEntityUIWrapper UnitUIWrapper => UnitState.Unit;

	public bool HideRealHealthInUI
	{
		get
		{
			if (Unit != null)
			{
				return Unit.HasMechanicFeature(MechanicsFeatureType.HideRealHealthInUI);
			}
			return false;
		}
	}

	public bool IsPLayerEnemy => UnitUIWrapper.IsPlayerEnemy;

	public OvertipHealthBlockVM(UnitState unitState)
	{
		UnitState = unitState;
		AddDisposable(EventBus.Subscribe(this));
		UpdateProperties();
		AddDisposable(MainThreadDispatcher.InfrequentUpdateAsObservable().PauseDuringCutscene().Subscribe(delegate
		{
			UpdateProperties();
		}));
		AddDisposable(m_HasAbility.CombineLatest(UnitState.IsMouseOverUnit, UnitState.IsAoETarget, UnitState.IsAbilityRelay, UnitState.IsAbilityRedirected, (bool hasAbility, bool isHover, bool isAoE, bool isAbilityRelay, bool isAbilityRedirected) => hasAbility && !isAbilityRelay && !isAbilityRedirected && (isHover || (isAoE && !UnitState.IsStarshipAttack.Value))).Subscribe(delegate(bool show)
		{
			m_ShowAbility = show;
			CollectAbilityProperty(show);
		}));
		AddDisposable(m_TargetPrecalculatedData.Subscribe(delegate
		{
			CollectAbilityProperty(m_ShowAbility);
		}));
	}

	protected override void DisposeImplementation()
	{
	}

	private void UpdateProperties()
	{
		PartHealth health = UnitUIWrapper.Health;
		if (Unit != null && health != null)
		{
			bool hideRealHealthInUI = HideRealHealthInUI;
			int maxHitPoints = health.MaxHitPoints;
			IsHealthHidden.Value = hideRealHealthInUI;
			HitPointMax.Value = maxHitPoints;
			HitPointTotalMax.Value = (hideRealHealthInUI ? maxHitPoints : (maxHitPoints + health.TemporaryHitPoints));
			HitPointLeft.Value = (hideRealHealthInUI ? maxHitPoints : health.HitPointsLeft);
			HitPointTemporary.Value = (hideRealHealthInUI ? maxHitPoints : health.TemporaryHitPoints);
			HitPointTotalLeft.Value = (hideRealHealthInUI ? maxHitPoints : (health.HitPointsLeft + health.TemporaryHitPoints));
		}
	}

	public void HandleAbilityTargetSelectionStart(AbilityData ability)
	{
		m_Ability = ability;
		m_HasAbility.Value = true;
	}

	public void HandleAbilityTargetSelectionEnd(AbilityData ability)
	{
		m_Ability = null;
		m_HasAbility.Value = false;
	}

	public void HandleCellAbility(List<AbilityTargetUIData> abilityTargets)
	{
		AbilityTargetUIData value = default(AbilityTargetUIData);
		foreach (AbilityTargetUIData abilityTarget in abilityTargets)
		{
			AbilityTargetUIData data = abilityTarget;
			if (data.Target == Unit && ShouldUsePrecalculatedPredictionData(in data))
			{
				value = data;
				break;
			}
		}
		m_TargetPrecalculatedData.Value = value;
	}

	private static bool ShouldUsePrecalculatedPredictionData(in AbilityTargetUIData data)
	{
		if (!data.IsContourTarget)
		{
			return data.DamagePercent != 100;
		}
		return true;
	}

	public void HandleAbilityTargetHover(AbilityData ability, bool hover)
	{
		if (ability.Caster != Unit || !(ability.ResourceLogic is AbilityResourceWounds abilityResourceWounds))
		{
			return;
		}
		if (!hover)
		{
			if (!m_ShowAbility)
			{
				MinDamage.Value = 0;
				MaxDamage.Value = 0;
				CanDie.Value = false;
			}
			return;
		}
		using (ContextData<DisableStatefulRandomContext>.Request())
		{
			if (Unit.Facts.Contains((BlueprintUnitFact)abilityResourceWounds.HealInsteadOfDamageFact))
			{
				int num = abilityResourceWounds.Heal.Calculate(ability.CreateExecutionContext(Unit));
				MinDamage.Value = -num;
				MaxDamage.Value = -num;
				CanDie.Value = false;
			}
			else
			{
				int num2 = abilityResourceWounds.CalculateCost(ability);
				MinDamage.Value = num2;
				MaxDamage.Value = num2;
				CanDie.Value = num2 >= HitPointTotalLeft.Value;
			}
		}
	}

	private void CollectAbilityProperty(bool show)
	{
		if (!show || Unit.HasMechanicFeature(MechanicsFeatureType.HideRealHealthInUI) || UIConfig.Instance.IsDamagePredictionHidden(Unit))
		{
			MinDamage.Value = 0;
			MaxDamage.Value = 0;
			CanDie.Value = false;
			ShieldMaxValue.Value = 0;
			Shield.Value = 0;
			ShieldMaxDamage.Value = 0;
			ShieldMinDamage.Value = 0;
			return;
		}
		AbilityTargetUIData value = m_TargetPrecalculatedData.Value;
		if (value.Target == Unit)
		{
			MinDamage.Value = value.MinDamage;
			MaxDamage.Value = value.MaxDamage;
			CanDie.Value = value.MaxDamage >= HitPointTotalLeft.Value;
			return;
		}
		int num;
		object obj;
		if (!UnitState.IsAoETarget.Value)
		{
			num = (m_Ability.CanTargetFromDesiredPosition(Unit) ? 1 : 0);
			if (num == 0)
			{
				obj = null;
				goto IL_0150;
			}
		}
		else
		{
			num = 1;
		}
		obj = m_Ability.GetDamagePrediction(Unit, Game.Instance.VirtualPositionController.GetDesiredPosition(m_Ability.Caster), m_Ability.CreateExecutionContext(Unit));
		goto IL_0150;
		IL_0150:
		DamagePredictionData damagePredictionData = (DamagePredictionData)obj;
		HealPredictionData healPredictionData = ((num != 0) ? m_Ability.GetHealPrediction(Unit) : null);
		if (damagePredictionData != null)
		{
			MinDamage.Value = damagePredictionData.MinDamage;
			MaxDamage.Value = damagePredictionData.MaxDamage;
			CanDie.Value = damagePredictionData.MaxDamage >= HitPointTotalLeft.Value;
		}
		else if (healPredictionData != null)
		{
			MinDamage.Value = -healPredictionData.MinValue;
			MaxDamage.Value = -healPredictionData.MaxValue;
			CanDie.Value = false;
		}
		else
		{
			MinDamage.Value = 0;
			MaxDamage.Value = 0;
			CanDie.Value = false;
		}
		if (IsPLayerEnemy)
		{
			UpdateEnemyShields();
		}
	}

	private void UpdateEnemyShields()
	{
		using (ContextData<DisableStatefulRandomContext>.Request())
		{
			ShieldMaxValue.Value = 0;
			Shield.Value = 0;
			ShieldMaxDamage.Value = 0;
			ShieldMinDamage.Value = 0;
			if (Unit is StarshipEntity starshipEntity && m_Ability.StarshipWeapon != null)
			{
				ShieldDamageData item = AbilityDataHelper.GetStarshipDamagePrediction(starshipEntity, starshipEntity.Position, m_Ability, m_Ability.StarshipWeapon).resultShields;
				ShieldMaxValue.Value = item.MaxShield;
				Shield.Value = item.CurrentShield;
				ShieldMaxDamage.Value = item.MaxDamage;
				ShieldMinDamage.Value = item.MinDamage;
			}
		}
	}
}
