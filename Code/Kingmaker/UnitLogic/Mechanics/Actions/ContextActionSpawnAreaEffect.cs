using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers;
using Kingmaker.Designers.EventConditionActionSystem.ContextData;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Mechanics.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using UnityEngine;
using UnityEngine.Serialization;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("4e5ac5e97bccb29429a528734d2051b2")]
public class ContextActionSpawnAreaEffect : ContextAction
{
	[SerializeField]
	[FormerlySerializedAs("AreaEffect")]
	private BlueprintAbilityAreaEffectReference m_AreaEffect;

	public ContextDurationValue DurationValue;

	public bool OnUnit;

	[Tooltip("Set FactData ContextData as SourceFact")]
	public bool SetSourceFact;

	[SerializeField]
	[KDB("Если в целевой точке уже есть такая же зона, то новая не спавнится, а только обнуляется ее продолжительность")]
	private bool m_RefreshExisting;

	public BlueprintAbilityAreaEffect AreaEffect => m_AreaEffect?.Get();

	public override string GetCaption()
	{
		string arg = ((AreaEffect != null) ? AreaEffect.ToString() : "<undefined>");
		string arg2 = (m_RefreshExisting ? " (or refresh existing)" : "");
		return $"Spawn{arg2} {arg} for {DurationValue}";
	}

	protected override void RunAction()
	{
		if ((bool)ContextData<UnitHelper.PreviewUnit>.Current || base.Context.MaybeCaster.IsPreview())
		{
			return;
		}
		if (m_RefreshExisting && !OnUnit)
		{
			AreaEffectEntity areaEffectEntity = FindExistingAreaAt(base.Target.Point);
			if (areaEffectEntity != null)
			{
				areaEffectEntity.ResetLifetime();
				return;
			}
		}
		TimeSpan seconds = DurationValue.Calculate(base.Context).Seconds;
		AreaEffectEntity areaEffectEntity2 = (OnUnit ? AreaEffectsController.SpawnAttachedToTarget(base.Context, AreaEffect, (BaseUnitEntity)base.Target.Entity, seconds) : AreaEffectsController.Spawn(base.Context, AreaEffect, base.Target, seconds));
		if (SetSourceFact && areaEffectEntity2 != null && ContextData<FactData>.Current?.Fact is UnitFact { SourceFact: { } sourceFact } unitFact && sourceFact.Owner is Entity)
		{
			areaEffectEntity2.SourceFact = new EntityFactRef(unitFact.SourceFact);
		}
		if (areaEffectEntity2 == null || base.AbilityContext == null)
		{
			return;
		}
		foreach (BaseUnitEntity u in Game.Instance.State.AllBaseUnits)
		{
			if (!u.LifeState.IsDead && u.IsInGame && !areaEffectEntity2.Blueprint.IsAllArea && areaEffectEntity2.Contains(u) && (areaEffectEntity2.AffectEnemies || !base.AbilityContext.Caster.IsEnemy(u)))
			{
				EventBus.RaiseEvent(delegate(IApplyAbilityEffectHandler h)
				{
					h.OnTryToApplyAbilityEffect(base.AbilityContext, new AbilityDeliveryTarget(u));
				});
			}
		}
	}

	private AreaEffectEntity FindExistingAreaAt(Vector3 point)
	{
		foreach (AreaEffectEntity areaEffect in Game.Instance.State.AreaEffects)
		{
			if (areaEffect.Blueprint == AreaEffect && !areaEffect.IsEnded && areaEffect.Contains(point))
			{
				return areaEffect;
			}
		}
		return null;
	}
}
