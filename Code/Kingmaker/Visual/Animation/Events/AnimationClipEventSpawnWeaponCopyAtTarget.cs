using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.Equipment;
using Kingmaker.View.Mechanics;
using Kingmaker.Visual.Animation.Kingmaker;
using Kingmaker.Visual.Particles.Blueprints;
using UnityEngine;

namespace Kingmaker.Visual.Animation.Events;

public class AnimationClipEventSpawnWeaponCopyAtTarget : AnimationClipEvent
{
	private const string GroundLocatorGroupId = "8d5f716cb6894e7bb895b6695569ccab";

	private const float DefaultDuration = 1f;

	private const float DefaultSinkDepth = 0.1f;

	private const float DefaultRotationX = 125f;

	private const float MinFacingSqrDistance = 0.0001f;

	public WeaponVisibilityHand Hand;

	public float Duration = 1f;

	public Vector3 Rotation = new Vector3(125f, 0f, 0f);

	public float SinkDepth = 0.1f;

	public float OffsetTowardsCaster;

	public float BothHandsSpacing;

	public AnimationClipEventSpawnWeaponCopyAtTarget()
	{
	}

	public AnimationClipEventSpawnWeaponCopyAtTarget(float time)
		: base(time)
	{
	}

	public AnimationClipEventSpawnWeaponCopyAtTarget(float time, WeaponVisibilityHand hand, float duration, Vector3 rotation, float sinkDepth, float offsetTowardsCaster, float bothHandsSpacing)
		: base(time)
	{
		Hand = hand;
		Duration = duration;
		Rotation = rotation;
		SinkDepth = sinkDepth;
		OffsetTowardsCaster = offsetTowardsCaster;
		BothHandsSpacing = bothHandsSpacing;
	}

	public override Action Start(AnimationManager animationManager)
	{
		if (animationManager is UnitAnimationManager { View: UnitEntityView view })
		{
			AbstractUnitCommand abstractUnitCommand = view.Data?.Commands.Current;
			if (abstractUnitCommand is UnitUseAbility)
			{
				TargetWrapper target = abstractUnitCommand.Target;
				if ((object)target != null)
				{
					WeaponSet weaponSet = view.HandsEquipment?.GetSelectedWeaponSet();
					if (weaponSet == null)
					{
						return null;
					}
					Vector3 groundPoint = GetGroundPoint(target);
					Vector3 forward = groundPoint - view.transform.position;
					forward.y = 0f;
					Quaternion quaternion = ((forward.sqrMagnitude > 0.0001f) ? Quaternion.LookRotation(forward) : view.transform.rotation);
					Vector3 vector = groundPoint - quaternion * Vector3.forward * OffsetTowardsCaster;
					Vector3 vector2 = quaternion * Vector3.right * (BothHandsSpacing / 2f);
					List<GameObject> copies = new List<GameObject>();
					WeaponVisibilityHand hand = Hand;
					if (hand == WeaponVisibilityHand.MainHand || hand == WeaponVisibilityHand.Both)
					{
						Vector3 groundPoint2 = ((Hand == WeaponVisibilityHand.Both) ? (vector + vector2) : vector);
						TrySpawnCopy(weaponSet.MainHand, groundPoint2, quaternion, copies);
					}
					hand = Hand;
					if (hand == WeaponVisibilityHand.OffHand || hand == WeaponVisibilityHand.Both)
					{
						Vector3 groundPoint3 = ((Hand == WeaponVisibilityHand.Both) ? (vector - vector2) : vector);
						TrySpawnCopy(weaponSet.OffHand, groundPoint3, quaternion, copies);
					}
					if (copies.Count == 0)
					{
						return null;
					}
					return delegate
					{
						foreach (GameObject item in copies)
						{
							if ((bool)item)
							{
								UnityEngine.Object.Destroy(item);
							}
						}
					};
				}
			}
		}
		return null;
	}

	private void TrySpawnCopy(UnitViewHandSlotData slot, Vector3 groundPoint, Quaternion facing, List<GameObject> copies)
	{
		GameObject gameObject = slot?.CreateInHandModelCopy();
		if (!(gameObject == null))
		{
			gameObject.transform.SetPositionAndRotation(groundPoint, facing * Quaternion.Euler(Rotation));
			PutLowestPointBelowGround(gameObject, groundPoint.y - SinkDepth);
			UnityEngine.Object.Destroy(gameObject, Duration);
			copies.Add(gameObject);
		}
	}

	private static void PutLowestPointBelowGround(GameObject copy, float lowestY)
	{
		Renderer[] componentsInChildren = copy.GetComponentsInChildren<Renderer>();
		if (componentsInChildren.Length != 0)
		{
			Bounds bounds = componentsInChildren[0].bounds;
			for (int i = 1; i < componentsInChildren.Length; i++)
			{
				bounds.Encapsulate(componentsInChildren[i].bounds);
			}
			copy.transform.position += Vector3.up * (lowestY - bounds.min.y);
		}
	}

	private static Vector3 GetGroundPoint(TargetWrapper target)
	{
		MechanicEntityView mechanicEntityView = target.Entity?.View;
		if ((object)mechanicEntityView != null)
		{
			BlueprintFxLocatorGroup group = ResourcesLibrary.TryGetBlueprint<BlueprintFxLocatorGroup>("8d5f716cb6894e7bb895b6695569ccab");
			Transform transform = mechanicEntityView.ParticlesSnapMap?.GetLocatorFirst(group)?.Transform;
			if ((bool)transform)
			{
				return transform.position;
			}
		}
		return target.Point;
	}

	public override object Clone()
	{
		return new AnimationClipEventSpawnWeaponCopyAtTarget(base.Time, Hand, Duration, Rotation, SinkDepth, OffsetTowardsCaster, BothHandsSpacing);
	}

	public override string ToString()
	{
		return $"Spawn {Hand} weapon copy at target at {base.Time}";
	}
}
