using System.Collections.Generic;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Visual.Animation.Actions;
using Kingmaker.Visual.Animation.Kingmaker;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using UnityEngine;

namespace Kingmaker.AreaLogic.Cutscenes.Commands;

internal static class CutsceneClipInterrupter
{
	public static int ReleasePlayingClips(AbstractUnitEntity unit)
	{
		UnitAnimationManager maybeAnimationManager = unit.MaybeAnimationManager;
		if (maybeAnimationManager == null)
		{
			return 0;
		}
		IReadOnlyList<AnimationActionHandle> activeActions = maybeAnimationManager.ActiveActions;
		UnitAnimationActionHandle unitAnimationActionHandle = unit.Commands.Current?.Animation;
		int num = 0;
		for (int num2 = activeActions.Count - 1; num2 >= 0; num2--)
		{
			AnimationActionHandle animationActionHandle = activeActions[num2];
			if (!animationActionHandle.IsReleased && animationActionHandle.Action is UnitAnimationActionClip clip && !animationActionHandle.IsAdditive && IsFullBody(clip) && animationActionHandle != unitAnimationActionHandle)
			{
				animationActionHandle.Release();
				num++;
			}
		}
		return num;
	}

	private static bool IsFullBody(UnitAnimationActionClip clip)
	{
		if (clip.UseEmptyAvatarMask)
		{
			return true;
		}
		List<AvatarMask> avatarMasks = clip.AvatarMasks;
		if (avatarMasks == null)
		{
			return true;
		}
		for (int i = 0; i < avatarMasks.Count; i++)
		{
			if (avatarMasks[i] != null)
			{
				return false;
			}
		}
		return true;
	}
}
