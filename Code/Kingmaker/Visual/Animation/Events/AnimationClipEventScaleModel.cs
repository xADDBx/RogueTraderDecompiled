using System;

namespace Kingmaker.Visual.Animation.Events;

public class AnimationClipEventScaleModel : AnimationClipEvent
{
	private const float DefaultDuration = 1f;

	public float TargetScale = 1f;

	public float Duration = 1f;

	public AnimationClipEventScaleModel()
	{
	}

	public AnimationClipEventScaleModel(float time, float targetScale, float duration)
		: base(time)
	{
		TargetScale = targetScale;
		Duration = duration;
	}

	public override Action Start(AnimationManager animationManager)
	{
		if (animationManager == null)
		{
			return null;
		}
		AnimationModelScaler.Run(animationManager.transform, TargetScale, Duration);
		return null;
	}

	public override object Clone()
	{
		return new AnimationClipEventScaleModel(base.Time, TargetScale, Duration);
	}

	public override string ToString()
	{
		return $"Scale model to {TargetScale} over {Duration}s at {base.Time}";
	}
}
