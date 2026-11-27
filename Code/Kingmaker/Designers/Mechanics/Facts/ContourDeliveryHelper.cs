using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.Utility;
using UnityEngine.Pool;

namespace Kingmaker.Designers.Mechanics.Facts;

public static class ContourDeliveryHelper
{
	public static void CollectCoreNodes(in OrientedPatternData pattern, [CanBeNull] MechanicEntity target, [CanBeNull] CustomGridNodeBase targetNode, HashSet<CustomGridNodeBase> coreOut)
	{
		if (pattern.IsEmpty)
		{
			CollectCoreNodesFromTarget(target, targetNode, coreOut);
			return;
		}
		foreach (CustomGridNodeBase node in pattern.Nodes)
		{
			coreOut.Add(node);
		}
	}

	public static void CollectCoreNodes(in OrientedPatternData pattern, [CanBeNull] MechanicEntity target, [CanBeNull] CustomGridNodeBase targetNode, HashSet<CustomGridNodeBase> coreOut, [CanBeNull] out TargetWrapper anchor)
	{
		CollectCoreNodes(in pattern, target, targetNode, coreOut);
		anchor = (pattern.IsEmpty ? GetTargetAnchor(target, targetNode) : ((pattern.ApplicationNode != null) ? new TargetWrapper(pattern.ApplicationNode.Vector3Position) : null));
	}

	public static void CollectCoreNodesFromTarget([CanBeNull] MechanicEntity target, [CanBeNull] CustomGridNodeBase targetNode, HashSet<CustomGridNodeBase> coreOut)
	{
		if (target != null)
		{
			CollectCoreNodesFromEntity(target, coreOut);
		}
		else if (targetNode != null)
		{
			coreOut.Add(targetNode);
		}
	}

	public static void CollectCoreNodesFromTarget([CanBeNull] MechanicEntity target, [CanBeNull] CustomGridNodeBase targetNode, HashSet<CustomGridNodeBase> coreOut, [CanBeNull] out TargetWrapper anchor)
	{
		CollectCoreNodesFromTarget(target, targetNode, coreOut);
		anchor = GetTargetAnchor(target, targetNode);
	}

	[CanBeNull]
	private static TargetWrapper GetTargetAnchor([CanBeNull] MechanicEntity target, [CanBeNull] CustomGridNodeBase targetNode)
	{
		if (target == null)
		{
			if (targetNode == null)
			{
				return null;
			}
			return new TargetWrapper(targetNode.Vector3Position);
		}
		return new TargetWrapper(target);
	}

	public static void CollectCoreNodesFromEntity([NotNull] MechanicEntity entity, HashSet<CustomGridNodeBase> coreOut)
	{
		foreach (CustomGridNodeBase occupiedNode in entity.GetOccupiedNodes())
		{
			coreOut.Add(occupiedNode);
		}
	}

	public static void DeliverAroundCore(MechanicEntity caster, HashSet<CustomGridNodeBase> coreNodes, ReferenceArrayProxy<BlueprintAbility> abilities, [CanBeNull] AbilityExecutionContext sourceCast, [CanBeNull] TargetWrapper anchor = null)
	{
		if (caster == null || abilities.Length == 0)
		{
			return;
		}
		using PatternContour patternContour = PatternContour.Build(caster, sourceCast?.Ability, coreNodes);
		if (patternContour.IsEmpty)
		{
			return;
		}
		List<TargetWrapper> value;
		using (CollectionPool<List<TargetWrapper>, TargetWrapper>.Get(out value))
		{
			patternContour.CollectCellDeliveriesTargets(value);
			DeliverToTargets(caster, value, abilities, sourceCast, anchor);
		}
	}

	public static void DeliverToTargets(MechanicEntity caster, IReadOnlyList<TargetWrapper> targets, ReferenceArrayProxy<BlueprintAbility> abilities, [CanBeNull] AbilityExecutionContext sourceCast, [CanBeNull] TargetWrapper anchor = null)
	{
		if (caster == null || targets == null || targets.Count == 0 || abilities.Length == 0)
		{
			return;
		}
		HandedCastData handedCast = new HandedCastData
		{
			DealtDamage = (sourceCast?.HandedCast?.DealtDamage ?? sourceCast?.DealtDamage ?? 0),
			DamagedTargetsCount = (sourceCast?.HandedCast?.DamagedTargetsCount ?? sourceCast?.DamagedTargetsCount ?? 0)
		};
		foreach (BlueprintAbility item in abilities)
		{
			if (item != null)
			{
				AbilityData abilityData = caster.Facts.Get<Ability>(item)?.Data ?? new AbilityData(item, caster);
				if (item.GetComponent<ContourTargetsAbility>() != null)
				{
					CastToTargets(abilityData, anchor, targets, handedCast);
				}
				else
				{
					ApplyToTargets(abilityData, targets, handedCast);
				}
			}
		}
	}

	private static AbilityExecutionContext CreateContourContext(AbilityData abilityData, TargetWrapper target, HandedCastData handedCast)
	{
		AbilityExecutionContext abilityExecutionContext = abilityData.CreateExecutionContext(target);
		abilityExecutionContext.HandedCast = handedCast;
		return abilityExecutionContext;
	}

	private static void ApplyToTargets(AbilityData abilityData, IReadOnlyList<TargetWrapper> targets, HandedCastData handedCast)
	{
		IEnumerable<AbilityApplyEffect> enabledComponents = abilityData.Blueprint.GetEnabledComponents<AbilityApplyEffect>();
		foreach (TargetWrapper target in targets)
		{
			if (target.HasEntity)
			{
				AbilityExecutionProcess.ApplyEffectHit(CreateContourContext(abilityData, target, handedCast), new AbilityDeliveryTarget(target), enabledComponents, null, instant: true);
			}
		}
	}

	private static void CastToTargets(AbilityData abilityData, [CanBeNull] TargetWrapper anchor, IReadOnlyList<TargetWrapper> targets, HandedCastData handedCast)
	{
		if (anchor == null)
		{
			PFLog.Default.Error(abilityData.Blueprint, "Contour delivery has no anchor to be cast as an ability");
			return;
		}
		if (handedCast.Targets == null)
		{
			handedCast.Targets = new List<TargetWrapper>(targets.Count);
			foreach (TargetWrapper target in targets)
			{
				handedCast.Targets.Add(target);
			}
		}
		AbilityExecutionContext abilityExecutionContext = CreateContourContext(abilityData, anchor, handedCast);
		abilityExecutionContext.IsForced = true;
		abilityData.Cast(abilityExecutionContext);
	}
}
