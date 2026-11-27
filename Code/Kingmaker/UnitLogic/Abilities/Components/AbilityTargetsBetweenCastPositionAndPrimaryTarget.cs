using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Properties;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Abilities.Components;

[TypeId("e732dcf2462749efa78dd209fbfe47e6")]
[KDB("Компонент выбора доп. целей, которые находятся на прямой между позицией каста и первичной целью")]
public class AbilityTargetsBetweenCastPositionAndPrimaryTarget : AbilitySelectTarget, IAbilityAoEPatternProvider
{
	private readonly struct LineTargetsCollector : Linecast.ICanTransitionBetweenCells
	{
		private readonly AbilityTargetsBetweenCastPositionAndPrimaryTarget m_OwnerAbility;

		private readonly MechanicEntity m_Caster;

		private readonly int m_StopAtTargetNumber;

		[CanBeNull]
		private readonly List<CustomGridNodeBase> m_LineNodes;

		[CanBeNull]
		private readonly HashSet<TargetWrapper> m_Targets;

		private readonly HashSet<MechanicEntity> m_EncounteredTargets;

		private readonly bool m_CanTargetDestructibles;

		[CanBeNull]
		private readonly MechanicEntity m_PrimaryTarget;

		public LineTargetsCollector(AbilityTargetsBetweenCastPositionAndPrimaryTarget ownerAbility, MechanicEntity caster, [CanBeNull] MechanicEntity primaryTarget, int stopAtTargetNumber, [CanBeNull] List<CustomGridNodeBase> lineNodes, [CanBeNull] HashSet<TargetWrapper> targets, HashSet<MechanicEntity> encounteredTargets, bool canTargetDestructibles)
		{
			m_OwnerAbility = ownerAbility;
			m_Caster = caster;
			m_PrimaryTarget = primaryTarget;
			m_StopAtTargetNumber = stopAtTargetNumber;
			m_LineNodes = lineNodes;
			m_Targets = targets;
			m_EncounteredTargets = encounteredTargets;
			m_CanTargetDestructibles = canTargetDestructibles;
		}

		public bool CanTransitionBetweenCells(CustomGridNodeBase nodeFrom, CustomGridNodeBase nodeTo, Vector3 transitionPosition, float distanceFactor)
		{
			m_LineNodes?.Add(nodeTo);
			if (nodeTo.TryGetUnit(out var unit))
			{
				if (m_OwnerAbility.ShouldTargetEntity(m_Caster, unit, m_CanTargetDestructibles))
				{
					return AddTarget(unit);
				}
				return true;
			}
			DestructibleEntity destructibleCover = nodeTo.GetDestructibleCover();
			if (destructibleCover == null || !m_OwnerAbility.ShouldTargetEntity(m_Caster, destructibleCover, m_CanTargetDestructibles))
			{
				return true;
			}
			if (destructibleCover == m_PrimaryTarget)
			{
				return AddTarget(destructibleCover);
			}
			if (m_OwnerAbility.m_IncludeDestructibles)
			{
				m_Targets?.Add(new TargetWrapper(destructibleCover));
			}
			return true;
		}

		private bool AddTarget(MechanicEntity entity)
		{
			if (!m_EncounteredTargets.Add(entity))
			{
				return true;
			}
			m_Targets?.Add(new TargetWrapper(entity));
			return m_EncounteredTargets.Count < m_StopAtTargetNumber;
		}
	}

	private const int DefaultStopAtTargetNumber = 1;

	[SerializeField]
	private TargetType m_Targets = TargetType.Any;

	[SerializeField]
	private bool m_IncludeDead;

	[SerializeField]
	private bool m_IncludeCaster;

	[SerializeField]
	private bool m_ExcludeUnwalkable;

	[SerializeField]
	[Obsolete]
	[KDB("Брать в качестве цели только первичную цель, без доп. целей (костыль, лучше тогда не брать этот компонент, поэтому обсолет)")]
	private bool m_OnlyPrimary;

	[SerializeField]
	[HideIf("m_OnlyPrimary")]
	[KDB("Обрывать линию на n-ой подряд идущей цели. Цели дальше неё не выбираются и паттерн там же заканчивается")]
	private bool m_StopOnEncounteredTarget;

	[SerializeField]
	[ShowIf("ShowStopAtTargetNumber")]
	[KDB("На какой по счету цели от кастера обрываемся: 1 — ближайшая на пути, 2 — вторая и т.д.")]
	private PropertyCalculator m_StopAtTargetNumber = new PropertyCalculator();

	[SerializeField]
	[KDB("Брать в качестве доп. целей на линии разрушаемые объекты (втч кавера).")]
	private bool m_IncludeDestructibles;

	[SerializeField]
	[ShowIf("CanHavePrimaryTargetPointFallback")]
	[KDB("Если на линии не найдется ни одной реальной цели, то целью эффекта становится сама выбранная клетка (первичной цели). Без этого каст в пустую клетку без целей между не даёт ни одной цели и эффект абилки вообще не запустится.")]
	private bool m_FallbackToPrimaryTargetPoint;

	public bool ExcludeUnwalkable => m_ExcludeUnwalkable;

	public bool IsIgnoreLos => false;

	public bool UseMeleeLos => false;

	public bool IsIgnoreLevelDifference => false;

	public int PatternAngle => 0;

	public bool CalculateAttackFromPatternCentre => false;

	public TargetType Targets => m_Targets;

	public AoEPattern Pattern => null;

	public override bool IncludesNonUnitTargets => Targets != TargetType.Ally;

	public bool IncludesDestructiblesInPattern => m_IncludeDestructibles;

	private bool ShowStopAtTargetNumber
	{
		get
		{
			if (!m_OnlyPrimary)
			{
				return m_StopOnEncounteredTarget;
			}
			return false;
		}
	}

	private bool CanHavePrimaryTargetPointFallback => ((BlueprintAbility)base.OwnerBlueprint).CanTargetPoint;

	public override IEnumerable<TargetWrapper> Select(AbilityExecutionContext context, TargetWrapper anchor)
	{
		HashSet<TargetWrapper> hashSet = TempHashSet.Get<TargetWrapper>();
		MechanicEntity caster = context.Caster;
		if (m_IncludeCaster)
		{
			hashSet.Add(new TargetWrapper(caster));
		}
		if (m_OnlyPrimary)
		{
			MechanicEntity mechanicEntity = (anchor.HasEntity ? anchor.Entity : null);
			if (mechanicEntity == null)
			{
				CustomGridNodeBase nearestNodeXZUnwalkable = anchor.Point.GetNearestNodeXZUnwalkable();
				if (nearestNodeXZUnwalkable != null)
				{
					mechanicEntity = (nearestNodeXZUnwalkable.TryGetUnit(out var unit) ? ((MechanicEntity)unit) : ((MechanicEntity)nearestNodeXZUnwalkable.GetDestructibleCover()));
				}
			}
			if (mechanicEntity != null && ShouldTargetEntity(caster, mechanicEntity, context.Ability.CanTargetCovers()))
			{
				hashSet.Add(new TargetWrapper(mechanicEntity));
			}
		}
		else
		{
			SelectTargetsBetween(context, caster, anchor, hashSet);
		}
		if (CanHavePrimaryTargetPointFallback && m_FallbackToPrimaryTargetPoint && hashSet.Empty())
		{
			hashSet.Add(new TargetWrapper(anchor.Point));
		}
		return hashSet;
	}

	public void OverridePattern(AoEPattern pattern)
	{
	}

	public OrientedPatternData GetOrientedPattern(IAbilityDataProviderForPattern ability, CustomGridNodeBase casterNode, CustomGridNodeBase targetNode, bool coveredTargetsOnly = false)
	{
		List<CustomGridNodeBase> list = TempList.Get<CustomGridNodeBase>();
		if (m_OnlyPrimary)
		{
			list.Add(targetNode);
			return new OrientedPatternData(list, casterNode);
		}
		CreateLinePattern(ability.Data, ability.Caster, casterNode, targetNode, list, null);
		return new OrientedPatternData(list, casterNode);
	}

	private void SelectTargetsBetween(AbilityExecutionContext context, MechanicEntity caster, TargetWrapper anchor, HashSet<TargetWrapper> targets)
	{
		CustomGridNodeBase nearestNodeXZUnwalkable = context.CastPosition.GetNearestNodeXZUnwalkable();
		CustomGridNodeBase bestShootingPosition = context.Ability.GetBestShootingPosition(nearestNodeXZUnwalkable, anchor);
		CustomGridNodeBase nearestNodeXZUnwalkable2 = anchor.Point.GetNearestNodeXZUnwalkable();
		CreateLinePattern(context.Ability, caster, bestShootingPosition, nearestNodeXZUnwalkable2, null, targets);
	}

	private void CreateLinePattern(AbilityData ability, MechanicEntity caster, CustomGridNodeBase castNode, CustomGridNodeBase targetNode, [CanBeNull] List<CustomGridNodeBase> outLineNodes, [CanBeNull] HashSet<TargetWrapper> outTargets)
	{
		HashSet<MechanicEntity> value;
		using (CollectionPool<HashSet<MechanicEntity>, MechanicEntity>.Get(out value))
		{
			bool flag = ability.CanTargetCovers();
			DestructibleEntity destructibleCover = targetNode.GetDestructibleCover();
			DestructibleEntity primaryTarget = ((flag && destructibleCover.IsIntactCover()) ? destructibleCover : null);
			LineTargetsCollector condition = new LineTargetsCollector(this, caster, primaryTarget, GetStopAtTargetNumber(ability), outLineNodes, outTargets, value, flag);
			NNConstraint constraint = (m_ExcludeUnwalkable ? NNConstraint.Default : NNConstraint.None);
			Linecast.LinecastGrid2(castNode.Graph, castNode.Vector3Position, targetNode.Vector3Position, castNode, out var _, constraint, ref condition);
		}
	}

	private int GetStopAtTargetNumber(AbilityData ability)
	{
		if (!m_StopOnEncounteredTarget)
		{
			return int.MaxValue;
		}
		return Mathf.Max(1, m_StopAtTargetNumber.GetValue(new PropertyContext(ability)));
	}

	private bool ShouldTargetEntity(MechanicEntity caster, MechanicEntity entity, bool canTargetDestructibles)
	{
		if (!entity.IsInCombat && (!canTargetDestructibles || !entity.IsIntactDestructible()))
		{
			return false;
		}
		if (!m_IncludeDead && entity != null && entity.IsDeadOrUnconscious)
		{
			return false;
		}
		if ((entity != caster || !m_IncludeCaster) && entity.IsUntargetableFor(caster))
		{
			return false;
		}
		return ((IAbilityAoEPatternProvider)this).CanTargetDueToType(caster, entity);
	}
}
