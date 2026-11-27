using System;
using System.Collections.Generic;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;

namespace Warhammer.SpaceCombat.AI;

public class AbilityValueCache
{
	private readonly struct CacheKey : IEquatable<CacheKey>
	{
		public readonly CustomGridNodeBase node;

		public readonly int direction;

		public readonly Ability ability;

		public CacheKey(CustomGridNodeBase node, int direction, Ability ability)
		{
			this.node = node;
			this.direction = direction;
			this.ability = ability;
		}

		public bool Equals(CacheKey other)
		{
			if (node == other.node && direction == other.direction)
			{
				return ability == other.ability;
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (obj is CacheKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(node, direction, ability);
		}
	}

	private Dictionary<CacheKey, int> cache = new Dictionary<CacheKey, int>();

	private readonly AbilityValueCalculator valueCalculator;

	public AbilityValueCache(AbilityValueCalculator valueCalculator)
	{
		this.valueCalculator = valueCalculator;
	}

	public int GetValue(ShipPath.DirectionalPathNode pathNode, Ability ability)
	{
		CacheKey key = new CacheKey(pathNode.node, pathNode.direction, ability);
		if (!cache.TryGetValue(key, out var value))
		{
			value = valueCalculator.Calculate(pathNode, ability);
			cache.Add(key, value);
		}
		return value;
	}
}
