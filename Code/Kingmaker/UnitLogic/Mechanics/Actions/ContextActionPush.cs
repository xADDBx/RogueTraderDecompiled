using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Units;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Abilities.Components.AreaEffects;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.Attributes;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility.EditorAttributes;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("d5debd59683c7064fa9393bd52c9a624")]
public class ContextActionPush : ContextAction
{
	public const int MaxAnimatedCells = 5;

	private const float CoincidentPositionThresholdSqr = 0.0001f;

	[InfoBox("Max Range is 5")]
	public ContextValue Cells;

	public bool ProvokeAttackOfOpportunity;

	[SerializeField]
	private bool m_UseFactOwnerAsCaster;

	[SerializeField]
	[HideIf("m_PushToCaster")]
	private bool m_PushBack;

	[SerializeField]
	[HideIf("m_PushBack")]
	[Tooltip("Push the target toward the caster, stopping on the cell next to it. No push when the target is already adjacent.")]
	private bool m_PushToCaster;

	[SerializeField]
	[InfoBox("Push the target sideways (perpendicular to the caster's facing). Side is chosen randomly per push.")]
	private bool m_PushPerpendicular;

	[SerializeField]
	[InfoBox("Run by an area effect on a target outside it: the push flies through any units onto the free cell closest to Cells, back or to a side, never into the area; around corners when no straight line reaches a free cell. No effect elsewhere.")]
	private bool m_PushToNearestFreeCell;

	public override string GetCaption()
	{
		return "Push" + (m_PushToCaster ? " toward caster" : "") + (ProvokeAttackOfOpportunity ? " (provoke AoO)" : "");
	}

	protected override void RunAction()
	{
		if (base.Target.Entity == null)
		{
			Element.LogError(this, "Target unit is missing");
			return;
		}
		if (base.Context.MaybeCaster == null || (m_UseFactOwnerAsCaster && base.Context.MaybeOwner == null))
		{
			Element.LogError(this, "Caster is missing");
			return;
		}
		MechanicEntity caster = (m_UseFactOwnerAsCaster ? base.Context.MaybeOwner : base.Context.MaybeCaster);
		int distance = Cells.Calculate(base.Context);
		if (m_PushToCaster)
		{
			int num = base.TargetEntity.DistanceToInCells(GetCasterRestPoint(caster), caster.SizeRect, caster.Forward);
			distance = Math.Min(distance, num - 1);
			if (distance <= 0)
			{
				return;
			}
		}
		Vector3 fromPoint = GetFromPoint(base.TargetEntity);
		if (m_PushToNearestFreeCell)
		{
			fromPoint = UnitForceMoveController.PushToNearestFreeCell(caster, base.TargetEntity, distance, ContextData<AreaEffectContextData>.Current?.Entity, fromPoint);
		}
		EventBus.RaiseEvent(delegate(IUnitGetAbilityPush h)
		{
			h.HandleUnitResultPush(distance, caster, base.Target.Entity, fromPoint);
		});
	}

	private Vector3 GetFromPoint(MechanicEntity target)
	{
		MechanicEntity mechanicEntity = (m_UseFactOwnerAsCaster ? base.Context.MaybeOwner : base.Caster);
		if (m_PushToCaster)
		{
			return target.Position + (target.Position - GetCasterRestPoint(mechanicEntity));
		}
		if (base.Projectile != null && (base.AbilityContext?.Ability?.Blueprint.IsGrenade).GetValueOrDefault())
		{
			return base.Projectile.ImpactPoint;
		}
		if (m_PushBack)
		{
			PartMovable optional = target.GetOptional<PartMovable>();
			if (optional != null && optional.TryGetLastShift(out var shift))
			{
				return target.Position + new Vector3(shift.x, 0f, shift.z).normalized;
			}
		}
		if (m_PushPerpendicular && mechanicEntity is AbstractUnitEntity abstractUnitEntity)
		{
			Vector3 vector = ((abstractUnitEntity.Random.Range(0, 2) == 0) ? mechanicEntity.Right : (-mechanicEntity.Right));
			return target.Position - vector;
		}
		Vector3 vector2 = mechanicEntity.Position;
		if ((target.Position - vector2).sqrMagnitude < 0.0001f)
		{
			vector2 = target.Position - mechanicEntity.Forward;
		}
		return vector2;
	}

	private static Vector3 GetCasterRestPoint(MechanicEntity caster)
	{
		UnitMovementAgentBase maybeMovementAgent = caster.MaybeMovementAgent;
		if ((object)maybeMovementAgent != null && maybeMovementAgent.IsReallyMoving)
		{
			ForcedPath path = maybeMovementAgent.Path;
			if (path != null && path.vectorPath.Count > 0)
			{
				List<Vector3> vectorPath = path.vectorPath;
				CustomGridNodeBase nearestNodeXZ = vectorPath[vectorPath.Count - 1].GetNearestNodeXZ();
				if (nearestNodeXZ != null)
				{
					return nearestNodeXZ.Vector3Position;
				}
			}
		}
		return caster.Position;
	}
}
