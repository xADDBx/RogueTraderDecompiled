using Unity.Mathematics;

namespace Kingmaker.Visual.Trails;

public struct TrailPointData
{
	public float3 Position;

	public float3 Right;

	public float3 ViewRight;

	public float3 Normal;

	public float3 Velocity;

	public float Lifetime;

	public float PositionInTrail;

	public float PositionFromStart;
}
