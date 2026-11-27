using System;
using System.Collections.Generic;
using DG.DemiLib.Attributes;
using Kingmaker.QA.Profiling;
using Kingmaker.UI.Common;
using Kingmaker.UI.DollRoom;
using Owlcat.Runtime.Core.Utility;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kingmaker.Visual.Trails;

[ExecuteInEditMode]
[ScriptExecutionOrder(10001)]
public class CompositeTrailRenderer : MonoBehaviour
{
	public enum TrailAlignment
	{
		View,
		World
	}

	public enum CurveMode
	{
		Lifetime,
		Length
	}

	private const float MIN_DIST = 0.001f;

	private List<TrailEmitter> m_ActiveTrails = new List<TrailEmitter>();

	private Mesh m_Mesh;

	private Dictionary<GameObject, bool> m_SpawnersEnabled = new Dictionary<GameObject, bool>();

	private CompositeAnimationCurve.Entry m_PrevOffsetRandom = new CompositeAnimationCurve.Entry
	{
		Amplitude = 0f,
		Frequency = 0f,
		OffsetX = 0f,
		OffsetY = 0f,
		ScrollSpeed = 0f
	};

	internal NativeArray<float3> Vertices;

	internal NativeArray<float2> Uv;

	internal NativeArray<float3> Normals;

	internal NativeArray<float4> Colors;

	internal NativeArray<int> Indices;

	internal int VertexOffset;

	internal int IndexOffset;

	private TrailCurveLut m_WidthOverLifetimeLut;

	private TrailCurveLut m_WidthOverLengthLut;

	private TrailGradientLut m_ColorOverLifetimeLut;

	private TrailGradientLut m_ColorOverLengthLut;

	private TrailCurveLut m_OffsetScaleLut;

	private NativeArray<OffsetEntryData> m_OffsetEntries;

	private bool m_LutsBaked;

	private bool m_LutsDirty;

	private NativeReference<int2> m_OffsetRef;

	private NativeArray<JobHandle> m_PointsJobHandles;

	public Material Material;

	public Transform ProbeAnchor;

	public bool UseLightProbes = true;

	public float Lifetime = 1f;

	public TrailAlignment Alignment;

	public Space UvSpace = Space.Self;

	[SerializeField]
	private float m_MinVertexDistance = 0.1f;

	public Vector3 PointVelocity = Vector3.up;

	public Gradient ColorOverLifetime;

	public Gradient ColorOverLength;

	public float MaxColorLenght;

	public Color MultiplyColor = Color.white;

	public float Width = 1f;

	public AnimationCurve WidthOverLifetime = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

	public AnimationCurve WidthOverLength = AnimationCurve.Linear(0f, 1f, 1f, 1f);

	public float MaxLength;

	public CurveMode OffsetCurveMode;

	public CompositeAnimationCurve.Entry OffsetCurveRandom = new CompositeAnimationCurve.Entry
	{
		Amplitude = 0f,
		Frequency = 0f,
		OffsetX = 0f,
		OffsetY = 0f,
		ScrollSpeed = 0f
	};

	public CompositeAnimationCurve OffsetCurve = new CompositeAnimationCurve();

	public List<TrailEmitter> Emitters = new List<TrailEmitter>();

	public Action WantRepaint;

	private int m_InstancingUpdateFrame = -1;

	private bool m_HasNoActiveEmitters;

	private static Gradient _WhiteGradient;

	public Mesh Mesh => m_Mesh;

	public float MinVertexDistance
	{
		get
		{
			m_MinVertexDistance = Mathf.Max(m_MinVertexDistance, 0.001f);
			return m_MinVertexDistance;
		}
	}

	public TrailAlignment GetEffectiveAlignment()
	{
		return Alignment;
	}

	private void OnEnable()
	{
		if (m_SpawnersEnabled.Count > 0)
		{
			foreach (KeyValuePair<GameObject, bool> item in m_SpawnersEnabled)
			{
				if (item.Key != null)
				{
					item.Key.SetActive(item.Value);
				}
			}
		}
		foreach (TrailEmitter emitter in Emitters)
		{
			emitter.Clear();
			emitter.ResetRandomUvOffset();
		}
		if (m_Mesh == null)
		{
			m_Mesh = new Mesh
			{
				name = $"{base.gameObject.name}_TrailMesh"
			};
			m_Mesh.MarkDynamic();
		}
	}

	private void Start()
	{
		foreach (TrailEmitter emitter in Emitters)
		{
			if (emitter.Spawner != null)
			{
				m_SpawnersEnabled[emitter.Spawner] = emitter.Spawner.activeInHierarchy;
			}
			if (emitter.SecondSpawner != null)
			{
				m_SpawnersEnabled[emitter.SecondSpawner] = emitter.SecondSpawner.activeInHierarchy;
			}
		}
		LateUpdate();
	}

	private void OnDisable()
	{
		DisposeEmitterPoints();
		DisposeNativeBuffers();
	}

	private void OnDestroy()
	{
		DisposeEmitterPoints();
		DisposeNativeBuffers();
		if (Application.isPlaying)
		{
			UnityEngine.Object.Destroy(m_Mesh);
		}
		else
		{
			UnityEngine.Object.DestroyImmediate(m_Mesh);
		}
	}

	private void DisposeEmitterPoints()
	{
		if (Emitters == null)
		{
			return;
		}
		foreach (TrailEmitter emitter in Emitters)
		{
			emitter?.DisposePoints();
		}
	}

	private void DisposeNativeBuffers()
	{
		if (Vertices.IsCreated)
		{
			Vertices.Dispose();
		}
		if (Normals.IsCreated)
		{
			Normals.Dispose();
		}
		if (Uv.IsCreated)
		{
			Uv.Dispose();
		}
		if (Colors.IsCreated)
		{
			Colors.Dispose();
		}
		if (Indices.IsCreated)
		{
			Indices.Dispose();
		}
		if (m_OffsetRef.IsCreated)
		{
			m_OffsetRef.Dispose();
		}
		if (m_PointsJobHandles.IsCreated)
		{
			m_PointsJobHandles.Dispose();
		}
		DisposeLuts();
	}

	private void DisposeLuts()
	{
		if (m_WidthOverLifetimeLut.IsCreated)
		{
			m_WidthOverLifetimeLut.Dispose();
		}
		if (m_WidthOverLengthLut.IsCreated)
		{
			m_WidthOverLengthLut.Dispose();
		}
		if (m_ColorOverLifetimeLut.IsCreated)
		{
			m_ColorOverLifetimeLut.Dispose();
		}
		if (m_ColorOverLengthLut.IsCreated)
		{
			m_ColorOverLengthLut.Dispose();
		}
		if (m_OffsetScaleLut.IsCreated)
		{
			m_OffsetScaleLut.Dispose();
		}
		if (m_OffsetEntries.IsCreated)
		{
			m_OffsetEntries.Dispose();
		}
		m_LutsBaked = false;
	}

	private void EnsureLutsBaked()
	{
		if (!m_LutsBaked || m_LutsDirty)
		{
			m_LutsBaked = false;
			DisposeLuts();
			m_WidthOverLifetimeLut = TrailCurveLut.Bake(WidthOverLifetime, Allocator.Persistent);
			m_WidthOverLengthLut = TrailCurveLut.Bake(WidthOverLength, Allocator.Persistent);
			m_ColorOverLifetimeLut = TrailGradientLut.Bake(ColorOverLifetime ?? GetWhiteGradient(), Allocator.Persistent);
			m_ColorOverLengthLut = TrailGradientLut.Bake(ColorOverLength ?? GetWhiteGradient(), Allocator.Persistent);
			m_OffsetScaleLut = TrailCurveLut.Bake(OffsetCurve.ScaleCurve, Allocator.Persistent);
			int num = ((OffsetCurve.Entries != null) ? OffsetCurve.Entries.Count : 0);
			m_OffsetEntries = new NativeArray<OffsetEntryData>(num, Allocator.Persistent);
			for (int i = 0; i < num; i++)
			{
				m_OffsetEntries[i] = OffsetEntryData.From(OffsetCurve.Entries[i]);
			}
			m_LutsBaked = true;
			m_LutsDirty = false;
		}
	}

	private static Gradient GetWhiteGradient()
	{
		if (_WhiteGradient == null)
		{
			_WhiteGradient = new Gradient();
			_WhiteGradient.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(Color.white, 0f),
				new GradientColorKey(Color.white, 1f)
			}, new GradientAlphaKey[2]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(1f, 1f)
			});
		}
		return _WhiteGradient;
	}

	private void LateUpdate()
	{
		using (Counters.Trails?.Measure())
		{
			if (!m_HasNoActiveEmitters && !(GetCamera() == null))
			{
				int pointsCount = UpdateEmitters(instancing: false);
				UpdateGeometry(pointsCount);
				DrawMesh(Matrix4x4.identity);
			}
		}
	}

	public void InstancingUpdate()
	{
		if (Time.frameCount != m_InstancingUpdateFrame && !m_HasNoActiveEmitters)
		{
			m_InstancingUpdateFrame = Time.frameCount;
			int pointsCount = UpdateEmitters(instancing: true);
			UpdateGeometry(pointsCount);
		}
	}

	private int UpdateEmitters(bool instancing)
	{
		m_ActiveTrails.Clear();
		VertexOffset = 0;
		IndexOffset = 0;
		int num = 0;
		bool flag = m_PrevOffsetRandom.Amplitude != OffsetCurveRandom.Amplitude || m_PrevOffsetRandom.Frequency != OffsetCurveRandom.Frequency || m_PrevOffsetRandom.OffsetX != OffsetCurveRandom.OffsetX || m_PrevOffsetRandom.OffsetY != OffsetCurveRandom.OffsetY || m_PrevOffsetRandom.ScrollSpeed != OffsetCurveRandom.ScrollSpeed;
		m_PrevOffsetRandom.Amplitude = OffsetCurveRandom.Amplitude;
		m_PrevOffsetRandom.Frequency = OffsetCurveRandom.Frequency;
		m_PrevOffsetRandom.OffsetX = OffsetCurveRandom.OffsetX;
		m_PrevOffsetRandom.OffsetY = OffsetCurveRandom.OffsetY;
		m_PrevOffsetRandom.ScrollSpeed = OffsetCurveRandom.ScrollSpeed;
		TrailEmitter.PointsUpdatePrologue prologue = BuildPointsUpdatePrologue();
		EnsureHandleBuffer(Emitters.Count);
		int num2 = 0;
		m_HasNoActiveEmitters = true;
		foreach (TrailEmitter emitter in Emitters)
		{
			if (!emitter.RandomInitialized || flag)
			{
				emitter.Randomize(this);
			}
			emitter.UpdateManaged(this, instancing);
			m_PointsJobHandles[num2] = emitter.ScheduleUpdatePoints(in prologue);
			num2++;
			m_HasNoActiveEmitters &= !emitter.Enabled;
		}
		if (num2 > 0)
		{
			JobHandle.CombineDependencies(m_PointsJobHandles.GetSubArray(0, num2)).Complete();
		}
		foreach (TrailEmitter emitter2 in Emitters)
		{
			emitter2.ApplyPointsJobResults();
			int spacedPointCount = emitter2.SpacedPointCount;
			if (spacedPointCount > 1)
			{
				m_ActiveTrails.Add(emitter2);
				num = Mathf.Max(num, spacedPointCount);
			}
		}
		m_HasNoActiveEmitters &= m_ActiveTrails.Count < 1;
		return num;
	}

	private void EnsureHandleBuffer(int requiredCount)
	{
		if (!m_PointsJobHandles.IsCreated || m_PointsJobHandles.Length < requiredCount)
		{
			int num;
			for (num = ((!m_PointsJobHandles.IsCreated) ? 1 : m_PointsJobHandles.Length); num < requiredCount; num *= 2)
			{
			}
			if (m_PointsJobHandles.IsCreated)
			{
				m_PointsJobHandles.Dispose();
			}
			m_PointsJobHandles = new NativeArray<JobHandle>(num, Allocator.Persistent);
		}
	}

	private TrailEmitter.PointsUpdatePrologue BuildPointsUpdatePrologue()
	{
		Camera camera = null;
		UIDollRooms instance = UIDollRooms.Instance;
		bool flag = (object)instance != null && instance.CharacterDollRoom?.IsVisible == true;
		if (flag)
		{
			camera = UIDollRooms.Instance.CharacterDollRoom.GetComponentInChildren<Camera>();
		}
		if (camera == null)
		{
			camera = Game.GetCamera();
		}
		bool flag2 = camera != null;
		Vector3 vector = (flag2 ? camera.transform.position : default(Vector3));
		TrailEmitter.PointsUpdatePrologue result = default(TrailEmitter.PointsUpdatePrologue);
		result.CameraPos = vector;
		result.HasCamera = flag2;
		result.IsDollroom = flag;
		result.ViewAlignment = GetEffectiveAlignment() == TrailAlignment.View;
		result.MaxLength = MaxLength;
		result.MinVertexDistance = MinVertexDistance;
		result.ScaledDeltaTime = Time.deltaTime;
		result.UnscaledDeltaTime = Time.unscaledDeltaTime;
		return result;
	}

	private void UpdateGeometry(int pointsCount)
	{
		if (m_ActiveTrails.Count <= 0)
		{
			return;
		}
		int num = pointsCount * 2 * Emitters.Count;
		int num2 = pointsCount * 6 * Emitters.Count;
		int num3 = (Vertices.IsCreated ? Vertices.Length : 0);
		if (num3 < num)
		{
			if (num3 != 0)
			{
				while (num3 < num)
				{
					num3 *= 2;
					num2 *= 2;
				}
			}
			else
			{
				num3 = num;
			}
			ReallocBuffers(num3, num2);
		}
		EnsureLutsBaked();
		if (!m_OffsetRef.IsCreated)
		{
			m_OffsetRef = new NativeReference<int2>(Allocator.Persistent);
		}
		TrailGeometryJob.RendererParams rendererParams = default(TrailGeometryJob.RendererParams);
		rendererParams.ViewAlignment = GetEffectiveAlignment() == TrailAlignment.View;
		rendererParams.Lifetime = Lifetime;
		rendererParams.MinVertexDistance = MinVertexDistance;
		rendererParams.MaxLength = MaxLength;
		rendererParams.MaxColorLenght = MaxColorLenght;
		rendererParams.UvSpace = ((UvSpace != Space.Self) ? 1 : 0);
		rendererParams.OffsetCurveMode = ((OffsetCurveMode != 0) ? 1 : 0);
		rendererParams.MultiplyColor = new float4(MultiplyColor.r, MultiplyColor.g, MultiplyColor.b, MultiplyColor.a);
		rendererParams.ScrollTime = Time.time;
		TrailGeometryJob.RendererParams renderer = rendererParams;
		m_OffsetRef.Value = new int2(VertexOffset, IndexOffset);
		JobHandle dependsOn = default(JobHandle);
		bool flag = false;
		foreach (TrailEmitter activeTrail in m_ActiveTrails)
		{
			TrailGeometryJob trailGeometryJob = default(TrailGeometryJob);
			trailGeometryJob.Points = activeTrail.Points;
			trailGeometryJob.OffsetEntries = m_OffsetEntries;
			trailGeometryJob.Emitter = activeTrail.BuildGeometryParams();
			trailGeometryJob.Renderer = renderer;
			trailGeometryJob.WidthOverLifetimeLut = m_WidthOverLifetimeLut;
			trailGeometryJob.WidthOverLengthLut = m_WidthOverLengthLut;
			trailGeometryJob.ColorOverLifetimeLut = m_ColorOverLifetimeLut;
			trailGeometryJob.ColorOverLengthLut = m_ColorOverLengthLut;
			trailGeometryJob.OffsetScaleLut = m_OffsetScaleLut;
			trailGeometryJob.Vertices = Vertices;
			trailGeometryJob.Normals = Normals;
			trailGeometryJob.Uv = Uv;
			trailGeometryJob.Colors = Colors;
			trailGeometryJob.Indices = Indices;
			trailGeometryJob.OffsetRef = m_OffsetRef;
			TrailGeometryJob jobData = trailGeometryJob;
			dependsOn = (flag ? jobData.Schedule(dependsOn) : jobData.Schedule());
			flag = true;
		}
		if (flag)
		{
			dependsOn.Complete();
		}
		int2 value = m_OffsetRef.Value;
		VertexOffset = value.x;
		IndexOffset = value.y;
		if (IndexOffset >= 3)
		{
			UpdateMesh();
		}
	}

	private void ReallocBuffers(int vertexCount, int indexCount)
	{
		if (Vertices.IsCreated)
		{
			Vertices.Dispose();
			Normals.Dispose();
			Uv.Dispose();
			Colors.Dispose();
			Indices.Dispose();
		}
		Vertices = new NativeArray<float3>(vertexCount, Allocator.Persistent);
		Normals = new NativeArray<float3>(vertexCount, Allocator.Persistent);
		Uv = new NativeArray<float2>(vertexCount, Allocator.Persistent);
		Colors = new NativeArray<float4>(vertexCount, Allocator.Persistent);
		Indices = new NativeArray<int>(indexCount, Allocator.Persistent);
	}

	public void DrawMesh(Matrix4x4 matrix)
	{
		if (m_ActiveTrails.Count > 0 && IndexOffset >= 3)
		{
			int layer = base.gameObject.layer;
			UIDollRooms instance = UIDollRooms.Instance;
			if ((object)instance != null && instance.CharacterDollRoom?.IsVisible == true)
			{
				layer = 15;
			}
			Graphics.DrawMesh(Mesh, matrix, Material, layer, null, 0, null, ShadowCastingMode.Off, receiveShadows: false, ProbeAnchor, UseLightProbes);
		}
	}

	private void UpdateMesh()
	{
		Mesh mesh = Mesh;
		mesh.Clear();
		mesh.SetVertices(Vertices, 0, VertexOffset);
		mesh.SetNormals(Normals, 0, VertexOffset);
		mesh.SetUVs(0, Uv, 0, VertexOffset);
		mesh.SetColors(Colors, 0, VertexOffset);
		mesh.SetIndices(Indices, 0, IndexOffset, MeshTopology.Triangles, 0);
	}

	private void OnDrawGizmosSelected()
	{
		if (WantRepaint != null)
		{
			WantRepaint();
		}
		foreach (TrailEmitter emitter in Emitters)
		{
			if (emitter.Spawner != null)
			{
				Gizmos.color = (emitter.Spawner.activeInHierarchy ? Color.red : new Color(1f, 0f, 0f, 0.5f));
				Gizmos.DrawWireSphere(emitter.Spawner.transform.position, 0.2f);
				emitter.DrawGizmos();
			}
		}
	}

	public float CalculateWidthScale(float normLifetime, float normPos, float pos)
	{
		float t = 1f - normLifetime;
		float num = WidthOverLifetime.EvaluateNormalized(t);
		float num2 = 1f;
		if (MaxLength > 0f)
		{
			num2 = WidthOverLength.EvaluateNormalized(pos / MaxLength);
		}
		else if (normPos > 0f)
		{
			num2 = WidthOverLength.EvaluateNormalized(normPos);
		}
		return num * num2;
	}

	public Color CalculateColor(float normLifetime, float normPos, float pos)
	{
		float time = 1f - normLifetime;
		Color color = ColorOverLifetime.Evaluate(time);
		time = ((!(MaxColorLenght > 0f)) ? normPos : Mathf.Clamp01(pos / MaxColorLenght));
		return color * (ColorOverLength.Evaluate(time) * MultiplyColor);
	}

	public float CalculateUv(float normPos, float posFromStart)
	{
		if (UvSpace == Space.Self)
		{
			return normPos;
		}
		return posFromStart;
	}

	public Vector3 CalculateOffset(ref Vector3 normal, float normLifetime, float normLength, CompositeAnimationCurve.Entry randomOffsets)
	{
		float time = 0f;
		if (OffsetCurveMode == CurveMode.Lifetime)
		{
			if (Lifetime > 0f)
			{
				time = 1f - normLifetime;
			}
		}
		else
		{
			time = normLength;
		}
		Vector3 value = normal.normalized;
		float num = 0f;
		num = ((randomOffsets == null) ? OffsetCurve.EvaluateNormalized(time) : OffsetCurve.EvaluateNormalizedWithOffsets(time, randomOffsets));
		MathHelper.Vector3Multiply(ref value, num, out value);
		return value;
	}

	public void SetEmittersEnabled(bool emit)
	{
		if (emit)
		{
			m_HasNoActiveEmitters = false;
		}
		foreach (TrailEmitter emitter in Emitters)
		{
			emitter.Enabled = emit;
		}
	}

	private void OnValidate()
	{
		m_MinVertexDistance = Mathf.Max(m_MinVertexDistance, 0.001f);
		m_LutsDirty = true;
	}

	private Camera GetCamera()
	{
		if (UIDollRooms.Instance != null)
		{
			CharacterDollRoom characterDollRoom = UIDollRooms.Instance.CharacterDollRoom;
			if (characterDollRoom != null && characterDollRoom.IsVisible)
			{
				Camera componentInChildren = characterDollRoom.GetComponentInChildren<Camera>();
				_ = Time.frameCount % 120;
				return componentInChildren;
			}
			if (Time.frameCount % 120 != 0)
			{
			}
		}
		else
		{
			_ = Time.frameCount % 120;
		}
		Camera camera = Game.GetCamera();
		_ = Time.frameCount % 120;
		return camera;
	}
}
