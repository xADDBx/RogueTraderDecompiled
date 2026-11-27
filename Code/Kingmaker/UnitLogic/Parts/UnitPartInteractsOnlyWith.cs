using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility.DotNetExtensions;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public class UnitPartInteractsOnlyWith : UnitPart, IHashable
{
	private readonly struct Entry : IEquatable<Entry>
	{
		private readonly EntityFactRef _factRef;

		private readonly BlueprintComponentReference<InteractsOnlyWithCaster> _componentRef;

		public EntityFact Fact => _factRef;

		[CanBeNull]
		public MechanicEntity AllowedInteractor => Fact?.MaybeContext?.MaybeCaster;

		public Entry(EntityFact fact, InteractsOnlyWithCaster component)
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

	private readonly HashSet<Entry> m_Entries = new HashSet<Entry>();

	public void AddEntry(EntityFact fact, InteractsOnlyWithCaster component)
	{
		if (!m_Entries.Add(new Entry(fact, component)))
		{
			throw new InvalidOperationException("Already registered");
		}
	}

	public void RemoveEntry(EntityFact fact, InteractsOnlyWithCaster component)
	{
		m_Entries.Remove(new Entry(fact, component));
		if (m_Entries.Empty())
		{
			RemoveSelf();
		}
	}

	public bool Allows([CanBeNull] Entity interactor)
	{
		if (m_Entries.Empty())
		{
			return true;
		}
		if (!(interactor is BaseUnitEntity baseUnitEntity))
		{
			return true;
		}
		if (baseUnitEntity == base.Owner)
		{
			return true;
		}
		foreach (Entry entry in m_Entries)
		{
			if (entry.AllowedInteractor == baseUnitEntity)
			{
				return true;
			}
		}
		return false;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
