using System;
using Owlcat.Runtime.Core.Utility;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace Kingmaker.Visual.Trails;

public struct TrailCurveLut : IDisposable
{
	public const int SampleCount = 128;

	private NativeArray<float> _samples;

	public bool IsCreated => _samples.IsCreated;

	public static TrailCurveLut Bake(AnimationCurve curve, Allocator allocator)
	{
		TrailCurveLut trailCurveLut = default(TrailCurveLut);
		trailCurveLut._samples = new NativeArray<float>(128, allocator);
		TrailCurveLut result = trailCurveLut;
		for (int i = 0; i < 128; i++)
		{
			result._samples[i] = curve.EvaluateNormalized((float)i / 127f);
		}
		return result;
	}

	public float Sample(float t)
	{
		float num = math.saturate(t) * 127f;
		int num2 = (int)num;
		int index = math.min(num2 + 1, 127);
		return math.lerp(_samples[num2], _samples[index], num - (float)num2);
	}

	public void Dispose()
	{
		if (_samples.IsCreated)
		{
			_samples.Dispose();
		}
	}
}
