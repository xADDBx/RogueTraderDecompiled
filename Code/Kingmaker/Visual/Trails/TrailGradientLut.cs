using System;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace Kingmaker.Visual.Trails;

public struct TrailGradientLut : IDisposable
{
	public const int SampleCount = 128;

	private NativeArray<float4> _samples;

	public bool IsCreated => _samples.IsCreated;

	public static TrailGradientLut Bake(Gradient gradient, Allocator allocator)
	{
		TrailGradientLut trailGradientLut = default(TrailGradientLut);
		trailGradientLut._samples = new NativeArray<float4>(128, allocator);
		TrailGradientLut result = trailGradientLut;
		for (int i = 0; i < 128; i++)
		{
			Color color = gradient.Evaluate((float)i / 127f);
			result._samples[i] = new float4(color.r, color.g, color.b, color.a);
		}
		return result;
	}

	public float4 Sample(float t)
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
