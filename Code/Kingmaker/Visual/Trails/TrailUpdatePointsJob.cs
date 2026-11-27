using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Kingmaker.Visual.Trails;

[BurstCompile]
internal struct TrailUpdatePointsJob : IJob
{
	private const float ApproximatelyRelativeEpsilon = 1E-06f;

	private const float ApproximatelyAbsoluteEpsilon = 1.1E-44f;

	public NativeList<TrailPointData> Points;

	public float DeltaTime;

	public float3 CameraPos;

	public bool HasCamera;

	public bool ViewAlignment;

	public float MaxLength;

	public NativeReference<float> LengthOut;

	public bool Smooth;

	public float MinVertexDistance;

	public NativeReference<int> SpacedCountOut;

	public void Execute()
	{
		float num = 0f;
		float3 @float = new float3(0f, 0f, 1f);
		for (int i = 0; i < Points.Length; i++)
		{
			ref TrailPointData reference = ref Points.ElementAt(i);
			float3 float2 = reference.Velocity * DeltaTime;
			reference.Position += float2;
			reference.Lifetime -= DeltaTime;
			if (reference.Lifetime <= 0f)
			{
				reference.Lifetime = 0f;
				if (i > 0)
				{
					Points.RemoveAt(i);
					i--;
					continue;
				}
			}
			if (i > 0)
			{
				float3 position = reference.Position;
				float3 position2 = Points[i - 1].Position;
				@float = position - position2;
			}
			else if (Points.Length > 1)
			{
				float3 position3 = reference.Position;
				@float = Points[i + 1].Position - position3;
			}
			float num2 = math.length(@float);
			if (i > 0)
			{
				num = (reference.PositionInTrail = num + num2);
				if (MaxLength > 0f && reference.PositionInTrail >= MaxLength)
				{
					Points.RemoveAt(i);
					i--;
					continue;
				}
			}
			else
			{
				reference.PositionInTrail = 0f;
				num = 0f;
			}
			if (math.isnan(num2) || Approximately(num2))
			{
				@float = new float3(0f, 0f, 1f);
			}
			else
			{
				@float.x /= num2;
				@float.y /= num2;
				@float.z /= num2;
			}
			if (ViewAlignment && HasCamera)
			{
				float3 position4 = reference.Position;
				float3 x = CameraPos - position4;
				x = math.normalize(x);
				float3 x2 = math.cross(x, @float);
				x2 = math.normalize(x2);
				x = math.cross(@float, x2);
				float3 right = reference.Right;
				x2 *= math.length(right);
				reference.Normal = x;
				reference.ViewRight = x2;
			}
			else
			{
				float3 y = math.normalize(reference.Right);
				float3 normal = math.cross(@float, y);
				reference.Normal = normal;
			}
		}
		LengthOut.Value = num;
		int num3 = 0;
		if (Smooth)
		{
			for (int j = 0; j < Points.Length - 1; j++)
			{
				float3 position5 = Points[j].Position;
				float3 position6 = Points[j + 1].Position;
				float num4 = math.distance(position5, position6);
				float num5 = 0f;
				while (num5 < num4)
				{
					num5 += MinVertexDistance;
					num3++;
				}
			}
		}
		else
		{
			num3 = Points.Length;
		}
		SpacedCountOut.Value = num3;
	}

	private static bool Approximately(float a)
	{
		float num = math.abs(a);
		return num < math.max(1E-06f * num, 1.1E-44f);
	}
}
