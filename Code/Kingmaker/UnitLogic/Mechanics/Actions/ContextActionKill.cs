using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Mechanics.Blueprints;
using Kingmaker.UnitLogic.Parts;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("930b32b3226bd714283798d0cc050b71")]
public class ContextActionKill : ContextAction
{
	public UnitDismemberType Dismember;

	[Tooltip("Combat camera does not pan to this death.")]
	public bool DisableCameraFollow;

	protected override void RunAction()
	{
		PartLifeState partLifeState = base.Target.Entity?.GetLifeStateOptional();
		if (partLifeState == null)
		{
			Element.LogError(this, "Invalid target for effect '{0}'", GetType().Name);
		}
		else if (base.Context.MaybeCaster == null || !base.Context.MaybeCaster.IsAttackingGreenNPC(base.Target.Entity))
		{
			EventBus.RaiseEvent(delegate(IUIContextActionKillHandler h)
			{
				h.HandleOnContextActionKill(base.Context.MaybeCaster, base.Target.Entity, base.Context.AssociatedBlueprint as BlueprintMechanicEntityFact, base.Context.SavingThrow);
			});
			EventBus.RaiseEvent((IBaseUnitEntity)(UnitEntity)base.Target.Entity, (Action<IUnitContextActionKillHandler>)delegate(IUnitContextActionKillHandler h)
			{
				h.HandleOnContextActionKill(base.Context.MaybeCaster, base.Target.Entity, base.Context.AssociatedBlueprint as BlueprintMechanicEntityFact, base.Context.SavingThrow);
			}, isCheckRuntime: true);
			partLifeState.MarkedForDeath = true;
			partLifeState.ForceDismember = Dismember;
			if (DisableCameraFollow)
			{
				partLifeState.Owner.GetOrCreate<Kill.DisableCameraFollowUnitPart>();
			}
		}
	}

	public override string GetCaption()
	{
		return $"Kill target. Dismember [{Dismember}]";
	}
}
