using System.Collections.Generic;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Enums;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[AllowedOn(typeof(BlueprintUnitFact))]
[TypeId("4c019473a57e9ee489c0c86e241ef5d6")]
[KDB("Триггер, который срабатывает, когда сущность заходит на клетку, принадлежающую разрушаемому каверу. Работает только для сущностей с фичей CanPassThroughDestructibleCovers т.к. только они могут заходить на разрушаемые кавера.")]
public class StepOnDestructibleCoverTrigger : UnitFactComponentDelegate, IUnitMovementHandler, ISubscriber<IBaseUnitEntity>, ISubscriber, IUnitGetAbilityJump, IHashable
{
	private class ComponentData : IEntityFactComponentTransientData
	{
		public readonly HashSet<DestructibleEntity> SteppedOnDestructibleCovers = new HashSet<DestructibleEntity>();
	}

	[SerializeField]
	private ActionList _moveThroughActions;

	[KDB("Должен ли кавер уничтожиться после вхождение в него сущностью. Отработает ПОСЛЕ _moveThroughActions")]
	[SerializeField]
	public bool _destroyCoverOnEntrance;

	public void HandleWaypointUpdate(int index)
	{
		if (TryGetMovingOwner(out var unit))
		{
			ComponentData componentData = RequestTransientData<ComponentData>();
			if (index == 1)
			{
				componentData.SteppedOnDestructibleCovers.Clear();
			}
			StepOnCoversUnderUnit(unit, componentData);
		}
	}

	public void HandleMovementComplete()
	{
		ComponentData componentData = RequestTransientData<ComponentData>();
		if (TryGetMovingOwner(out var unit))
		{
			StepOnCoversUnderUnit(unit, componentData);
		}
		componentData.SteppedOnDestructibleCovers.Clear();
	}

	public void HandleUnitJumpFinished()
	{
		HandleMovementComplete();
	}

	private bool TryGetMovingOwner(out BaseUnitEntity unit)
	{
		unit = ContextData<EventInvoker>.Current?.InvokerEntity as BaseUnitEntity;
		if (unit != null && base.Fact.Owner == unit)
		{
			return !unit.LifeState.IsDead;
		}
		return false;
	}

	private void StepOnCoversUnderUnit(BaseUnitEntity unit, ComponentData data)
	{
		foreach (CustomGridNodeBase occupiedNode in unit.GetOccupiedNodes())
		{
			DestructibleEntity destructibleCover = occupiedNode.GetDestructibleCover();
			if (destructibleCover != null && data.SteppedOnDestructibleCovers.Add(destructibleCover))
			{
				using (base.Context.GetDataScope(destructibleCover.ToITargetWrapper()))
				{
					_moveThroughActions?.Run();
				}
				if (_destroyCoverOnEntrance)
				{
					TryDestructCover(destructibleCover);
				}
			}
		}
	}

	private static void TryDestructCover(DestructibleEntity cover)
	{
		if (cover.IsInGame && cover.DestructionStages.Stage != DestructionStage.Destroyed)
		{
			cover.Health.SetDamage(cover.Health.MaxHitPoints);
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
