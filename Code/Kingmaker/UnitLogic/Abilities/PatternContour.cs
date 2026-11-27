using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.Utility;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Abilities;

public readonly struct PatternContour : IDisposable
{
	[CanBeNull]
	private readonly HashSet<CustomGridNodeBase> _cells;

	[CanBeNull]
	private readonly HashSet<CustomGridNodeBase> _core;

	[CanBeNull]
	private readonly MechanicEntity _caster;

	private readonly bool _affectsCaster;

	private readonly bool _excludeCore;

	[CanBeNull]
	public IReadOnlyCollection<CustomGridNodeBase> Cells => _cells;

	public bool IsEmpty
	{
		get
		{
			if (_cells != null)
			{
				return _cells.Count == 0;
			}
			return true;
		}
	}

	private PatternContour([NotNull] HashSet<CustomGridNodeBase> cells, [CanBeNull] HashSet<CustomGridNodeBase> core, [CanBeNull] MechanicEntity caster, bool affectsCaster, bool excludeCore)
	{
		_cells = cells;
		_core = core;
		_caster = caster;
		_affectsCaster = affectsCaster;
		_excludeCore = excludeCore;
	}

	public static PatternContour Build([NotNull] MechanicEntity caster, [CanBeNull] AbilityData ability, [CanBeNull] HashSet<CustomGridNodeBase> core)
	{
		return Build(RuleCalculatePatternContour.Calculate(caster, ability), core, caster.Position);
	}

	public static PatternContour Build([NotNull] RuleCalculatePatternContour rule, [CanBeNull] HashSet<CustomGridNodeBase> core, Vector3 casterPosition)
	{
		MechanicEntity concreteInitiator = rule.ConcreteInitiator;
		bool excludeCore = !rule.IncludeCorePattern;
		PatternContour result = new PatternContour(CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(), core, concreteInitiator, rule.AffectsCaster, excludeCore);
		if (concreteInitiator == null || core == null || core.Count == 0)
		{
			return result;
		}
		GridPatterns.BuildContour(core, rule.Range, rule.IncludeDiagonal, excludeCore, result._cells);
		if (!rule.AffectsCaster)
		{
			foreach (CustomGridNodeBase occupiedNode in concreteInitiator.GetOccupiedNodes(casterPosition))
			{
				result._cells.Remove(occupiedNode);
			}
		}
		result._cells.RemoveWhere((CustomGridNodeBase node) => !node.Walkable && !node.ContainsUnit() && !node.IsDestructibleCoverCell());
		return result;
	}

	public void CollectCellDeliveriesTargets(List<TargetWrapper> result)
	{
		if (IsEmpty)
		{
			return;
		}
		foreach (CustomGridNodeBase cell in _cells)
		{
			MechanicEntity target = GetTarget(cell);
			result.Add((target != null) ? new TargetWrapper(cell.Vector3Position, null, target) : new TargetWrapper(cell.Vector3Position));
		}
	}

	public void Dispose()
	{
		if (_cells != null)
		{
			CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Release(_cells);
		}
	}

	[CanBeNull]
	private MechanicEntity GetTarget(CustomGridNodeBase node)
	{
		BaseUnitEntity[] allUnits = node.GetAllUnits();
		if (allUnits != null)
		{
			BaseUnitEntity[] array = allUnits;
			foreach (BaseUnitEntity baseUnitEntity in array)
			{
				if (IsTarget(baseUnitEntity))
				{
					return baseUnitEntity;
				}
			}
		}
		DestructibleEntity destructibleCover = node.GetDestructibleCover();
		if (!IsTarget(destructibleCover))
		{
			return null;
		}
		return destructibleCover;
	}

	private bool IsTarget([CanBeNull] BaseUnitEntity unit)
	{
		if (unit != null && !unit.IsExtra && (unit != _caster || _affectsCaster))
		{
			if (_excludeCore)
			{
				return !OccupiesCore(unit, _core);
			}
			return true;
		}
		return false;
	}

	private bool IsTarget([CanBeNull] DestructibleEntity cover)
	{
		if (cover.IsIntactCover())
		{
			if (_excludeCore)
			{
				return !OccupiesCore(cover, _core);
			}
			return true;
		}
		return false;
	}

	private static bool OccupiesCore(MechanicEntity unit, HashSet<CustomGridNodeBase> core)
	{
		foreach (CustomGridNodeBase occupiedNode in unit.GetOccupiedNodes())
		{
			if (core.Contains(occupiedNode))
			{
				return true;
			}
		}
		return false;
	}
}
