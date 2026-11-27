using DG.DemiLib.Attributes;
using RootMotion.FinalIK;
using UnityEngine;

namespace Kingmaker.Visual.Animation;

[ScriptExecutionOrder(-100)]
public class UnitAnimationAimController : MonoBehaviour
{
	private const float MinAimDistance = 1f;

	[SerializeField]
	private AimIK m_AimIK;

	[SerializeField]
	[Tooltip("Max yaw correction relative to the animated aim direction, degrees")]
	private float m_MaxYaw = 70f;

	private Vector3 m_TargetPoint;

	private float m_Weight;

	private float m_TargetWeight;

	private float m_BlendTime;

	public bool IsActive
	{
		get
		{
			if (!(m_Weight > 0f))
			{
				return m_TargetWeight > 0f;
			}
			return true;
		}
	}

	private void Awake()
	{
		if (m_AimIK != null)
		{
			m_AimIK.enabled = false;
		}
	}

	private void OnDisable()
	{
		m_Weight = 0f;
		m_TargetWeight = 0f;
	}

	public void StartAim(Vector3 targetPoint, float blendIn)
	{
		m_TargetPoint = targetPoint;
		m_TargetWeight = 1f;
		m_BlendTime = blendIn;
	}

	public void StopAim(float blendOut)
	{
		m_TargetWeight = 0f;
		m_BlendTime = blendOut;
	}

	private void Update()
	{
		if (IsActive && TryGetSolver(out var solver))
		{
			solver.FixTransforms();
		}
	}

	private void LateUpdate()
	{
		if (IsActive && TryGetSolver(out var solver))
		{
			m_Weight = ((m_BlendTime > 0f) ? Mathf.MoveTowards(m_Weight, m_TargetWeight, Time.deltaTime / m_BlendTime) : m_TargetWeight);
			if (!(m_Weight <= 0f))
			{
				Transform transform = solver.transform;
				Vector3 up = Vector3.up;
				Vector3 vector = transform.rotation * solver.axis;
				Vector3 to = Vector3.ProjectOnPlane(m_TargetPoint - transform.position, up);
				Vector3 vector2 = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(Vector3.ProjectOnPlane(vector, up), to, up), 0f - m_MaxYaw, m_MaxYaw), up) * vector;
				solver.target = null;
				solver.IKPosition = transform.position + vector2 * Mathf.Max(to.magnitude, 1f);
				solver.IKPositionWeight = m_Weight;
				solver.Update();
			}
		}
	}

	private bool TryGetSolver(out IKSolverAim solver)
	{
		solver = ((m_AimIK != null) ? m_AimIK.solver : null);
		if (solver == null || solver.transform == null)
		{
			return false;
		}
		if (!solver.initiated)
		{
			solver.Initiate(m_AimIK.transform);
		}
		return solver.initiated;
	}
}
