using System;
using Kingmaker.Utility.Random;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Kingmaker.Visual.Trails;

[Serializable]
public class TrailEmitter
{
	internal struct PointsUpdatePrologue
	{
		public float3 CameraPos;

		public bool HasCamera;

		public bool IsDollroom;

		public bool ViewAlignment;

		public float MaxLength;

		public float MinVertexDistance;

		public float ScaledDeltaTime;

		public float UnscaledDeltaTime;
	}

	private const float DollroomDeltaTimeClamp = 0.0167f;

	private NativeList<TrailPointData> m_Points;

	private NativeReference<float> m_LengthRef;

	private NativeReference<int> m_SpacedCountRef;

	private float m_Length;

	private int m_SpacedCount;

	private float m_Time;

	private CompositeAnimationCurve.Entry m_OffsetCurveRandom;

	[NonSerialized]
	public bool Enabled = true;

	[Header("Appearence")]
	public GameObject Spawner;

	public GameObject SecondSpawner;

	public bool Smooth;

	public float WidthFactor = 1f;

	public bool UseSpawnerScale;

	public WidthOffset WidthOffset;

	public float UvOffset;

	public float RandomUvOffset;

	private float m_UvOffsetByRandomOffset;

	[Header("Velocity")]
	public VelocityType VelocityType;

	public float RandomizeVelocity;

	[Header("Timing")]
	public float Delay;

	public bool UseUnscaledTime;

	[Tooltip("Dont destroy mesh if Spawners are disabled.")]
	public bool DontDestroyOnDisable;

	internal bool RandomInitialized { get; private set; }

	public int PointsCount
	{
		get
		{
			if (!m_Points.IsCreated)
			{
				return 0;
			}
			return m_Points.Length;
		}
	}

	internal int SpacedPointCount => m_SpacedCount;

	internal NativeList<TrailPointData> Points => m_Points;

	public void DisposePoints()
	{
		if (m_Points.IsCreated)
		{
			m_Points.Dispose();
		}
		if (m_LengthRef.IsCreated)
		{
			m_LengthRef.Dispose();
		}
		if (m_SpacedCountRef.IsCreated)
		{
			m_SpacedCountRef.Dispose();
		}
	}

	private void EnsureCreated()
	{
		if (!m_Points.IsCreated)
		{
			m_Points = new NativeList<TrailPointData>(Allocator.Persistent);
			ref NativeList<TrailPointData> points = ref m_Points;
			TrailPointData value = default(TrailPointData);
			points.Add(in value);
		}
		if (!m_LengthRef.IsCreated)
		{
			m_LengthRef = new NativeReference<float>(Allocator.Persistent);
		}
		if (!m_SpacedCountRef.IsCreated)
		{
			m_SpacedCountRef = new NativeReference<int>(Allocator.Persistent);
		}
	}

	internal void UpdateManaged(CompositeTrailRenderer context, bool instancing)
	{
		EnsureCreated();
		m_Time += (UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
		bool flag = false;
		SpawnType spawnType = GetSpawnType(instancing);
		if (spawnType != 0 && !instancing && !UseUnscaledTime)
		{
			Vector3 p = m_Points[m_Points.Length - 1].Position;
			flag = GameCameraCulling.IsCulled(GetPosition(context)) && GameCameraCulling.IsCulled(p);
		}
		if (flag || !Enabled || m_Time < Delay || spawnType == SpawnType.Invalid || (spawnType & SpawnType.Disabled) != 0)
		{
			if (UseUnscaledTime && Time.frameCount % 120 == 0)
			{
				PFLog.TechArt.Log($"TrailEmitter early exit: culled={flag}, enabled={Enabled}, time={m_Time:F2}, delay={Delay}, spawn={spawnType}");
			}
			if (DontDestroyOnDisable)
			{
				m_Points.ElementAt(0).Velocity = GetVelocity(context);
			}
			else
			{
				Clear();
			}
			return;
		}
		bool num = m_Points.Length > 1;
		TrailPointData trailPointData = (num ? m_Points[1] : default(TrailPointData));
		Vector3 value = GetPosition(context);
		Vector3 right = GetRight(context.Width, context);
		ref TrailPointData reference = ref m_Points.ElementAt(0);
		reference.Position = value;
		reference.Right = right;
		reference.Lifetime = context.Lifetime;
		reference.PositionInTrail = 0f;
		reference.Velocity = default(Vector3);
		if (num)
		{
			Vector3 value2 = trailPointData.Position;
			MathHelper.Vector3Distance(ref value2, ref value, out var result);
			reference.PositionFromStart = result + trailPointData.PositionFromStart;
		}
		else
		{
			reference.PositionFromStart = 0f;
		}
		bool flag2 = false;
		TrailPointData value3 = default(TrailPointData);
		if (!num)
		{
			flag2 = true;
			value3.Position = value;
		}
		else
		{
			Vector3 value4 = trailPointData.Position;
			MathHelper.Vector3Distance(ref value4, ref value, out var result2);
			if (result2 > context.MinVertexDistance)
			{
				flag2 = true;
				MathHelper.Vector3Lerp(ref value4, ref value, 0.99f, out var result3);
				value3.Position = result3;
				MathHelper.Vector3Distance(ref value4, ref value, out var result4);
				value3.PositionFromStart = result4 + trailPointData.PositionFromStart;
			}
		}
		if (flag2)
		{
			value3.Right = right;
			value3.Lifetime = context.Lifetime;
			value3.Velocity = GetVelocity(context);
			InsertAt(ref m_Points, 1, value3);
		}
	}

	internal void Clear()
	{
		EnsureCreated();
		while (m_Points.Length > 1)
		{
			m_Points.RemoveAt(0);
		}
	}

	public void ResetRandomUvOffset()
	{
		m_UvOffsetByRandomOffset = PFStatefulRandom.Visuals.Fx.Range(0f, RandomUvOffset);
	}

	internal JobHandle ScheduleUpdatePoints(in PointsUpdatePrologue prologue)
	{
		EnsureCreated();
		float num = (UseUnscaledTime ? prologue.UnscaledDeltaTime : prologue.ScaledDeltaTime);
		if (prologue.IsDollroom && UseUnscaledTime)
		{
			num = Mathf.Min(num, 0.0167f);
		}
		TrailUpdatePointsJob jobData = default(TrailUpdatePointsJob);
		jobData.Points = m_Points;
		jobData.DeltaTime = num;
		jobData.CameraPos = prologue.CameraPos;
		jobData.HasCamera = prologue.HasCamera;
		jobData.ViewAlignment = prologue.ViewAlignment;
		jobData.MaxLength = prologue.MaxLength;
		jobData.LengthOut = m_LengthRef;
		jobData.Smooth = Smooth;
		jobData.MinVertexDistance = prologue.MinVertexDistance;
		jobData.SpacedCountOut = m_SpacedCountRef;
		return jobData.Schedule();
	}

	internal void ApplyPointsJobResults()
	{
		m_Length = m_LengthRef.Value;
		m_SpacedCount = m_SpacedCountRef.Value;
	}

	private static void InsertAt(ref NativeList<TrailPointData> points, int index, TrailPointData value)
	{
		TrailPointData value2 = default(TrailPointData);
		points.Add(in value2);
		for (int num = points.Length - 1; num > index; num--)
		{
			points[num] = points[num - 1];
		}
		points[index] = value;
	}

	internal TrailGeometryJob.EmitterParams BuildGeometryParams()
	{
		float spawnerScale = 1f;
		if (UseSpawnerScale)
		{
			GameObject singleSpawner = GetSingleSpawner();
			if (singleSpawner != null)
			{
				spawnerScale = singleSpawner.transform.localScale.x;
			}
		}
		OffsetEntryData offsetRandom = ((m_OffsetCurveRandom != null) ? OffsetEntryData.From(m_OffsetCurveRandom) : default(OffsetEntryData));
		TrailGeometryJob.EmitterParams result = default(TrailGeometryJob.EmitterParams);
		result.Smooth = Smooth;
		result.WidthFactor = WidthFactor;
		result.SpawnerScale = spawnerScale;
		result.WidthOffset = (int)WidthOffset;
		result.UvOffset = UvOffset;
		result.UvOffsetByRandomOffset = m_UvOffsetByRandomOffset;
		result.SpawnType = (int)GetSpawnType();
		result.Length = m_Length;
		result.OffsetRandom = offsetRandom;
		return result;
	}

	private Vector3 GetRight(float width, CompositeTrailRenderer context = null)
	{
		if (GetSpawnType() == SpawnType.Double)
		{
			return (SecondSpawner.transform.position - Spawner.transform.position) * 0.5f;
		}
		GameObject singleSpawner = GetSingleSpawner();
		if (singleSpawner != null)
		{
			return -singleSpawner.transform.right * width;
		}
		if (context != null)
		{
			return -context.transform.right * width;
		}
		return -Vector3.right * width;
	}

	public Vector3 GetPosition(CompositeTrailRenderer context = null)
	{
		if (GetSpawnType() == SpawnType.Double)
		{
			return (SecondSpawner.transform.position + Spawner.transform.position) * 0.5f;
		}
		GameObject singleSpawner = GetSingleSpawner();
		if (singleSpawner != null)
		{
			return singleSpawner.transform.position;
		}
		if (context != null)
		{
			return context.transform.position;
		}
		return Vector3.zero;
	}

	private Vector3 GetVelocity(CompositeTrailRenderer context)
	{
		Vector3 vector = default(Vector3);
		if (!Mathf.Approximately(RandomizeVelocity, 0f) && VelocityType != 0)
		{
			vector = PFStatefulRandom.Trails.onUnitSphere * RandomizeVelocity;
		}
		switch (VelocityType)
		{
		case VelocityType.None:
			return default(Vector3);
		case VelocityType.Self:
		{
			GameObject singleSpawner = GetSingleSpawner();
			if (singleSpawner != null)
			{
				return singleSpawner.transform.TransformDirection(context.PointVelocity) + vector;
			}
			return context.PointVelocity + vector;
		}
		case VelocityType.World:
			return context.PointVelocity + vector;
		default:
			return default(Vector3);
		}
	}

	public void DrawGizmos()
	{
		if (!m_Points.IsCreated || m_Points.Length < 2)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < m_Points.Length; i++)
		{
			Gizmos.color = ((num > 0) ? Color.black : Color.white);
			num = 1 - num;
			Vector3 vector = m_Points[i].Position;
			if (i < m_Points.Length - 1)
			{
				Vector3 to = m_Points[i + 1].Position;
				Gizmos.DrawLine(vector, to);
			}
			Gizmos.DrawWireSphere(vector, 0.1f);
		}
	}

	private SpawnType GetSpawnType(bool instancing = false)
	{
		SpawnType spawnType = SpawnType.Invalid;
		if (Spawner != null && SecondSpawner != null)
		{
			spawnType = SpawnType.Double;
			if (instancing || !Spawner.activeInHierarchy || !SecondSpawner.activeInHierarchy)
			{
				spawnType |= SpawnType.Disabled;
			}
			return spawnType;
		}
		GameObject singleSpawner = GetSingleSpawner();
		if ((bool)singleSpawner)
		{
			spawnType = SpawnType.Single;
			if (!instancing && !singleSpawner.activeInHierarchy)
			{
				spawnType |= SpawnType.Disabled;
			}
		}
		if (spawnType == SpawnType.Invalid && UseUnscaledTime)
		{
			spawnType = SpawnType.Single;
		}
		return spawnType;
	}

	private GameObject GetSingleSpawner()
	{
		if (!(Spawner == null))
		{
			return Spawner;
		}
		return SecondSpawner;
	}

	internal void Randomize(CompositeTrailRenderer context)
	{
		if (m_OffsetCurveRandom == null)
		{
			m_OffsetCurveRandom = new CompositeAnimationCurve.Entry();
		}
		CompositeAnimationCurve.Entry offsetCurveRandom = context.OffsetCurveRandom;
		m_OffsetCurveRandom.Amplitude = PFStatefulRandom.Trails.Range(0f - offsetCurveRandom.Amplitude, offsetCurveRandom.Amplitude);
		m_OffsetCurveRandom.Frequency = PFStatefulRandom.Trails.Range(0f - offsetCurveRandom.Frequency, offsetCurveRandom.Frequency);
		m_OffsetCurveRandom.OffsetX = PFStatefulRandom.Trails.Range(0f - offsetCurveRandom.OffsetX, offsetCurveRandom.OffsetX);
		m_OffsetCurveRandom.OffsetY = PFStatefulRandom.Trails.Range(0f - offsetCurveRandom.OffsetY, offsetCurveRandom.OffsetY);
		m_OffsetCurveRandom.ScrollSpeed = PFStatefulRandom.Trails.Range(0f - offsetCurveRandom.ScrollSpeed, offsetCurveRandom.ScrollSpeed);
		RandomInitialized = true;
	}
}
