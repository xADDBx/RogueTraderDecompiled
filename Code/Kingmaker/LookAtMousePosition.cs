using System.Collections;
using Kingmaker.UI.Pointer;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker;

public class LookAtMousePosition : MonoBehaviour
{
	private Ray m_RayToMouse;

	private RaycastHit m_RayHit;

	private Camera m_Camera;

	[SerializeField]
	private bool xAxisExclude;

	[SerializeField]
	private bool yAxisExclude;

	[SerializeField]
	private bool zAxisExclude;

	[SerializeField]
	[Tooltip("Smooth rotation between current view vector and mouse position")]
	private bool smooth;

	[SerializeField]
	[Tooltip("Time for rotation. Required only in smooth mode")]
	private float rotationSpeed = 0.1f;

	private const float CameraHeadingAimDistance = 10f;

	private Vector3 m_LookAtTargetPoint;

	private bool IsReady => m_Camera != null;

	private static bool IsAimedByCursor
	{
		get
		{
			if (!Game.Instance.IsControllerMouse)
			{
				return ConsoleCursor.Instance.Or(null)?.IsActive ?? false;
			}
			return true;
		}
	}

	private void Awake()
	{
		m_Camera = Game.GetCamera();
		if (m_Camera == null)
		{
			StartCoroutine(FindCamera());
		}
	}

	private IEnumerator FindCamera()
	{
		while (m_Camera == null)
		{
			yield return new WaitForSeconds(0.5f);
			m_Camera = Game.GetCamera();
		}
	}

	private void OnDestroy()
	{
		m_Camera = null;
		StopAllCoroutines();
	}

	private void LateUpdate()
	{
		if (IsReady)
		{
			LookAtMouse();
			LockAxis();
		}
	}

	private void LookAtMouse()
	{
		if (IsAimedByCursor)
		{
			m_RayToMouse = m_Camera.ScreenPointToRay(CursorController.CursorPosition);
			if (Physics.Raycast(m_RayToMouse, out m_RayHit, 40f, 2359553))
			{
				m_LookAtTargetPoint = m_RayHit.point;
			}
		}
		else
		{
			Vector3 vector = Vector3.ProjectOnPlane(m_Camera.transform.forward, Vector3.up);
			if (vector.sqrMagnitude > 0f)
			{
				m_LookAtTargetPoint = base.transform.position + vector.normalized * 10f;
			}
		}
		if (!smooth)
		{
			base.transform.LookAt(m_LookAtTargetPoint);
			return;
		}
		Quaternion rotation = base.transform.rotation;
		base.transform.LookAt(m_LookAtTargetPoint);
		Quaternion rotation2 = base.transform.rotation;
		base.transform.rotation = rotation;
		base.transform.rotation = Quaternion.Lerp(rotation, rotation2, rotationSpeed * Time.deltaTime);
	}

	private void LockAxis()
	{
		Vector3 localEulerAngles = base.transform.localEulerAngles;
		localEulerAngles.x = (xAxisExclude ? 0f : localEulerAngles.x);
		localEulerAngles.y = (yAxisExclude ? 0f : localEulerAngles.y);
		localEulerAngles.z = (zAxisExclude ? 0f : localEulerAngles.z);
		base.transform.localEulerAngles = localEulerAngles;
	}
}
