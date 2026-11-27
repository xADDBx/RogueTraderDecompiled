using System;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Visual.Animation.Kingmaker;

namespace Kingmaker.Visual.Animation.Events;

public class AnimationClipEventAimAtTarget : AnimationClipEvent
{
	private const float DefaultBlendTime = 0.3f;

	public float BlendIn = 0.3f;

	public float BlendOut = 0.3f;

	public AnimationClipEventAimAtTarget()
	{
	}

	public AnimationClipEventAimAtTarget(float time)
		: base(time)
	{
	}

	public AnimationClipEventAimAtTarget(float time, float blendIn, float blendOut)
		: base(time)
	{
		BlendIn = blendIn;
		BlendOut = blendOut;
	}

	public override Action Start(AnimationManager animationManager)
	{
		UnitAnimationAimController aimController = animationManager.GetComponent<UnitAnimationAimController>();
		if (aimController == null || !(animationManager is UnitAnimationManager unitAnimationManager) || !(unitAnimationManager.View?.Data?.Commands.Current is UnitUseAbility unitUseAbility) || unitUseAbility.Target == null)
		{
			return null;
		}
		aimController.StartAim(unitUseAbility.Target.Point, BlendIn);
		float blendOut = BlendOut;
		return delegate
		{
			if (aimController != null)
			{
				aimController.StopAim(blendOut);
			}
		};
	}

	public override object Clone()
	{
		return new AnimationClipEventAimAtTarget(base.Time, BlendIn, BlendOut);
	}

	public override string ToString()
	{
		return $"Aim at ability target at {base.Time}";
	}
}
