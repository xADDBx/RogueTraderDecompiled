using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Enums.Sound;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[AllowedOn(typeof(BlueprintBuff))]
[TypeId("d8e43a975cd07514a921adac8c52057c")]
public class BuffAnimationActEventTrigger : UnitBuffComponentDelegate, IAnimationEventHandler<EntitySubscriber>, IAnimationEventHandler, ISubscriber<IMechanicEntity>, ISubscriber, IEventTag<IAnimationEventHandler, EntitySubscriber>, IHashable
{
	private class ComponentData : IEntityFactComponentTransientData
	{
		public Int2? LastCell;
	}

	[SerializeField]
	[Tooltip("Run these actions on each Act animation event fired by the owner")]
	private ActionList m_Actions;

	[SerializeField]
	[Tooltip("Also fire outside of combat")]
	private bool m_AllowNotInCombat;

	[SerializeField]
	[Tooltip("Fire only while the owner moves along a path, at most once per path cell it heads into. A walk loop longer than a cell (a diagonal step) fires Act twice per cell; the extra events are skipped")]
	private bool m_OncePerPathCell;

	public void HandleAnimationEvent(MappedAnimationEventType eventType)
	{
		if (eventType == MappedAnimationEventType.Act && (base.Owner.IsInCombat || m_AllowNotInCombat) && (!m_OncePerPathCell || TryClaimPathCell()))
		{
			base.Fact.RunActionInContext(m_Actions, base.Owner);
		}
	}

	private bool TryClaimPathCell()
	{
		UnitMovementAgentBase unitMovementAgentBase = base.Owner.View.Or(null)?.MovementAgent;
		if (unitMovementAgentBase == null || unitMovementAgentBase.Path == null)
		{
			return false;
		}
		Vector2 nextWaypoint = unitMovementAgentBase.NextWaypoint;
		Int2 nearestNodeCoords = new Vector3(nextWaypoint.x, base.Owner.Position.y, nextWaypoint.y).GetNearestNodeCoords();
		ComponentData componentData = RequestTransientData<ComponentData>();
		if (componentData.LastCell == nearestNodeCoords)
		{
			return false;
		}
		componentData.LastCell = nearestNodeCoords;
		return true;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
