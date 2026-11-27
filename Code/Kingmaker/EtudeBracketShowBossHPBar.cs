using System;
using Kingmaker.AreaLogic.Etudes;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.EntitySystem.Properties;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.UnitLogic.Progression.Features;
using Kingmaker.Utility.Attributes;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker;

[Serializable]
[TypeId("ef9796d80f0522b49853347f73ed1ccd")]
public class EtudeBracketShowBossHPBar : EtudeBracketTrigger, IAreaActivationHandler, ISubscriber, IUnitHandler, IUnitSpawnHandler, ISubscriber<IAbstractUnitEntity>, IBossHPBarResyncHandler, IHashable
{
	[SerializeField]
	private LocalizedString BossName;

	[SerializeReference]
	public MechanicEntityEvaluator Unit;

	public bool ShowThresholdMark;

	[ShowIf("ShowThresholdMark")]
	[SerializeField]
	private BlueprintFeatureReference m_ThresholdFeature;

	[ShowIf("ShowThresholdMark")]
	public ContextPropertyName ThresholdHPProperty = ContextPropertyName.Dice1;

	protected override void OnEnter()
	{
		if (!Show())
		{
			PFLog.Etudes.Log("Boss unit is not spawned yet for " + GetType().Name + " in " + base.Fact.Blueprint.name + ", waiting for it to spawn");
		}
	}

	protected override void OnExit()
	{
		Hide();
	}

	protected override void OnResume()
	{
		Show();
	}

	public void OnAreaActivated()
	{
		Show();
	}

	public void HandleBossHPBarResync()
	{
		if (EtudeBracketTrigger.IsEntered)
		{
			Show();
		}
	}

	public void HandleUnitSpawned()
	{
		BaseUnitEntity baseUnitEntity = EventInvokerExtensions.BaseUnitEntity;
		if (baseUnitEntity != null && Unit.TryGetValue(out var value) && value == baseUnitEntity)
		{
			Show();
		}
	}

	public void HandleUnitDestroyed()
	{
		if (EventInvokerExtensions.BaseUnitEntity != null && !Unit.TryGetValue(out var _))
		{
			Hide();
		}
	}

	public void HandleUnitDeath()
	{
	}

	private string GetCounterId()
	{
		return base.Fact.Blueprint.AssetGuid + name;
	}

	private bool Show()
	{
		if (!Unit.TryGetValue(out var boss))
		{
			return false;
		}
		if (boss == null)
		{
			PFLog.Etudes.Log("Boss unit is null for " + GetType().Name + " in " + base.Fact.Blueprint.name);
			return false;
		}
		PartHealth healthPart = boss.GetOptional<PartHealth>();
		if (healthPart == null)
		{
			PFLog.Etudes.Log("Boss unit doesn't have PartHealth for " + GetType().Name + " in " + base.Fact.Blueprint.name);
			return false;
		}
		BlueprintFeature thresholdFeature = ((!ShowThresholdMark) ? null : m_ThresholdFeature?.Get());
		if (ShowThresholdMark && thresholdFeature == null)
		{
			PFLog.Etudes.Log("Threshold feature is not set for " + GetType().Name + " in " + base.Fact.Blueprint.name);
		}
		ContextPropertyName thresholdProperty = ThresholdHPProperty;
		EventBus.RaiseEvent(delegate(IBossHPBarHandler h)
		{
			h.ShowBossHPBar(new ShowBossHPBarUIStruct
			{
				Id = GetCounterId(),
				BossName = BossName,
				CurrentHPGetter = () => healthPart.HitPointsLeft,
				MaxHPGetter = () => healthPart.MaxHitPoints,
				ShowThresholdMark = (thresholdFeature != null),
				NextThresholdHPGetter = ((thresholdFeature != null) ? ((Func<int>)(() => thresholdFeature.GetPropertyValue(thresholdProperty, boss, null))) : null),
				ThresholdFeature = thresholdFeature,
				Boss = boss
			});
		});
		return true;
	}

	private void Hide()
	{
		EventBus.RaiseEvent(delegate(IBossHPBarHandler h)
		{
			h.HideBossHPBar(GetCounterId());
		});
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
