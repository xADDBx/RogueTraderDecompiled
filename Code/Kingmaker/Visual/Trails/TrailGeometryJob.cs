using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Kingmaker.Visual.Trails;

[BurstCompile]
internal struct TrailGeometryJob : IJob
{
	public struct EmitterParams
	{
		public bool Smooth;

		public float WidthFactor;

		public float SpawnerScale;

		public int WidthOffset;

		public float UvOffset;

		public float UvOffsetByRandomOffset;

		public int SpawnType;

		public float Length;

		public OffsetEntryData OffsetRandom;
	}

	public struct RendererParams
	{
		public bool ViewAlignment;

		public float Lifetime;

		public float MinVertexDistance;

		public float MaxLength;

		public float MaxColorLenght;

		public int UvSpace;

		public int OffsetCurveMode;

		public float4 MultiplyColor;

		public float ScrollTime;
	}

	public const int UvSpaceSelf = 0;

	public const int UvSpaceWorld = 1;

	public const int OffsetModeLifetime = 0;

	public const int OffsetModeLength = 1;

	public const int WidthOffsetCenter = 0;

	public const int WidthOffsetLeft = 1;

	public const int WidthOffsetRight = 2;

	public const int SpawnSingle = 1;

	public const int SpawnDouble = 2;

	[ReadOnly]
	public NativeList<TrailPointData> Points;

	[ReadOnly]
	public NativeArray<OffsetEntryData> OffsetEntries;

	public EmitterParams Emitter;

	public RendererParams Renderer;

	public TrailCurveLut WidthOverLifetimeLut;

	public TrailCurveLut WidthOverLengthLut;

	public TrailGradientLut ColorOverLifetimeLut;

	public TrailGradientLut ColorOverLengthLut;

	public TrailCurveLut OffsetScaleLut;

	public NativeArray<float3> Vertices;

	public NativeArray<float3> Normals;

	public NativeArray<float2> Uv;

	public NativeArray<float4> Colors;

	public NativeArray<int> Indices;

	public NativeReference<int2> OffsetRef;

	public void Execute()
	{
		int x = OffsetRef.Value.x;
		int y = OffsetRef.Value.y;
		if (Points.Length < 2)
		{
			OffsetRef.Value = new int2(x, y);
			return;
		}
		int num = 0;
		for (int i = 0; i < Points.Length; i++)
		{
			TrailPointData trailPointData = Points[i];
			if (Emitter.Smooth)
			{
				TrailPointData trailPointData2 = Points[math.max(0, i - 1)];
				TrailPointData trailPointData3 = Points[math.min(Points.Length - 1, i + 1)];
				TrailPointData trailPointData4 = Points[math.min(Points.Length - 1, i + 2)];
				float3 position = trailPointData.Position;
				float3 position2 = trailPointData3.Position;
				float num2 = math.distance(position, position2);
				for (float num3 = 0f; num3 < num2; num3 += Renderer.MinVertexDistance)
				{
					float num4 = num3 / num2;
					float3 pos = CatmullRom(trailPointData2.Position, position, position2, trailPointData4.Position, num4);
					float3 right = ((!Renderer.ViewAlignment) ? CatmullRom(trailPointData2.Right, trailPointData.Right, trailPointData3.Right, trailPointData4.Right, num4) : CatmullRom(trailPointData2.ViewRight, trailPointData.ViewRight, trailPointData3.ViewRight, trailPointData4.ViewRight, num4));
					float posFromStart = math.lerp(trailPointData.PositionFromStart, trailPointData3.PositionFromStart, num4);
					float num5 = math.lerp(trailPointData.Lifetime, trailPointData3.Lifetime, num4);
					num5 /= Renderer.Lifetime;
					float num6 = math.lerp(trailPointData.PositionInTrail, trailPointData3.PositionInTrail, num4);
					float normPos = ((Emitter.Length > 0f) ? (num6 / Emitter.Length) : 0f);
					float num7 = CalculateWidthScale(num5, normPos, num6) * Emitter.WidthFactor;
					num7 *= Emitter.SpawnerScale;
					right *= num7;
					float3 vertexNormal = math.lerp(trailPointData.Normal, trailPointData3.Normal, num4);
					EmitPoint(num, x, pos, right, vertexNormal, num5, normPos, num6, posFromStart);
					num++;
				}
			}
			else
			{
				float3 position3 = trailPointData.Position;
				float3 right2 = (Renderer.ViewAlignment ? trailPointData.ViewRight : trailPointData.Right);
				float positionFromStart = trailPointData.PositionFromStart;
				float normLifetime = trailPointData.Lifetime / Renderer.Lifetime;
				float normPos2 = ((Emitter.Length > 0f) ? (trailPointData.PositionInTrail / Emitter.Length) : 0f);
				float num8 = CalculateWidthScale(normLifetime, normPos2, trailPointData.PositionInTrail) * Emitter.WidthFactor;
				num8 *= Emitter.SpawnerScale;
				right2 *= num8;
				float3 normal = trailPointData.Normal;
				EmitPoint(num, x, position3, right2, normal, normLifetime, normPos2, trailPointData.PositionInTrail, positionFromStart);
				num++;
			}
		}
		for (int j = 0; j < num - 1; j++)
		{
			EmitSegmentIndices(j, y, x);
		}
		x += num * 2;
		y += (num - 1) * 6;
		OffsetRef.Value = new int2(x, y);
	}

	private void EmitPoint(int pointIndex, int vertexOffset, float3 pos, float3 right, float3 vertexNormal, float normLifetime, float normPos, float posInTrail, float posFromStart)
	{
		int num = vertexOffset + pointIndex * 2;
		int index = num + 1;
		float3 @float = CalculateOffset(right, normLifetime, normPos);
		pos += @float;
		if (((uint)Emitter.SpawnType & (true ? 1u : 0u)) != 0)
		{
			switch (Emitter.WidthOffset)
			{
			case 0:
				right *= 0.5f;
				Vertices[index] = pos + right;
				Vertices[num] = pos - right;
				break;
			case 2:
				Vertices[index] = pos + right;
				Vertices[num] = pos;
				break;
			case 1:
				Vertices[index] = pos;
				Vertices[num] = pos - right;
				break;
			}
		}
		else if (((uint)Emitter.SpawnType & 2u) != 0)
		{
			Vertices[index] = pos + right;
			Vertices[num] = pos - right;
		}
		float x = CalculateUv(normPos, posFromStart) + Emitter.UvOffset + Emitter.UvOffsetByRandomOffset;
		Uv[num] = new float2(x, 0f);
		Uv[index] = new float2(x, 1f);
		Normals[num] = vertexNormal;
		Normals[index] = vertexNormal;
		float4 value = CalculateColor(normLifetime, normPos, posInTrail);
		Colors[num] = value;
		Colors[index] = value;
	}

	private void EmitSegmentIndices(int pointIndex, int indexOffset, int vertexOffset)
	{
		Indices[indexOffset + pointIndex * 6] = vertexOffset + pointIndex * 2;
		Indices[indexOffset + pointIndex * 6 + 1] = vertexOffset + (pointIndex + 1) * 2;
		Indices[indexOffset + pointIndex * 6 + 2] = vertexOffset + pointIndex * 2 + 1;
		Indices[indexOffset + pointIndex * 6 + 3] = vertexOffset + pointIndex * 2 + 1;
		Indices[indexOffset + pointIndex * 6 + 4] = vertexOffset + (pointIndex + 1) * 2;
		Indices[indexOffset + pointIndex * 6 + 5] = vertexOffset + (pointIndex + 1) * 2 + 1;
	}

	private float CalculateWidthScale(float normLifetime, float normPos, float pos)
	{
		float t = 1f - normLifetime;
		float num = WidthOverLifetimeLut.Sample(t);
		float num2 = 1f;
		if (Renderer.MaxLength > 0f)
		{
			num2 = WidthOverLengthLut.Sample(pos / Renderer.MaxLength);
		}
		else if (normPos > 0f)
		{
			num2 = WidthOverLengthLut.Sample(normPos);
		}
		return num * num2;
	}

	private float4 CalculateColor(float normLifetime, float normPos, float pos)
	{
		float t = 1f - normLifetime;
		float4 @float = ColorOverLifetimeLut.Sample(t);
		t = ((!(Renderer.MaxColorLenght > 0f)) ? normPos : math.saturate(pos / Renderer.MaxColorLenght));
		return @float * (ColorOverLengthLut.Sample(t) * Renderer.MultiplyColor);
	}

	private float CalculateUv(float normPos, float posFromStart)
	{
		if (Renderer.UvSpace == 0)
		{
			return normPos;
		}
		return posFromStart;
	}

	private float3 CalculateOffset(float3 normal, float normLifetime, float normLength)
	{
		float time = 0f;
		if (Renderer.OffsetCurveMode == 0)
		{
			if (Renderer.Lifetime > 0f)
			{
				time = 1f - normLifetime;
			}
		}
		else
		{
			time = normLength;
		}
		float3 @float = math.normalizesafe(normal);
		float num = BurstTrailMath.EvaluateCompositeWithOffsets(OffsetEntries, 0, OffsetEntries.Length, in Emitter.OffsetRandom, time, Renderer.ScrollTime, in OffsetScaleLut);
		return @float * num;
	}

	private static float3 CatmullRom(float3 value1, float3 value2, float3 value3, float3 value4, float amount)
	{
		float num = amount * amount;
		float num2 = amount * num;
		double num3 = amount;
		double num4 = num;
		double num5 = num2;
		float3 result = default(float3);
		result.x = (float)(0.5 * (2.0 * (double)value2.x + (0.0 - (double)value1.x + (double)value3.x) * num3 + (2.0 * (double)value1.x - 5.0 * (double)value2.x + 4.0 * (double)value3.x - (double)value4.x) * num4 + (0.0 - (double)value1.x + 3.0 * (double)value2.x - 3.0 * (double)value3.x + (double)value4.x) * num5));
		result.y = (float)(0.5 * (2.0 * (double)value2.y + (0.0 - (double)value1.y + (double)value3.y) * num3 + (2.0 * (double)value1.y - 5.0 * (double)value2.y + 4.0 * (double)value3.y - (double)value4.y) * num4 + (0.0 - (double)value1.y + 3.0 * (double)value2.y - 3.0 * (double)value3.y + (double)value4.y) * num5));
		result.z = (float)(0.5 * (2.0 * (double)value2.z + (0.0 - (double)value1.z + (double)value3.z) * num3 + (2.0 * (double)value1.z - 5.0 * (double)value2.z + 4.0 * (double)value3.z - (double)value4.z) * num4 + (0.0 - (double)value1.z + 3.0 * (double)value2.z - 3.0 * (double)value3.z + (double)value4.z) * num5));
		return result;
	}
}
