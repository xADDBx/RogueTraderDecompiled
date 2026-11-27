using Kingmaker.View;
using UnityEngine;

namespace Kingmaker.Visual;

public class InsanityCameraKick : MonoBehaviour
{
	private static readonly int CameraKickId = Shader.PropertyToID("_Insanity_CameraKick");

	[Tooltip("Rig rotation speed (deg/s) that counts as a full kick.")]
	public float RotationSpeedForMax = 180f;

	[Tooltip("Rotation speed (deg/s) below which rotation contributes nothing.")]
	public float RotationSpeedDeadZone = 5f;

	[Tooltip("Zoom speed (normalized zoom range per second) that counts as a full kick.")]
	public float ZoomSpeedForMax = 2f;

	[Tooltip("Zoom speed below which zoom contributes nothing.")]
	public float ZoomSpeedDeadZone = 0.05f;

	[Range(0f, 1f)]
	public float RotationWeight = 1f;

	[Range(0f, 1f)]
	public float ZoomWeight = 1f;

	[Tooltip("Seconds to fall from 1 back to 0 once the camera stops.")]
	public float DecayTime = 0.4f;

	[Tooltip("Output, written every frame (debug view).")]
	[SerializeField]
	private float _value;

	private CameraRig _rig;

	private Quaternion _prevRotation;

	private float _prevZoom;

	public float Value => _value;

	private void OnDisable()
	{
		_rig = null;
		_value = 0f;
		Shader.SetGlobalFloat(CameraKickId, 0f);
	}

	private void LateUpdate()
	{
		float num = SampleTarget(Time.unscaledDeltaTime);
		_value = ((num >= _value) ? num : Mathf.MoveTowards(_value, num, (DecayTime > 0f) ? (Time.unscaledDeltaTime / DecayTime) : 1f));
		Shader.SetGlobalFloat(CameraKickId, _value);
	}

	private float SampleTarget(float dt)
	{
		CameraRig instance = CameraRig.Instance;
		if (instance == null || instance.CameraZoom == null)
		{
			_rig = null;
			return 0f;
		}
		Quaternion rotation = instance.transform.rotation;
		float num = ((instance.CameraZoom.ZoomLength > 0f) ? instance.CameraZoom.CurrentNormalizePosition : 0f);
		bool num2 = _rig == instance;
		_rig = instance;
		float prevZoom = _prevZoom;
		Quaternion prevRotation = _prevRotation;
		_prevRotation = rotation;
		_prevZoom = num;
		if (!num2 || dt <= 0f)
		{
			return 0f;
		}
		float value = Quaternion.Angle(prevRotation, rotation) / dt;
		float value2 = Mathf.Abs(num - prevZoom) / dt;
		float num3 = Mathf.InverseLerp(RotationSpeedDeadZone, RotationSpeedForMax, value);
		float num4 = Mathf.InverseLerp(ZoomSpeedDeadZone, ZoomSpeedForMax, value2);
		return Mathf.Clamp01(num3 * RotationWeight + num4 * ZoomWeight);
	}
}
