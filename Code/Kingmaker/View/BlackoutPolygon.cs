using System.Collections.Generic;
using Kingmaker.Blueprints.Area;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kingmaker.View;

[AddComponentMenu("Blackout Polygon")]
public class BlackoutPolygon : PolygonComponent, IInGameHandler<EntitySubscriber>, IInGameHandler, ISubscriber<IEntity>, ISubscriber, IEventTag<IInGameHandler, EntitySubscriber>, IEntitySubscriber, IReloadMechanicsHandler
{
	public const int MaxPoints = 64;

	private const string MaterialResourcePath = "BlackoutPolygon";

	private const string ShaderName = "Hidden/WH2/BlackoutPolygon";

	private const string MeshObjectName = "BlackoutPolygonMesh";

	private const float FloorTolerance = 0.25f;

	private static readonly int BlackoutPointsId = Shader.PropertyToID("_BlackoutPoints");

	private static readonly int BlackoutPointCountId = Shader.PropertyToID("_BlackoutPointCount");

	private static readonly int BlackoutCoverageId = Shader.PropertyToID("_BlackoutCoverage");

	private static readonly int BlackoutEdgeWidthId = Shader.PropertyToID("_BlackoutEdgeWidth");

	private static readonly int BlackoutHeightFromId = Shader.PropertyToID("_BlackoutHeightFrom");

	private static readonly int BlackoutHeightToId = Shader.PropertyToID("_BlackoutHeightTo");

	private static readonly int BlackoutHeightFadeId = Shader.PropertyToID("_BlackoutHeightFade");

	private static readonly int BlackoutBoundsId = Shader.PropertyToID("_BlackoutBounds");

	private static Material? s_Material;

	private static bool s_MaterialResolveFailed;

	[SerializeField]
	[Tooltip("Seconds a full blackout or dissipation takes. The whole contour fades together, so this is the entire animation - there is no front travelling across the room and the number does not depend on the contour's size. 0 switches instantly.")]
	private float m_FadeDuration = 2f;

	[SerializeField]
	[Tooltip("Width of the soft rim along the contour, in metres. The alpha ramps up over this distance INWARDS from the boundary, so the falloff eats into the zone and never spills outside it - a passage narrower than twice this value never reaches full black in its middle. The gizmo draws a second set of walls where full opacity starts, so this is visible while authoring. 0 gives a hard edge.")]
	private float m_EdgeWidth = 2f;

	[SerializeField]
	[Tooltip("Height of the blackout, in metres above this object's own origin. A surface higher than this is not painted, and neither is anything below the origin - put the object on the room's floor and set this above its ceiling. The gizmo walls are drawn at exactly this height, so what you see is what gets painted.")]
	private float m_Height = 5f;

	[SerializeField]
	[Tooltip("Height of the soft band under the top of the blackout, in metres. Without it anything reaching above the height - a pillar, a wall, a character - is cut by a perfectly horizontal line; over this distance it fades out instead, the same way the rim fades the contour. Measured DOWNWARDS from the height, so the black never climbs above it: at height 5 and fade 2 the paint is solid up to 3 metres and gone at 5. Nothing fades from below - that end is the room's floor, which has to stay absolutely black. The gizmo draws a second contour where full opacity ends. 0 gives the hard horizontal cut back.")]
	private float m_HeightFade = 1.5f;

	[SerializeField]
	[Tooltip("This zone's own look. Leave empty to use the shared Shaders/FogOfWar/Resources/BlackoutPolygon material. Any material on the Hidden/WH2/BlackoutPolygon shader works - a Material Variant of the shared one is the easy way to change only the density (Blackout Color alpha) or the brightness. Swapping it in play mode shows at once.")]
	private Material? m_Material;

	[SerializeField]
	[Tooltip("Draw the contour gizmo even when this object is not selected, so blackout zones stay visible while working on the rest of the room.")]
	private bool m_AlwaysShowGizmo;

	private readonly Vector4[] m_PointsBuffer = new Vector4[64];

	private readonly List<int> m_Triangles = new List<int>();

	private MeshRenderer? m_MeshRenderer;

	private MeshFilter? m_MeshFilter;

	private Mesh? m_Mesh;

	private GameObject? m_MeshObject;

	private MaterialPropertyBlock? m_PropertyBlock;

	private EntityViewBase? m_View;

	private bool m_MissingViewReported;

	private bool m_BadHierarchyReported;

	private bool m_ViewSearched;

	private IEntity? m_SubscribedEntity;

	private bool m_Animating;

	private bool m_LastRequested;

	private bool m_ContourDirty = true;

	private bool m_PropertiesDirty = true;

	private bool m_Snapped;

	private int m_PointCount;

	private Vector4 m_Bounds;

	private float m_Progress;

	private float m_Coverage;

	public float Coverage => m_Coverage;

	public bool IsFullyBlack
	{
		get
		{
			if (m_PointCount >= 3)
			{
				return m_Progress >= 1f;
			}
			return false;
		}
	}

	public bool? BlackoutRequested => ResolveSwitchData()?.IsInGame;

	public bool TrySetBlackout(bool blackout)
	{
		if (!Application.isPlaying)
		{
			PFLog.Default.Warning("BlackoutPolygon: toggling works in play mode only. Outside play mode use the Map Object View's 'Is In Game' checkbox to pick the state the area starts in.");
			return false;
		}
		IEntity entity = ResolveSwitchData();
		if (entity == null)
		{
			PFLog.Default.Error("BlackoutPolygon '" + base.name + "': no attached switch entity found below this component, nothing to write to. Add a child GameObject with a Map Object View.");
			return false;
		}
		entity.IsInGame = blackout;
		PFLog.Default.Log($"BlackoutPolygon '{base.name}': IsInGame -> {entity.IsInGame}");
		return true;
	}

	private void Reset()
	{
		base.Closed = true;
		GizmoColor = new Color(0.55f, 0.25f, 0.9f, 0.25f);
	}

	private void OnValidate()
	{
		m_FadeDuration = Mathf.Max(0f, m_FadeDuration);
		m_EdgeWidth = Mathf.Max(0f, m_EdgeWidth);
		m_Height = Mathf.Max(0.01f, m_Height);
		m_HeightFade = Mathf.Clamp(m_HeightFade, 0f, m_Height);
		m_ContourDirty = true;
		m_PropertiesDirty = true;
		if (m_MeshRenderer != null)
		{
			m_MeshRenderer.sharedMaterial = ResolveMaterial();
		}
	}

	protected override void OnDrawGizmosSelected()
	{
		if (!m_AlwaysShowGizmo)
		{
			DrawContourGizmo();
		}
	}

	private void OnDrawGizmos()
	{
		if (m_AlwaysShowGizmo)
		{
			DrawContourGizmo();
		}
	}

	private void DrawContourGizmo()
	{
		List<Vector3> points = base.Points;
		if (points.Count >= 2)
		{
			Color color = Gizmos.color;
			Matrix4x4 matrix = Gizmos.matrix;
			Matrix4x4 localToWorldMatrix = base.transform.localToWorldMatrix;
			Color gizmoColor = GizmoColor;
			Color color2 = new Color(GizmoColor.r, GizmoColor.g, GizmoColor.b, 1f);
			for (int i = 0; i < points.Count; i++)
			{
				Vector3 vector = points[i];
				Vector3 vector2 = points[(i + 1) % points.Count];
				Gizmos.color = gizmoColor;
				DrawWall(vector, vector2, localToWorldMatrix);
				Gizmos.matrix = localToWorldMatrix;
				Gizmos.color = color2;
				Gizmos.DrawLine(vector, vector2);
				Gizmos.DrawLine(vector + Vector3.up * m_Height, vector2 + Vector3.up * m_Height);
			}
			DrawSoftEdgeGizmo(localToWorldMatrix);
			DrawHeightFadeGizmo(localToWorldMatrix);
			Gizmos.matrix = matrix;
			Gizmos.color = color;
		}
	}

	private void DrawSoftEdgeGizmo(Matrix4x4 localToWorld)
	{
		List<Vector3> points = base.Points;
		if (m_EdgeWidth <= 0f || points.Count < 3)
		{
			return;
		}
		float num = ((CalculateSignedArea(points) > 0f) ? 1f : (-1f));
		Color gizmoColor = GizmoColor;
		gizmoColor.a *= 0.5f;
		Color color = new Color(GizmoColor.r, GizmoColor.g, GizmoColor.b, 0.5f);
		for (int i = 0; i < points.Count; i++)
		{
			Vector3 vector = points[i];
			Vector3 vector2 = points[(i + 1) % points.Count];
			Vector2 vector3 = new Vector2(vector2.x - vector.x, vector2.z - vector.z);
			if (!(vector3.sqrMagnitude <= Mathf.Epsilon))
			{
				vector3.Normalize();
				Vector3 vector4 = new Vector3(0f - vector3.y, 0f, vector3.x) * (m_EdgeWidth * num);
				Gizmos.color = gizmoColor;
				DrawWall(vector + vector4, vector2 + vector4, localToWorld);
				Gizmos.matrix = localToWorld;
				Gizmos.color = color;
				Gizmos.DrawLine(vector + vector4, vector2 + vector4);
				Gizmos.DrawLine(vector + vector4 + Vector3.up * m_Height, vector2 + vector4 + Vector3.up * m_Height);
			}
		}
	}

	private void DrawHeightFadeGizmo(Matrix4x4 localToWorld)
	{
		List<Vector3> points = base.Points;
		if (!(m_HeightFade <= 0f) && points.Count >= 2)
		{
			Gizmos.matrix = localToWorld;
			Gizmos.color = new Color(GizmoColor.r, GizmoColor.g, GizmoColor.b, 0.5f);
			Vector3 vector = Vector3.up * (m_Height - m_HeightFade);
			for (int i = 0; i < points.Count; i++)
			{
				Gizmos.DrawLine(points[i] + vector, points[(i + 1) % points.Count] + vector);
			}
		}
	}

	private static float CalculateSignedArea(List<Vector3> points)
	{
		float num = 0f;
		for (int i = 0; i < points.Count; i++)
		{
			Vector3 vector = points[i];
			Vector3 vector2 = points[(i + 1) % points.Count];
			num += vector.x * vector2.z - vector2.x * vector.z;
		}
		return num * 0.5f;
	}

	private void DrawWall(Vector3 from, Vector3 to, Matrix4x4 localToWorld)
	{
		from.y = to.y;
		Vector3 vector = to - from;
		float magnitude = vector.magnitude;
		if (!(magnitude <= Mathf.Epsilon))
		{
			Vector3 pos = from + vector / 2f + Vector3.up * (m_Height / 2f);
			Gizmos.matrix = localToWorld * Matrix4x4.TRS(pos, Quaternion.FromToRotation(Vector3.right, vector), new Vector3(magnitude, m_Height, 0.01f));
			Gizmos.DrawCube(Vector3.zero, Vector3.one);
		}
	}

	protected void OnEnable()
	{
		if (Application.isPlaying)
		{
			m_ContourDirty = true;
			m_PropertiesDirty = true;
			m_Snapped = false;
			m_Progress = 0f;
			m_Coverage = 0f;
			m_Animating = false;
			m_SubscribedEntity = null;
			m_ViewSearched = false;
		}
	}

	protected void OnDisable()
	{
		DetachFromEntity();
		DestroyMeshObject();
	}

	protected void OnDestroy()
	{
		DetachFromEntity();
		DestroyMeshObject();
	}

	private void LateUpdate()
	{
		if (m_ContourDirty)
		{
			RebuildContour();
		}
		if (m_PointCount < 3)
		{
			SetRendererEnabled(value: false);
			return;
		}
		if (m_SubscribedEntity == null)
		{
			TryAttachToEntity();
		}
		if (!m_Animating)
		{
			if (m_Coverage > 0.0001f)
			{
				SetRendererEnabled(value: true);
				if (m_PropertiesDirty)
				{
					PushProperties();
				}
			}
			return;
		}
		float num = (m_LastRequested ? 1f : 0f);
		if (!m_Snapped)
		{
			m_Snapped = true;
			m_Progress = num;
		}
		else
		{
			float maxDelta = ((m_FadeDuration > 0.0001f) ? (GetDeltaTime() / m_FadeDuration) : 1f);
			m_Progress = Mathf.MoveTowards(m_Progress, num, maxDelta);
		}
		m_Coverage = Mathf.SmoothStep(0f, 1f, m_Progress);
		m_Animating = m_Progress != num;
		bool flag = m_Coverage > 0.0001f;
		SetRendererEnabled(flag);
		if (flag)
		{
			PushProperties();
		}
	}

	private static float GetDeltaTime()
	{
		TimeController timeController = Game.Instance?.TimeController;
		float num = ((timeController != null) ? Mathf.Max(0f, timeController.TimeScale) : 1f);
		return Time.deltaTime * num;
	}

	private void TryAttachToEntity()
	{
		IEntity entity = ResolveSwitchData();
		if (entity != null)
		{
			m_SubscribedEntity = entity;
			EventBus.Subscribe(this);
			m_LastRequested = entity.IsInGame;
			m_Snapped = false;
			m_Animating = true;
		}
		else if (!(ResolveView() != null) && !m_MissingViewReported)
		{
			m_MissingViewReported = true;
			PFLog.Default.Warning("BlackoutPolygon '" + base.name + "' found no EntityViewBase below it, so nothing can toggle it. Add a child GameObject with a Map Object View and switch it with the HideMapObject action. Staying blacked out until then.");
			m_LastRequested = true;
			m_Snapped = false;
			m_Animating = true;
		}
	}

	private void DetachFromEntity()
	{
		if (m_SubscribedEntity != null)
		{
			EventBus.Unsubscribe(this);
			m_SubscribedEntity = null;
		}
	}

	IEntity? IEntitySubscriber.GetSubscribingEntity()
	{
		return m_SubscribedEntity;
	}

	void IInGameHandler.HandleObjectInGameChanged()
	{
		if (m_SubscribedEntity != null)
		{
			m_LastRequested = m_SubscribedEntity.IsInGame;
			m_Animating = true;
		}
	}

	public void OnBeforeMechanicsReload()
	{
	}

	public void OnMechanicsReloaded(IReadOnlyList<SceneReference> reloadedScenes)
	{
		DetachFromEntity();
		TryAttachToEntity();
	}

	private IEntity? ResolveSwitchData()
	{
		return ResolveView()?.Data;
	}

	private EntityViewBase? ResolveView()
	{
		if (m_View != null)
		{
			return m_View;
		}
		if (m_ViewSearched)
		{
			return null;
		}
		m_ViewSearched = true;
		EntityViewBase[] componentsInChildren = GetComponentsInChildren<EntityViewBase>(includeInactive: true);
		foreach (EntityViewBase entityViewBase in componentsInChildren)
		{
			if (entityViewBase != null && entityViewBase.gameObject != base.gameObject)
			{
				m_View = entityViewBase;
				return m_View;
			}
		}
		EntityViewBase componentInParent = GetComponentInParent<EntityViewBase>(includeInactive: true);
		if (componentInParent != null && !m_BadHierarchyReported)
		{
			m_BadHierarchyReported = true;
			PFLog.Default.Error("BlackoutPolygon '" + base.name + "': the switch view '" + componentInParent.name + "' sits on this GameObject or above it. HideMapObject will then deactivate this component along with the view, the dissipation will be cut off in one frame and the blackout will not come back. Put BlackoutPolygon on a PARENT object and the Map Object View on a CHILD - the same shape FogOfWarRevealerSettings uses above its own view.");
		}
		m_View = componentInParent;
		return m_View;
	}

	private void RebuildContour()
	{
		m_ContourDirty = false;
		m_PropertiesDirty = true;
		List<Vector3> points = base.Points;
		m_PointCount = Mathf.Min(points.Count, 64);
		if (points.Count > 64)
		{
			PFLog.Default.Error($"BlackoutPolygon '{base.name}' has {points.Count} points, only the first {64} are used. " + "Simplify the contour.");
		}
		if (TryCalculateContourBounds(out var min, out var max))
		{
			m_Bounds = new Vector4(min.x, min.y, max.x, max.y);
			for (int i = 0; i < m_PointCount; i++)
			{
				Vector3 vector = points[i];
				m_PointsBuffer[i] = new Vector4(vector.x, vector.z, 0f, 0f);
			}
			for (int j = m_PointCount; j < 64; j++)
			{
				m_PointsBuffer[j] = Vector4.zero;
			}
			BuildDrawVolume(min, max);
		}
	}

	private bool TryCalculateContourBounds(out Vector2 min, out Vector2 max)
	{
		min = Vector2.zero;
		max = Vector2.zero;
		List<Vector3> points = base.Points;
		int num = Mathf.Min(points.Count, 64);
		if (num < 3)
		{
			return false;
		}
		min = new Vector2(float.MaxValue, float.MaxValue);
		max = new Vector2(float.MinValue, float.MinValue);
		for (int i = 0; i < num; i++)
		{
			Vector2 rhs = new Vector2(points[i].x, points[i].z);
			min = Vector2.Min(min, rhs);
			max = Vector2.Max(max, rhs);
		}
		return true;
	}

	private void BuildDrawVolume(Vector2 min, Vector2 max)
	{
		min -= new Vector2(1f, 1f);
		max += new Vector2(1f, 1f);
		float num = m_Height + 1f;
		float num2 = -1.25f;
		Vector3[] array = new Vector3[8]
		{
			new Vector3(min.x, num2, min.y),
			new Vector3(max.x, num2, min.y),
			new Vector3(max.x, num2, max.y),
			new Vector3(min.x, num2, max.y),
			new Vector3(min.x, num, min.y),
			new Vector3(max.x, num, min.y),
			new Vector3(max.x, num, max.y),
			new Vector3(min.x, num, max.y)
		};
		Vector3 center = new Vector3((min.x + max.x) * 0.5f, (num + num2) * 0.5f, (min.y + max.y) * 0.5f);
		m_Triangles.Clear();
		AddQuad(array, center, 0, 1, 2, 3);
		AddQuad(array, center, 4, 5, 6, 7);
		AddQuad(array, center, 0, 1, 5, 4);
		AddQuad(array, center, 1, 2, 6, 5);
		AddQuad(array, center, 2, 3, 7, 6);
		AddQuad(array, center, 3, 0, 4, 7);
		EnsureMeshObject();
		if (!(m_Mesh == null))
		{
			m_Mesh.Clear();
			m_Mesh.vertices = array;
			m_Mesh.SetTriangles(m_Triangles, 0);
			m_Mesh.RecalculateBounds();
		}
	}

	private void AddQuad(Vector3[] corners, Vector3 center, int a, int b, int c, int d)
	{
		AddTriangle(corners, center, a, b, c);
		AddTriangle(corners, center, a, c, d);
	}

	private void AddTriangle(Vector3[] corners, Vector3 center, int a, int b, int c)
	{
		Vector3 lhs = Vector3.Cross(corners[b] - corners[a], corners[c] - corners[a]);
		Vector3 rhs = (corners[a] + corners[b] + corners[c]) / 3f - center;
		bool flag = Vector3.Dot(lhs, rhs) > 0f;
		m_Triangles.Add(a);
		m_Triangles.Add(flag ? b : c);
		m_Triangles.Add(flag ? c : b);
	}

	private void EnsureMeshObject()
	{
		if (!(m_MeshObject != null))
		{
			Material material = ResolveMaterial();
			if (!(material == null))
			{
				m_Mesh = new Mesh
				{
					name = "BlackoutPolygonMesh",
					hideFlags = HideFlags.HideAndDontSave
				};
				m_MeshObject = new GameObject("BlackoutPolygonMesh")
				{
					hideFlags = HideFlags.HideAndDontSave
				};
				m_MeshObject.transform.SetParent(base.transform, worldPositionStays: false);
				m_MeshFilter = m_MeshObject.AddComponent<MeshFilter>();
				m_MeshFilter.sharedMesh = m_Mesh;
				m_MeshRenderer = m_MeshObject.AddComponent<MeshRenderer>();
				m_MeshRenderer.sharedMaterial = material;
				m_MeshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				m_MeshRenderer.receiveShadows = false;
				m_MeshRenderer.lightProbeUsage = LightProbeUsage.Off;
				m_MeshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
				m_MeshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
				m_MeshRenderer.allowOcclusionWhenDynamic = false;
				m_MeshRenderer.enabled = false;
				m_PropertiesDirty = true;
			}
		}
	}

	private void DestroyMeshObject()
	{
		if (m_MeshObject != null)
		{
			Object.Destroy(m_MeshObject);
			m_MeshObject = null;
		}
		if (m_Mesh != null)
		{
			Object.Destroy(m_Mesh);
			m_Mesh = null;
		}
		m_MeshFilter = null;
		m_MeshRenderer = null;
		m_PropertiesDirty = true;
	}

	private void SetRendererEnabled(bool value)
	{
		if (!(m_MeshRenderer == null) && m_MeshRenderer.enabled != value)
		{
			m_MeshRenderer.enabled = value;
		}
	}

	private void PushProperties()
	{
		if (!(m_MeshRenderer == null))
		{
			if (m_PropertyBlock == null)
			{
				m_PropertyBlock = new MaterialPropertyBlock();
			}
			if (m_PropertiesDirty)
			{
				m_PropertiesDirty = false;
				m_PropertyBlock.SetVectorArray(BlackoutPointsId, m_PointsBuffer);
				m_PropertyBlock.SetFloat(BlackoutPointCountId, m_PointCount);
				m_PropertyBlock.SetFloat(BlackoutEdgeWidthId, m_EdgeWidth);
				m_PropertyBlock.SetFloat(BlackoutHeightFromId, -0.25f);
				m_PropertyBlock.SetFloat(BlackoutHeightToId, m_Height);
				m_PropertyBlock.SetFloat(BlackoutHeightFadeId, m_HeightFade);
				m_PropertyBlock.SetVector(BlackoutBoundsId, m_Bounds);
			}
			m_PropertyBlock.SetFloat(BlackoutCoverageId, m_Coverage);
			m_MeshRenderer.SetPropertyBlock(m_PropertyBlock);
		}
	}

	private Material? ResolveMaterial()
	{
		if (m_Material == null)
		{
			return SureMaterial();
		}
		if (m_Material.shader == null || m_Material.shader.name != "Hidden/WH2/BlackoutPolygon")
		{
			PFLog.Default.Warning("BlackoutPolygon '" + base.name + "': material '" + m_Material.name + "' is not on Hidden/WH2/BlackoutPolygon, so the shared material is drawn instead.");
			return SureMaterial();
		}
		return m_Material;
	}

	private static Material? SureMaterial()
	{
		if (s_Material != null || s_MaterialResolveFailed)
		{
			return s_Material;
		}
		s_Material = Resources.Load<Material>("BlackoutPolygon");
		if (s_Material == null)
		{
			s_MaterialResolveFailed = true;
			PFLog.Default.Error("BlackoutPolygon: material 'Resources/BlackoutPolygon' not found, so nothing can be drawn. Expected at WH2/Assets/Shaders/FogOfWar/Resources/BlackoutPolygon.mat.");
		}
		return s_Material;
	}
}
