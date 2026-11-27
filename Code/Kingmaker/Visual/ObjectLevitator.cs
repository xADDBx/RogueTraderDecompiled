using System;
using UnityEngine;

namespace Kingmaker.Visual;

public class ObjectLevitator : MonoBehaviour
{
	private const float TwoPi = MathF.PI * 2f;

	private const int PitchHarmonic = 2;

	private const int YawHarmonic = 1;

	private const int RollHarmonic = 3;

	private const float PitchWeight = 0.5f;

	private const float YawWeight = 1f;

	private const float RollWeight = 0.35f;

	private const float PitchPhaseShift = 1.3f;

	private const float RollPhaseShift = 2.6f;

	[Header("Rotation")]
	[Tooltip("Wobble speed, in cycles per second.")]
	[Range(0.01f, 2f)]
	public float RotationSpeed = 0.15f;

	[Tooltip("Maximum deviation from the original rotation, in degrees.")]
	[Range(0f, 45f)]
	public float RotationAmplitude = 4f;

	[Header("Vertical Bob")]
	[Tooltip("Bob speed, in cycles per second.")]
	[Range(0.01f, 2f)]
	public float BobSpeed = 0.2f;

	[Tooltip("Maximum deviation from the original position, in meters.")]
	[Range(0f, 1f)]
	public float BobAmplitude = 0.05f;

	[Header("Misc")]
	[Tooltip("Start each instance at its own point of the loop, so identical prefabs do not move in sync.")]
	public bool RandomizeStartPhase = true;

	private Vector3 _basePosition;

	private Quaternion _baseRotation;

	private float _rotationPhase;

	private float _bobPhase;

	private void Awake()
	{
		if (RandomizeStartPhase)
		{
			_rotationPhase = UnityEngine.Random.value * (MathF.PI * 2f);
			_bobPhase = UnityEngine.Random.value * (MathF.PI * 2f);
		}
	}

	private void OnEnable()
	{
		_basePosition = base.transform.localPosition;
		_baseRotation = base.transform.localRotation;
	}

	private void OnDisable()
	{
		base.transform.localPosition = _basePosition;
		base.transform.localRotation = _baseRotation;
	}

	private void Update()
	{
		_rotationPhase = Mathf.Repeat(_rotationPhase + RotationSpeed * (MathF.PI * 2f) * Time.deltaTime, MathF.PI * 2f);
		_bobPhase = Mathf.Repeat(_bobPhase + BobSpeed * (MathF.PI * 2f) * Time.deltaTime, MathF.PI * 2f);
		float x = Mathf.Sin(_rotationPhase * 2f + 1.3f) * 0.5f;
		float y = Mathf.Sin(_rotationPhase * 1f) * 1f;
		float z = Mathf.Sin(_rotationPhase * 3f + 2.6f) * 0.35f;
		Vector3 euler = new Vector3(x, y, z) * RotationAmplitude;
		base.transform.localRotation = _baseRotation * Quaternion.Euler(euler);
		base.transform.localPosition = _basePosition + GetLocalUp() * (Mathf.Sin(_bobPhase) * BobAmplitude);
	}

	private Vector3 GetLocalUp()
	{
		Transform parent = base.transform.parent;
		if (!(parent != null))
		{
			return Vector3.up;
		}
		return parent.InverseTransformDirection(Vector3.up);
	}
}
