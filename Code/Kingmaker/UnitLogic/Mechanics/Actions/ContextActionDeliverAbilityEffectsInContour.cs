using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.Utility;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[KDB("Дизайнерское действие: доставляет эффекты заданных абилок в каждую клетку контура, построенного вокруг выбранного\r\nцентра — паттерна каста, цели этого действия или кастера — переиспользуя общую доставку по контуру (та же сборка\r\nконтура и доставка, что и у кистоун-пассива ContourDeliverAbilityEffectsOnCast). Это переиспользуемый\r\nпримитив доставки по контуру (на нём строится Thunderous Echo): вставляется в эффект абилки, чтобы абилка сама\r\nраздавала эффекты по контуру (тогда её нужно добавить в исключения кистоуна, чтобы тот не сработал вторым).")]
[TypeId("f78bdf379209c0b4c82fd6bad02345c7")]
public class ContextActionDeliverAbilityEffectsInContour : ContextAction, IContourCoreProvider, IContourProvider
{
	public enum ContourCenterSource
	{
		Pattern,
		Target,
		Caster
	}

	[KDB("Откуда строить контур: Pattern — вокруг паттерна каста; Target — вокруг цели действия; Caster — вокруг кастера.")]
	public ContourCenterSource Center;

	[KDB("Абилки, эффекты которых доставляются в каждую клетку контура (без повторного каста).")]
	[SerializeField]
	private BlueprintAbilityReference[] m_DeliveredAbilities = new BlueprintAbilityReference[0];

	public ReferenceArrayProxy<BlueprintAbility> ContourAbilities
	{
		get
		{
			BlueprintReference<BlueprintAbility>[] deliveredAbilities = m_DeliveredAbilities;
			return deliveredAbilities;
		}
	}

	public bool MatchesForPreview(AbilityData ability)
	{
		return true;
	}

	public override string GetCaption()
	{
		object arg = Center;
		BlueprintAbilityReference[] deliveredAbilities = m_DeliveredAbilities;
		return $"Deliver ability effects in contour around {arg} ({((deliveredAbilities != null) ? deliveredAbilities.Length : 0)} abilities)";
	}

	protected override void RunAction()
	{
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		if (maybeCaster == null)
		{
			Element.LogError(this, "Caster is missing");
			return;
		}
		TargetWrapper target = base.Target;
		OrientedPatternData pattern = base.AbilityContext?.Pattern ?? OrientedPatternData.Empty;
		HashSet<CustomGridNodeBase> value;
		using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			CollectCoreNodes(in pattern, maybeCaster, target, value, out var anchor);
			ContourDeliveryHelper.DeliverAroundCore(maybeCaster, value, ContourAbilities, base.AbilityContext, anchor);
		}
	}

	public void CollectContourCore(OrientedPatternData corePattern, MechanicEntity caster, TargetWrapper target, HashSet<CustomGridNodeBase> coreOut)
	{
		if (caster != null)
		{
			CollectCoreNodes(in corePattern, caster, target, coreOut, out var _);
		}
	}

	private void CollectCoreNodes(in OrientedPatternData pattern, MechanicEntity caster, [CanBeNull] TargetWrapper target, HashSet<CustomGridNodeBase> coreNodes, [CanBeNull] out TargetWrapper anchor)
	{
		switch (Center)
		{
		case ContourCenterSource.Pattern:
			ContourDeliveryHelper.CollectCoreNodes(in pattern, target?.Entity, target?.NearestNode, coreNodes, out anchor);
			break;
		case ContourCenterSource.Target:
			ContourDeliveryHelper.CollectCoreNodesFromTarget(target?.Entity, target?.NearestNode, coreNodes, out anchor);
			break;
		case ContourCenterSource.Caster:
			ContourDeliveryHelper.CollectCoreNodesFromEntity(caster, coreNodes);
			anchor = new TargetWrapper(caster);
			break;
		default:
			throw new ArgumentOutOfRangeException("Center", Center, $"Bad center source: {Center}");
		}
	}
}
