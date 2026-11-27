using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Mechanics;
using Newtonsoft.Json;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public class PartOverwatch : BaseUnitPart, IHashable
{
	[JsonProperty]
	private readonly List<EntityRef<BaseUnitEntity>> m_AttackedUnits = new List<EntityRef<BaseUnitEntity>>();

	[JsonProperty]
	private EntityRef<AreaEffectEntity> m_Area;

	[CanBeNull]
	private AbilityEffectOverwatch m_Settings;

	[CanBeNull]
	public AreaEffectEntity Zone => m_Area.Entity;

	public NodeList OverwatchArea => LiveZone?.CoveredNodes ?? NodeList.Empty;

	[CanBeNull]
	private AreaEffectEntity LiveZone
	{
		get
		{
			AreaEffectEntity entity = m_Area.Entity;
			if (entity == null || entity.IsDisposed || entity.IsEnded)
			{
				return null;
			}
			if (!(entity.View != null) || entity.View.Shape == null)
			{
				return null;
			}
			return entity;
		}
	}

	public bool Register([NotNull] AbilityEffectOverwatch settings)
	{
		if (m_Settings != null && m_Settings != settings)
		{
			return false;
		}
		m_Settings = settings;
		return true;
	}

	public bool Unregister([NotNull] AbilityEffectOverwatch settings)
	{
		if (m_Settings != settings)
		{
			return false;
		}
		m_Settings = null;
		return true;
	}

	public void SetZone([NotNull] AreaEffectEntity zone)
	{
		m_Area = zone;
		m_AttackedUnits.Clear();
	}

	public void ReconcileAimPose()
	{
		m_Settings?.ReconcileAimPose(base.Owner);
	}

	public bool Contains(BaseUnitEntity unit)
	{
		return LiveZone?.Contains(unit) ?? false;
	}

	public void TryTriggerAttack(BaseUnitEntity target)
	{
		BaseUnitEntity owner = base.Owner;
		if (!owner.LifeState.IsConscious || m_AttackedUnits.Contains(target))
		{
			return;
		}
		AbilityEffectOverwatch settings = m_Settings;
		AreaEffectEntity liveZone = LiveZone;
		if (settings == null || liveZone == null || !settings.IsTargetAllowed(liveZone, target))
		{
			return;
		}
		AbilityData abilityOnTrigger = settings.GetAbilityOnTrigger(owner);
		if (abilityOnTrigger == null)
		{
			PFLog.Default.Warning("Overwatch shot by {0} has no trigger ability left, so no stored shot was spent", owner);
			return;
		}
		UnitOverwatchAttackParams unitOverwatchAttackParams = new UnitOverwatchAttackParams(abilityOnTrigger, target);
		AbilityData.UnavailabilityReasonType? unavailableReason;
		if (!owner.Commands.CanRun(unitOverwatchAttackParams))
		{
			PFLog.Default.Warning("Overwatch shot at {0} was refused before it started, so no stored shot was spent", target);
		}
		else if (!abilityOnTrigger.CanTarget(unitOverwatchAttackParams.Target, out unavailableReason))
		{
			PFLog.Default.Warning("Overwatch shot at {0} was refused as a target ({1}), so no stored shot was spent", target, unavailableReason);
		}
		else if (settings.TrySpendStoredShot(owner))
		{
			owner.Commands.AddToQueue(unitOverwatchAttackParams);
			m_AttackedUnits.Add(target);
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		List<EntityRef<BaseUnitEntity>> attackedUnits = m_AttackedUnits;
		if (attackedUnits != null)
		{
			for (int i = 0; i < attackedUnits.Count; i++)
			{
				EntityRef<BaseUnitEntity> obj = attackedUnits[i];
				Hash128 val2 = StructHasher<EntityRef<BaseUnitEntity>>.GetHash128(ref obj);
				result.Append(ref val2);
			}
		}
		EntityRef<AreaEffectEntity> obj2 = m_Area;
		Hash128 val3 = StructHasher<EntityRef<AreaEffectEntity>>.GetHash128(ref obj2);
		result.Append(ref val3);
		return result;
	}
}
