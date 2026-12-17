using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public class PartUntargetableByAbilityGroups : MechanicEntityPart, IHashable
{
	private readonly struct Entry : IEquatable<Entry>
	{
		private readonly EntityFactRef _factRef;

		private readonly BlueprintComponentReference<UntargetableByAbilityGroups> _componentRef;

		public UntargetableByAbilityGroups Component => _componentRef.Get();

		public Entry(EntityFact fact, UntargetableByAbilityGroups component)
		{
			_factRef = fact;
			_componentRef = component;
		}

		public bool Equals(Entry other)
		{
			if (_factRef.Equals(other._factRef))
			{
				return _componentRef.Equals(other._componentRef);
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (obj is Entry other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(_factRef, _componentRef);
		}
	}

	private readonly HashSet<Entry> _entries = new HashSet<Entry>();

	public bool IsBlocked(IEnumerable<BlueprintAbilityGroup> groups)
	{
		foreach (Entry entry in _entries)
		{
			if (entry.Component.IsBlocked(groups))
			{
				return true;
			}
		}
		return false;
	}

	public void Register(EntityFact fact, UntargetableByAbilityGroups component)
	{
		if (!_entries.Add(new Entry(fact, component)))
		{
			throw new InvalidOperationException("Already registered");
		}
	}

	public void Unregister(EntityFact fact, UntargetableByAbilityGroups component)
	{
		_entries.Remove(new Entry(fact, component));
		if (_entries.Count == 0)
		{
			RemoveSelf();
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
