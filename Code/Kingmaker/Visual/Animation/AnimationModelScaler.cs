using UnityEngine;

namespace Kingmaker.Visual.Animation;

public class AnimationModelScaler : MonoBehaviour
{
	private Vector3 _from;

	private Vector3 _to;

	private float _duration;

	private float _elapsed;

	public static void Run(Transform model, float targetScale, float duration)
	{
		AnimationModelScaler animationModelScaler = model.GetComponent<AnimationModelScaler>();
		if (animationModelScaler == null)
		{
			animationModelScaler = model.gameObject.AddComponent<AnimationModelScaler>();
		}
		animationModelScaler.StartScaling(targetScale, duration);
	}

	private void StartScaling(float targetScale, float duration)
	{
		_from = base.transform.localScale;
		_to = Vector3.one * targetScale;
		_duration = duration;
		_elapsed = 0f;
		base.enabled = true;
		if (duration <= 0f)
		{
			Finish();
		}
	}

	private void Update()
	{
		_elapsed += Time.deltaTime;
		float num = Mathf.Clamp01(_elapsed / _duration);
		base.transform.localScale = Vector3.LerpUnclamped(_from, _to, Mathf.SmoothStep(0f, 1f, num));
		if (num >= 1f)
		{
			Finish();
		}
	}

	private void Finish()
	{
		base.transform.localScale = _to;
		base.enabled = false;
	}
}
