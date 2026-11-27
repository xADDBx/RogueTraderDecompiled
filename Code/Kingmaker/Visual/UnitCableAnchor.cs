using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using UnityEngine;

namespace Kingmaker.Visual;

public class UnitCableAnchor : MonoBehaviour
{
	[SerializeField]
	private string _boneName = "Chest_M";

	[SerializeField]
	private Vector3 _boneOffset;

	[SerializeField]
	private float _retractSpeed = 6f;

	[SerializeField]
	private float _retractHeight = 12f;

	private SkinnedMeshRenderer[] _skinnedRenderers;

	private UnitEntityView _view;

	private Transform _bone;

	private bool _isRetracting;

	private float _retractDistance;

	private Vector3 _retractOrigin;

	private void OnEnable()
	{
		_skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		SkinnedMeshRenderer[] skinnedRenderers = _skinnedRenderers;
		for (int i = 0; i < skinnedRenderers.Length; i++)
		{
			skinnedRenderers[i].forceRenderingOff = true;
		}
		_view = GetComponentInParent<UnitEntityView>();
		_bone = null;
		_isRetracting = false;
		_retractDistance = 0f;
	}

	private void LateUpdate()
	{
		if (_view == null)
		{
			return;
		}
		if (_isRetracting)
		{
			Retract();
			return;
		}
		BaseUnitEntity entityData = _view.EntityData;
		if (entityData != null && entityData.LifeState.IsDead)
		{
			StartRetract();
			return;
		}
		if (_bone == null)
		{
			_bone = FindBone(_view.transform, _boneName);
			if (_bone == null)
			{
				return;
			}
		}
		base.transform.SetPositionAndRotation(_bone.position + _boneOffset, Quaternion.identity);
	}

	private void HideSkinnedRenderers()
	{
		SkinnedMeshRenderer[] skinnedRenderers = _skinnedRenderers;
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in skinnedRenderers)
		{
			if (skinnedMeshRenderer != null && skinnedMeshRenderer.enabled)
			{
				skinnedMeshRenderer.enabled = false;
			}
		}
	}

	private void StartRetract()
	{
		if (_bone == null)
		{
			base.gameObject.SetActive(value: false);
			return;
		}
		_isRetracting = true;
		_retractOrigin = base.transform.position;
	}

	private void Retract()
	{
		_retractDistance += _retractSpeed * Time.deltaTime;
		if (_retractDistance >= _retractHeight)
		{
			base.gameObject.SetActive(value: false);
		}
		else
		{
			base.transform.SetPositionAndRotation(_retractOrigin + Vector3.up * _retractDistance, Quaternion.identity);
		}
	}

	private static Transform FindBone(Transform root, string boneName)
	{
		if (root.name == boneName)
		{
			return root;
		}
		for (int i = 0; i < root.childCount; i++)
		{
			Transform transform = FindBone(root.GetChild(i), boneName);
			if (transform != null)
			{
				return transform;
			}
		}
		return null;
	}
}
