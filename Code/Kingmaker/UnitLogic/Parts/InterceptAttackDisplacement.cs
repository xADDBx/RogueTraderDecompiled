using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Parts;

public sealed class InterceptAttackDisplacement
{
	public readonly BaseUnitEntity Ally;

	[CanBeNull]
	public readonly BaseUnitEntity Attacker;

	[NotNull]
	public readonly AbstractUnitCommand AttackCommand;

	public bool HoldsAttackerWindup { get; private set; }

	private InterceptAttackDisplacement(BaseUnitEntity ally, [CanBeNull] BaseUnitEntity attacker, [NotNull] AbstractUnitCommand attackCommand, bool holdsAttackerWindup)
	{
		Ally = ally;
		Attacker = attacker;
		AttackCommand = attackCommand;
		HoldsAttackerWindup = holdsAttackerWindup;
	}

	public void ReleaseAttackerWindup()
	{
		if (HoldsAttackerWindup)
		{
			HoldsAttackerWindup = false;
			InterceptAttackPresentation.ResetAttackerWindupSpeed(Attacker);
		}
	}

	public float SlideSecondsRemaining()
	{
		if (!Ally.IsDisposed)
		{
			return (Ally.GetOptional<UnitPartForceMove>()?.Active?.RemainingTime).GetValueOrDefault();
		}
		return 0f;
	}

	public static bool TryDisplaceAlly([NotNull] BaseUnitEntity pusher, [NotNull] InterceptAttackRecord record, ref InterceptAttackDisplacement slot)
	{
		Finish(ref slot);
		BaseUnitEntity ally = record.Ally;
		bool flag;
		if (record.PatternNodes != null)
		{
			CustomGridNodeBase node = InterceptAttackGeometry.FindDisplacementNodeOutside(ally, record.InterceptNode, record.PatternNodes);
			flag = Push(ally, node, pusher);
		}
		else
		{
			HashSet<CustomGridNodeBase> value;
			using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
			{
				InterceptAttackGeometry.CollectScatterFan(record.Ability, new TargetWrapper(pusher), value);
				flag = TryPush(ally, record.InterceptNode, pusher, value);
			}
		}
		if (!flag)
		{
			return false;
		}
		ally.Features.DoNotTriggerOverwatch.Retain();
		slot = new InterceptAttackDisplacement(ally, record.Attacker, record.EnemyCmd, record.PatternNodes != null);
		return true;
	}

	public static bool TryPush([NotNull] BaseUnitEntity unit, [NotNull] CustomGridNodeBase reservedNode, [NotNull] BaseUnitEntity pusher, [CanBeNull] HashSet<CustomGridNodeBase> forbiddenNodes = null)
	{
		return Push(unit, InterceptAttackGeometry.FindDisplacementNode(unit, reservedNode, forbiddenNodes), pusher);
	}

	private static bool Push([NotNull] BaseUnitEntity unit, [CanBeNull] CustomGridNodeBase node, [NotNull] BaseUnitEntity pusher)
	{
		if (node == null)
		{
			return false;
		}
		return unit.GetOrCreate<UnitPartForceMove>().Push(node, provokeAttackOfOpportunity: false, 0, pusher, null, suppressAnimation: true) != null;
	}

	public static void Finish(ref InterceptAttackDisplacement slot)
	{
		InterceptAttackDisplacement interceptAttackDisplacement = slot;
		slot = null;
		if (interceptAttackDisplacement == null)
		{
			return;
		}
		interceptAttackDisplacement.ReleaseAttackerWindup();
		if (!interceptAttackDisplacement.Ally.IsDisposed)
		{
			interceptAttackDisplacement.Ally.Features.DoNotTriggerOverwatch.Release();
			BaseUnitEntity attacker = interceptAttackDisplacement.Attacker;
			if (attacker != null && !attacker.IsDisposed)
			{
				interceptAttackDisplacement.Ally.ForceLookAt(interceptAttackDisplacement.Attacker.Position);
			}
		}
	}

	public static void Tick(ref InterceptAttackDisplacement slot)
	{
		if (slot != null && (slot.Ally.IsDisposed || slot.Ally.GetOptional<UnitPartForceMove>()?.Active == null))
		{
			Finish(ref slot);
		}
	}
}
