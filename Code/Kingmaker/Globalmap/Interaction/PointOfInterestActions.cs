using System;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence.JsonUtility;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Globalmap.Interaction;

[Serializable]
public class PointOfInterestActions : BasePointOfInterest, IHashable
{
	public new BlueprintPointOfInterestActions Blueprint => (BlueprintPointOfInterestActions)base.Blueprint;

	public PointOfInterestActions(BlueprintPointOfInterestActions blueprint)
		: base(blueprint)
	{
	}

	public PointOfInterestActions(JsonConstructorMark _)
		: base(_)
	{
	}

	public override void Interact(MechanicEntity entity)
	{
		if (base.Status != ExplorationStatus.Explored)
		{
			base.Interact(entity);
			if (!Blueprint.IsRepeating)
			{
				ChangeStatusToInteracted();
			}
			ActionsHolder interactActionsHolder = Blueprint.InteractActionsHolder;
			if (interactActionsHolder != null && interactActionsHolder.HasActions)
			{
				interactActionsHolder.Run();
			}
			ShowNotification();
		}
	}

	private void ShowNotification()
	{
		string text = Blueprint.InteractNotification;
		if (!string.IsNullOrEmpty(text))
		{
			EventBus.RaiseEvent(delegate(IWarningNotificationUIHandler h)
			{
				h.HandleWarning(text);
			});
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
