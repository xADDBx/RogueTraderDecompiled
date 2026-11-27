using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility.DotNetExtensions;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public class UnitPartPassThroughMarkedUnits : BaseUnitPart, IHashable
{
	private readonly List<BlueprintUnitFact> _marks = new List<BlueprintUnitFact>();

	public bool CanPassThrough([CanBeNull] MechanicEntity other)
	{
		if (other == null || other.IsDisposed)
		{
			return false;
		}
		for (int i = 0; i < _marks.Count; i++)
		{
			if (other.Facts.Get(_marks[i]) != null)
			{
				return true;
			}
		}
		return false;
	}

	public void RegisterMark([CanBeNull] BlueprintUnitFact mark)
	{
		if (mark != null)
		{
			_marks.Add(mark);
		}
	}

	public void UnregisterMark([CanBeNull] BlueprintUnitFact mark)
	{
		if (mark != null)
		{
			_marks.Remove(mark);
			if (_marks.Empty())
			{
				RemoveSelf();
			}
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
