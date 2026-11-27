using JetBrains.Annotations;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Visual.Animation;
using Kingmaker.Visual.Animation.Events;
using Kingmaker.Visual.Animation.Kingmaker;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public static class InterceptAttackPresentation
{
	public static void SkipCoverExit([NotNull] BaseUnitEntity owner, bool interceptionInFlight)
	{
		if (interceptionInFlight)
		{
			UnitAnimationManager maybeAnimationManager = owner.MaybeAnimationManager;
			if (!(maybeAnimationManager == null) && maybeAnimationManager.IsGoingCover && maybeAnimationManager.ExclusiveState == UnitAnimationManager.ExclusiveStateType.StandUpInCover)
			{
				maybeAnimationManager.ExclusiveHandle?.Release();
			}
		}
	}

	public static void SyncAttackerWindupSpeed([NotNull] InterceptAttackRunIn runIn)
	{
		SyncAttackerWindupSpeed(runIn.Attacker, runIn.Record.EnemyCmd.Animation, runIn.SecondsToArrive() + runIn.Record.AllyPushSeconds);
	}

	public static void SyncAttackerWindupSpeed([CanBeNull] MechanicEntity attacker, [CanBeNull] UnitAnimationActionHandle attackHandle, float secondsToWait)
	{
		if (attacker == null || attacker.IsDisposed)
		{
			return;
		}
		UnitAnimationManager maybeAnimationManager = attacker.MaybeAnimationManager;
		if ((object)maybeAnimationManager != null)
		{
			float interceptAttackerWindupTimeScale = Root.WH.CombatRoot.InterceptAttackerWindupTimeScale;
			float num = interceptAttackerWindupTimeScale;
			bool actEventFound;
			float num2 = ClipSecondsToAct(attackHandle, out actEventFound);
			if (num2 > 0f && secondsToWait > 0f)
			{
				float num3 = secondsToWait + RealTimeController.SystemStepDurationSeconds;
				num = Mathf.Min(num2 / num3, interceptAttackerWindupTimeScale);
			}
			float num4 = num / ClipRateWithoutMixer(attackHandle);
			if (!Mathf.Approximately(maybeAnimationManager.DefaultMixerSpeed, num4))
			{
				maybeAnimationManager.DefaultMixerSpeed = num4;
			}
		}
	}

	public static void SyncOwnerTraverseSpeed([CanBeNull] BaseUnitEntity owner)
	{
		if (owner == null || owner.IsDisposed)
		{
			return;
		}
		UnitAnimationManager maybeAnimationManager = owner.MaybeAnimationManager;
		if ((object)maybeAnimationManager == null)
		{
			return;
		}
		WarhammerNodeLinkTraverser warhammerNodeLinkTraverser = owner.MaybeMovementAgent?.NodeLinkTraverser;
		if (warhammerNodeLinkTraverser != null)
		{
			float num = (warhammerNodeLinkTraverser.IsTraverseNow ? warhammerNodeLinkTraverser.SpeedFactor : 1f) / Mathf.Max(Game.Instance.TimeController.SlowMoTimeScale, 0.01f);
			if (!Mathf.Approximately(maybeAnimationManager.DefaultMixerSpeed, num))
			{
				maybeAnimationManager.DefaultMixerSpeed = num;
			}
		}
	}

	public static void ResetAttackerWindupSpeed([CanBeNull] BaseUnitEntity attacker)
	{
		if (attacker != null && !attacker.IsDisposed)
		{
			UnitAnimationManager maybeAnimationManager = attacker.MaybeAnimationManager;
			if ((object)maybeAnimationManager != null)
			{
				bool flag = Game.Instance.GetController<SlowMoController>()?.IsInNormalTimeFlow(attacker) ?? false;
				maybeAnimationManager.DefaultMixerSpeed = (flag ? (1f / SlowMoController.SlowMoFactor) : 1f);
			}
		}
	}

	public static float AttackerClipRatePerRealSecond([CanBeNull] BaseUnitEntity attacker, [CanBeNull] UnitAnimationActionHandle attackHandle)
	{
		if (attacker != null && !attacker.IsDisposed)
		{
			UnitAnimationManager maybeAnimationManager = attacker.MaybeAnimationManager;
			if ((object)maybeAnimationManager != null)
			{
				return maybeAnimationManager.DefaultMixerSpeed * ClipRateWithoutMixer(attackHandle);
			}
		}
		return 0f;
	}

	private static float ClipRateWithoutMixer([CanBeNull] UnitAnimationActionHandle attackHandle)
	{
		float num = Mathf.Max(attackHandle?.SpeedScale ?? 1f, 0.01f);
		float num2 = Mathf.Max(Game.Instance.TimeController.SlowMoTimeScale, 0.01f);
		return num * num2;
	}

	[CanBeNull]
	private static AnimationClipWrapper ResolveRunningClip([CanBeNull] UnitAnimationActionHandle handle)
	{
		if (handle == null)
		{
			return null;
		}
		if (handle.AnimationClipWrapper != null)
		{
			return handle.AnimationClipWrapper;
		}
		AnimationClip animationClip = handle.ActiveAnimation?.GetActiveClip();
		if (animationClip == null || handle.Action == null)
		{
			return null;
		}
		if (handle.ActionData is WarhammerUnitAnimationActionHandAttack.Data data)
		{
			foreach (WarhammerUnitAnimationActionHandAttack.ClipSettings item in data.Sequence)
			{
				AnimationClipWrapper animationClipWrapper = item?.ClipWrapper;
				if ((object)animationClipWrapper != null && animationClipWrapper.AnimationClip == animationClip)
				{
					return animationClipWrapper;
				}
			}
		}
		foreach (AnimationClipWrapper item2 in handle.Action.ClipWrappers.EmptyIfNull())
		{
			if (item2 != null && item2.AnimationClip == animationClip)
			{
				return item2;
			}
		}
		return null;
	}

	public static float ClipSecondsToAct([CanBeNull] UnitAnimationActionHandle attackHandle, out bool actEventFound)
	{
		actEventFound = false;
		AnimationClipWrapper animationClipWrapper = ResolveRunningClip(attackHandle);
		AnimationBase animationBase = attackHandle?.ActiveAnimation;
		if (animationClipWrapper == null || animationBase == null)
		{
			return -1f;
		}
		float num = animationClipWrapper.Length;
		AnimationClipEvent[] eventsSorted = animationClipWrapper.EventsSorted;
		foreach (AnimationClipEvent animationClipEvent in eventsSorted)
		{
			if (animationClipEvent is AnimationClipEventAct)
			{
				num = animationClipEvent.Time;
				actEventFound = true;
				break;
			}
		}
		return num - animationBase.GetTime();
	}

	public static void AimAttackerAtCommandTarget([NotNull] AbstractUnitCommand enemyCmd, [NotNull] BaseUnitEntity attacker)
	{
		UnitAnimationManager maybeAnimationManager = attacker.MaybeAnimationManager;
		if ((object)maybeAnimationManager != null)
		{
			maybeAnimationManager.UseAbilityDirection = attacker.GetLookAtAngle(enemyCmd.Target.Point);
		}
	}
}
