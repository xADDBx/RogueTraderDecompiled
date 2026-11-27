using System;
using Dreamteck.Splines;
using Kingmaker.Controllers;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

public class ProcessionalMapShipMover : MonoBehaviour, IInterpolatable
{
	[Tooltip("The object that visually travels. Leave empty to move this GameObject.")]
	public Transform Ship;

	[Tooltip("Rotate the ship to face along the spline tangent.")]
	public bool AlignToTangent = true;

	[Tooltip("Keep the ship's own height instead of taking it from the spline.")]
	public bool LockHeightToSpline = true;

	private SplineSample _sample;

	private SplineComputer _spline;

	private double _percent;

	private bool _reverse;

	private float _speed;

	private Action _onArrived;

	private Action<double> _onProgress;

	private Vector3 _previousPosition;

	private Quaternion _previousRotation;

	private Vector3 _currentPosition;

	private Quaternion _currentRotation;

	private double _previousPercent;

	private int _windowStepIndex = -1;

	public bool IsMoving { get; private set; }

	public double Percent => _percent;

	public Transform Target
	{
		get
		{
			if (!(Ship != null))
			{
				return base.transform;
			}
			return Ship;
		}
	}

	public void StartMove(SplineComputer spline, bool reverse, float speed, Action onArrived, Action<double> onProgress = null)
	{
		StartMove(spline, reverse, speed, reverse ? 1.0 : 0.0, onArrived, onProgress);
	}

	public void StartMove(SplineComputer spline, bool reverse, float speed, double startPercent, Action onArrived, Action<double> onProgress = null)
	{
		if (spline == null)
		{
			Debug.LogWarning("[ProcessionalMapShipMover] StartMove called with a null spline.", this);
			return;
		}
		_spline = spline;
		_reverse = reverse;
		_speed = speed;
		_percent = Math.Clamp(startPercent, 0.0, 1.0);
		_onArrived = onArrived;
		_onProgress = onProgress;
		IsMoving = true;
		_currentRotation = Target.rotation;
		ComputeCurrentPose();
		ResetInterpolationWindow();
		ApplyPose(_currentPosition, _currentRotation, _percent);
		Game.Instance.InterpolationController.AddUnique(this);
	}

	public void Stop()
	{
		IsMoving = false;
		_onArrived = null;
		_onProgress = null;
		Game.Instance?.InterpolationController.Remove(this);
	}

	public void SnapTo(Vector3 position)
	{
		Transform target = Target;
		target.position = (LockHeightToSpline ? position : new Vector3(position.x, target.position.y, position.z));
		_currentPosition = target.position;
		_currentRotation = target.rotation;
		ResetInterpolationWindow();
	}

	public void Tick(float deltaTime)
	{
		if (!IsMoving || _spline == null)
		{
			return;
		}
		_previousPosition = _currentPosition;
		_previousRotation = _currentRotation;
		_previousPercent = _percent;
		_windowStepIndex = Game.Instance.RealTimeController.CurrentSystemStepIndex;
		if (!(deltaTime <= 0f))
		{
			float distance = _speed * deltaTime;
			Spline.Direction direction = ((!_reverse) ? Spline.Direction.Forward : Spline.Direction.Backward);
			_percent = _spline.Travel(_percent, distance, direction);
			ComputeCurrentPose();
			if (_reverse ? (_percent <= 0.0) : (_percent >= 1.0))
			{
				ResetInterpolationWindow();
				ApplyPose(_currentPosition, _currentRotation, _percent);
				IsMoving = false;
				Game.Instance.InterpolationController.Remove(this);
				Action onArrived = _onArrived;
				_onArrived = null;
				_onProgress = null;
				onArrived?.Invoke();
			}
		}
	}

	void IInterpolatable.Tick(float progress)
	{
		if (IsMoving && _windowStepIndex == Game.Instance.RealTimeController.CurrentSystemStepIndex)
		{
			Vector3 position = Vector3.LerpUnclamped(_previousPosition, _currentPosition, progress);
			Quaternion rotation = Quaternion.Slerp(_previousRotation, _currentRotation, progress);
			double percent = _previousPercent + (_percent - _previousPercent) * (double)progress;
			ApplyPose(position, rotation, percent);
		}
	}

	private void OnDisable()
	{
		Game.Instance?.InterpolationController.Remove(this);
	}

	private void ResetInterpolationWindow()
	{
		_previousPosition = _currentPosition;
		_previousRotation = _currentRotation;
		_previousPercent = _percent;
		_windowStepIndex = Game.Instance.RealTimeController.CurrentSystemStepIndex;
	}

	private void ComputeCurrentPose()
	{
		_spline.Evaluate(_percent, ref _sample);
		_currentPosition = (LockHeightToSpline ? _sample.position : new Vector3(_sample.position.x, Target.position.y, _sample.position.z));
		if (AlignToTangent)
		{
			Vector3 vector = (_reverse ? (-_sample.forward) : _sample.forward);
			vector.y = 0f;
			if (vector.sqrMagnitude > Mathf.Epsilon)
			{
				_currentRotation = Quaternion.LookRotation(vector.normalized, Vector3.up);
			}
		}
	}

	private void ApplyPose(Vector3 position, Quaternion rotation, double percent)
	{
		Transform target = Target;
		target.position = position;
		if (AlignToTangent)
		{
			target.rotation = rotation;
		}
		_onProgress?.Invoke(percent);
	}
}
