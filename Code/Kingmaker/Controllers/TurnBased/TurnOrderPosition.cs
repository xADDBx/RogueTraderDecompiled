using System;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Mechanics.Entities;
using Kingmaker.UnitLogic.Squads;
using Newtonsoft.Json;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.Controllers.TurnBased;

public class TurnOrderPosition : IHashable
{
	[JsonProperty]
	private EntityRef<MechanicEntity> _positionOwner;

	[JsonProperty]
	private double? _lastActualPriority;

	public double? Priority
	{
		get
		{
			if (_lastActualPriority.HasValue)
			{
				return GetLivePriority(_positionOwner.Entity) ?? _lastActualPriority;
			}
			return null;
		}
	}

	public void UpdateLastActualPriority()
	{
		if (_lastActualPriority.HasValue)
		{
			double? livePriority = GetLivePriority(_positionOwner.Entity);
			if (livePriority.HasValue)
			{
				double valueOrDefault = livePriority.GetValueOrDefault();
				_lastActualPriority = valueOrDefault;
			}
		}
	}

	public void SetNewPositionOwner([CanBeNull] MechanicEntity positionOwner)
	{
		_positionOwner = positionOwner;
		_lastActualPriority = ((positionOwner == null) ? null : new double?(GetLivePriority(positionOwner) ?? positionOwner.Initiative.TurnOrderPriority));
	}

	public void Reset()
	{
		_positionOwner = null;
		_lastActualPriority = null;
	}

	private static double? GetLivePriority([CanBeNull] MechanicEntity owner)
	{
		if (owner is UnitSquad unitSquad)
		{
			double? result = null;
			{
				foreach (UnitReference unit in unitSquad.Units)
				{
					BaseUnitEntity baseUnitEntity = unit.ToBaseUnitEntity();
					if (baseUnitEntity != null && baseUnitEntity.IsInCombat && !baseUnitEntity.Initiative.Empty)
					{
						double turnOrderPriority = baseUnitEntity.Initiative.TurnOrderPriority;
						double value;
						if (result.HasValue)
						{
							double valueOrDefault = result.GetValueOrDefault();
							value = Math.Min(valueOrDefault, turnOrderPriority);
						}
						else
						{
							value = turnOrderPriority;
						}
						result = value;
					}
				}
				return result;
			}
		}
		if (owner == null || !owner.IsInCombat || owner.Initiative.Empty)
		{
			return null;
		}
		return owner.Initiative.TurnOrderPriority;
	}

	public virtual Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		EntityRef<MechanicEntity> obj = _positionOwner;
		Hash128 val = StructHasher<EntityRef<MechanicEntity>>.GetHash128(ref obj);
		result.Append(ref val);
		if (_lastActualPriority.HasValue)
		{
			double val2 = _lastActualPriority.Value;
			result.Append(ref val2);
		}
		return result;
	}
}
