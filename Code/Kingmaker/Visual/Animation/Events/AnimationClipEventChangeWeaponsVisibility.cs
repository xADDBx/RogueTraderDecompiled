using System;

namespace Kingmaker.Visual.Animation.Events;

public class AnimationClipEventChangeWeaponsVisibility : AnimationClipEvent
{
	public bool IsActive;

	public WeaponVisibilityHand Hand;

	public bool DestroyWeaponFxImmediately;

	public AnimationClipEventChangeWeaponsVisibility()
	{
	}

	public AnimationClipEventChangeWeaponsVisibility(float time)
		: base(time)
	{
	}

	public AnimationClipEventChangeWeaponsVisibility(float time, bool isActive)
		: base(time)
	{
		IsActive = isActive;
	}

	public AnimationClipEventChangeWeaponsVisibility(float time, bool isActive, WeaponVisibilityHand hand)
		: base(time)
	{
		IsActive = isActive;
		Hand = hand;
	}

	public AnimationClipEventChangeWeaponsVisibility(float time, bool isActive, WeaponVisibilityHand hand, bool destroyWeaponFxImmediately)
		: this(time, isActive, hand)
	{
		DestroyWeaponFxImmediately = destroyWeaponFxImmediately;
	}

	public override Action Start(AnimationManager animationManager)
	{
		animationManager.GetComponent<UnitAnimationCallbackReceiver>().ChangeShowingWeapon(IsActive, Hand, DestroyWeaponFxImmediately);
		return null;
	}

	public override object Clone()
	{
		return new AnimationClipEventChangeWeaponsVisibility(base.Time, IsActive, Hand, DestroyWeaponFxImmediately);
	}

	public override string ToString()
	{
		return $"Changing the display of {Hand} weapon(s) at {base.Time}";
	}
}
