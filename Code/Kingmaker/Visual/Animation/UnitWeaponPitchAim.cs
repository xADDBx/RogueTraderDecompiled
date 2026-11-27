using System;
using DG.DemiLib.Attributes;
using RootMotion.FinalIK;
using UnityEngine;

namespace Kingmaker.Visual.Animation;

[ScriptExecutionOrder(-100)]
public class UnitWeaponPitchAim : MonoBehaviour
{
	private const string AimBoneName = "Spine_1";

	private const float MaxPitch = 60f;

	private const float MinAimDistance = 1f;

	private const int SolverIterations = 2;

	private Transform m_AimBone;

	private FullBodyBipedIK m_FullBodyIK;

	private Func<Transform> m_MuzzleProvider;

	private Vector3 m_TargetPoint;

	private float m_Pitch;

	private float m_Weight;

	private float m_TargetWeight;

	private float m_BlendTime;

	public static UnitWeaponPitchAim StartAim(GameObject animatorObject, Func<Transform> muzzleProvider, Vector3 targetPoint, float blendIn)
	{
		Transform transform = FindChildRecursive(animatorObject.transform, "Spine_1");
		if (transform == null)
		{
			PFLog.Animations.Warning("UnitWeaponPitchAim: no 'Spine_1' bone under " + animatorObject.name);
			return null;
		}
		if (!animatorObject.TryGetComponent<UnitWeaponPitchAim>(out var component))
		{
			component = animatorObject.AddComponent<UnitWeaponPitchAim>();
			if (animatorObject.TryGetComponent<FullBodyBipedIK>(out var component2))
			{
				component.m_FullBodyIK = component2;
				IKSolverFullBodyBiped solver = component2.solver;
				solver.OnPostUpdate = (IKSolver.UpdateDelegate)Delegate.Combine(solver.OnPostUpdate, new IKSolver.UpdateDelegate(component.Apply));
			}
		}
		component.m_AimBone = transform;
		component.m_MuzzleProvider = muzzleProvider;
		component.m_TargetPoint = targetPoint;
		component.m_TargetWeight = 1f;
		component.m_BlendTime = blendIn;
		return component;
	}

	public void StopAim(float blendOut)
	{
		m_MuzzleProvider = null;
		m_TargetWeight = 0f;
		m_BlendTime = blendOut;
	}

	private void LateUpdate()
	{
		m_Weight = ((m_BlendTime > 0f) ? Mathf.MoveTowards(m_Weight, m_TargetWeight, Time.deltaTime / m_BlendTime) : m_TargetWeight);
		if (m_Weight <= 0f && m_TargetWeight <= 0f)
		{
			UnityEngine.Object.Destroy(this);
		}
		else if (m_FullBodyIK == null || !m_FullBodyIK.enabled)
		{
			Apply();
		}
	}

	private void OnDestroy()
	{
		if (m_FullBodyIK != null)
		{
			IKSolverFullBodyBiped solver = m_FullBodyIK.solver;
			solver.OnPostUpdate = (IKSolver.UpdateDelegate)Delegate.Remove(solver.OnPostUpdate, new IKSolver.UpdateDelegate(Apply));
		}
	}

	private void Apply()
	{
		if (m_AimBone == null || m_Weight <= 0f)
		{
			return;
		}
		Transform transform = m_MuzzleProvider?.Invoke();
		if (transform == null)
		{
			ApplyPitch(m_Pitch * m_Weight);
			return;
		}
		Vector3 unitRight = GetUnitRight();
		Quaternion rotation = m_AimBone.rotation;
		float num = 0f;
		for (int i = 0; i < 2; i++)
		{
			num = Mathf.Clamp(num + GetPitchError(transform, unitRight), -60f, 60f);
			m_AimBone.rotation = Quaternion.AngleAxis(num, unitRight) * rotation;
		}
		m_AimBone.rotation = rotation;
		m_Pitch = num;
		ApplyPitch(m_Pitch * m_Weight);
	}

	private void ApplyPitch(float pitch)
	{
		m_AimBone.rotation = Quaternion.AngleAxis(pitch, GetUnitRight()) * m_AimBone.rotation;
	}

	private Vector3 GetUnitRight()
	{
		Vector3 rhs = Vector3.ProjectOnPlane(base.transform.forward, Vector3.up);
		return Vector3.Cross(Vector3.up, rhs).normalized;
	}

	private float GetPitchError(Transform muzzle, Vector3 right)
	{
		Vector3 vector = m_TargetPoint - muzzle.position;
		if (vector.magnitude < 1f)
		{
			return 0f;
		}
		Vector3 from = Vector3.ProjectOnPlane(muzzle.forward, right);
		Vector3 to = Vector3.ProjectOnPlane(vector, right);
		return Vector3.SignedAngle(from, to, right);
	}

	private static Transform FindChildRecursive(Transform root, string name)
	{
		if (root.name == name)
		{
			return root;
		}
		foreach (Transform item in root)
		{
			Transform transform = FindChildRecursive(item, name);
			if (transform != null)
			{
				return transform;
			}
		}
		return null;
	}
}
