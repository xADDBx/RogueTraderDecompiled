using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.AreaEffects;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Kingmaker.Utility.CodeTimer;
using Kingmaker.View.MapObjects.SriptZones;
using Kingmaker.View.Mechanics;
using Kingmaker.Visual.Particles;
using Owlcat.Runtime.Core.Logging;
using Pathfinding;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kingmaker.View.MapObjects;

[KnowledgeDatabaseID("6c9e918a566788343b39a46a9e3f3a1c")]
public class AreaEffectView : MechanicEntityView, IGameModeHandler, ISubscriber, IPartyCombatHandler
{
	private readonly struct SpawnedFx
	{
		public readonly AreaEffectFxSlot Slot;

		public readonly string AssetId;

		public readonly GameObject Instance;

		public SpawnedFx(AreaEffectFxSlot slot, [NotNull] string assetId, [NotNull] GameObject instance)
		{
			Slot = slot;
			AssetId = assetId;
			Instance = instance;
		}
	}

	[SerializeField]
	private BlueprintAbilityAreaEffectReference m_Blueprint;

	[SerializeField]
	private BlueprintUnitReference m_Caster;

	[CanBeNull]
	private MechanicsContext m_Context;

	private TargetWrapper m_Target;

	private TimeSpan m_CreationTime;

	private TimeSpan? m_Duration;

	private OverrideAreaEffectPatternData? m_OverridePatternData;

	private readonly List<SpawnedFx> m_SpawnedFxObjects = new List<SpawnedFx>();

	private readonly List<GameObject> m_ManagedFxSettingsEffects = new List<GameObject>();

	private NavmeshCut m_NavmeshCut;

	[CanBeNull]
	private CustomGridNodeBase m_TargetNode;

	private int m_LastAppliedPatternRadius = int.MinValue;

	[CanBeNull]
	private HideFxInCutscenesAndDialogs m_HideFxComponent;

	private bool m_FxHidden;

	private IScriptZoneShape m_Shape;

	private static Material s_OutlineMaterial;

	private GameObject m_OutlineObject;

	private static MaterialPropertyBlock s_OutlinePropertyBlock;

	private const int OutlineTextureSize = 512;

	private const float OutlineRingRadius = 0.48f;

	private const float OutlineRingThickness = 0.0025f;

	private const float OutlineAlpha = 0.7f;

	private static readonly Color OutlineColor = new Color(0.15f, 1f, 0.25f);

	public IScriptZoneShape Shape => m_Shape ?? GetComponent<IScriptZoneShape>();

	public bool OnUnit { get; set; }

	private TargetWrapper Target => m_Target ?? new TargetWrapper(base.ViewTransform.position);

	public MechanicsContext Context => m_Context;

	public new AreaEffectEntity Data => (AreaEffectEntity)base.Data;

	public void InitAtRuntime([NotNull] MechanicsContext context, [NotNull] BlueprintAbilityAreaEffect blueprint, [NotNull] TargetWrapper target, TimeSpan creationTime, TimeSpan? duration, OverrideAreaEffectPatternData? overridenPatternData = null, bool getOrientationFromCaster = false)
	{
		m_Blueprint = blueprint.ToReference<BlueprintAbilityAreaEffectReference>();
		m_Context = context;
		m_Target = target;
		m_CreationTime = creationTime;
		m_Duration = duration;
		m_OverridePatternData = overridenPatternData;
		base.name = $"Area effect ({blueprint})";
		base.ViewTransform.position = (OnUnit ? target.Point : target.NearestNode.Vector3Position);
		if (context.MaybeCaster != null && getOrientationFromCaster)
		{
			base.ViewTransform.rotation = Quaternion.Euler(0f, context.MaybeCaster.Orientation, 0f);
		}
		IScriptZoneShape shape;
		if (!blueprint.IsAllArea)
		{
			IScriptZoneShape scriptZoneShape = base.gameObject.AddComponent<ScriptZonePattern>();
			shape = scriptZoneShape;
		}
		else
		{
			IScriptZoneShape scriptZoneShape = base.gameObject.AddComponent<ScriptZoneAllArea>();
			shape = scriptZoneShape;
		}
		m_Shape = shape;
		new GameObject("Locator_GroundFX").transform.SetParent(base.ViewTransform, worldPositionStays: false);
	}

	protected override void OnDidAttachToData()
	{
		base.OnDidAttachToData();
		UpdatePatternIfNecessary(Data.Blueprint);
		m_HideFxComponent = m_Blueprint.Get()?.GetComponent<HideFxInCutscenesAndDialogs>();
		m_FxHidden = m_HideFxComponent != null && IsCutsceneOrDialogActive();
		SpawnFxs();
	}

	public void UpdatePatternIfNecessary(BlueprintAbilityAreaEffect blueprint)
	{
		if (!Game.Instance.CurrentlyLoadedArea.IsNavmeshArea || m_Context == null || m_Target == null || !(Shape is ScriptZonePattern scriptZonePattern))
		{
			return;
		}
		CustomGridNodeBase targetNode = m_TargetNode;
		m_TargetNode = m_Target.NearestNode;
		AoEPattern pattern = blueprint.Pattern;
		int num = pattern?.Radius ?? 0;
		int effectivePatternRadius = Data.GetEffectivePatternRadius(num);
		if (scriptZonePattern.ApplicationNodeExists && targetNode == m_TargetNode && m_LastAppliedPatternRadius == effectivePatternRadius)
		{
			return;
		}
		CustomGridNodeBase nearestNodeXZUnwalkable = (Data.CasterNodePositionAtSpawn ?? m_Context.MaybeCaster?.Position ?? m_Target.Point).GetNearestNodeXZUnwalkable();
		AoEPattern aoEPattern = ((effectivePatternRadius != num) ? AoEPattern.CopyAndOverrideRadius(pattern, effectivePatternRadius) : pattern);
		MechanicEntity caster;
		if (OnUnit)
		{
			MechanicEntity entity = m_Target.Entity;
			if (entity != null)
			{
				caster = entity;
				goto IL_010c;
			}
		}
		caster = base.EntityData;
		goto IL_010c;
		IL_010c:
		CustomGridNodeBase actualCastNode;
		OrientedPatternData pattern2 = AoEPatternHelper.GetOrientedPattern(null, caster, aoEPattern, blueprint, nearestNodeXZUnwalkable, m_TargetNode, castOnSameLevel: false, aoEPattern.CanBeDirectional, coveredTargetsOnly: false, out actualCastNode);
		actualCastNode = pattern2.ApplicationNode ?? actualCastNode;
		if (m_OverridePatternData.HasValue)
		{
			actualCastNode = m_OverridePatternData.Value.Pattern.ApplicationNode ?? actualCastNode;
			if (m_OverridePatternData.Value.OverridePatternWithAttackPattern)
			{
				CustomGridNodeBase appliedNode = actualCastNode;
				float y = actualCastNode.Vector3Position.y;
				OrientedPatternData pattern3 = m_OverridePatternData.Value.Pattern;
				scriptZonePattern.SetPattern(appliedNode, y, in pattern3);
				return;
			}
			if (m_TargetNode == null)
			{
				throw new Exception("AreaEffectView[" + base.name + "]: m_TargetNode is null");
			}
			pattern2 = SetupAreaEffectPatternNotFromPatternCenter(blueprint, base.EntityData, nearestNodeXZUnwalkable, actualCastNode, m_TargetNode);
		}
		scriptZonePattern.SetPattern(actualCastNode, actualCastNode.Vector3Position.y, in pattern2);
		AdjustPositionFromPattern(actualCastNode);
		m_LastAppliedPatternRadius = effectivePatternRadius;
		if (m_OutlineObject != null && m_OutlineObject.activeSelf)
		{
			UpdateOutlineTransform();
		}
	}

	private void AdjustPositionFromPattern(CustomGridNodeBase applicationNode)
	{
		base.ViewTransform.position = applicationNode.Vector3Position;
	}

	private static OrientedPatternData SetupAreaEffectPatternNotFromPatternCenter(BlueprintAbilityAreaEffect blueprint, MechanicEntity caster, CustomGridNodeBase casterNode, CustomGridNodeBase applicationNode, [NotNull] CustomGridNodeBase targetNode)
	{
		CustomGridNodeBase innerNodeNearestToTarget = caster.GetInnerNodeNearestToTarget(casterNode, targetNode.Vector3Position);
		CustomGridNodeBase outerNodeNearestToTarget = caster.GetOuterNodeNearestToTarget(casterNode, targetNode.Vector3Position);
		using (ProfileScope.New("GetOriented from AreaEffectView"))
		{
			Vector3 castDirection = AoEPattern.GetCastDirection(blueprint.Pattern.Type, innerNodeNearestToTarget, applicationNode, targetNode);
			return blueprint.Pattern.GetOriented(innerNodeNearestToTarget, outerNodeNearestToTarget, castDirection, ((IAbilityAoEPatternProvider)blueprint).IsIgnoreLos, ((IAbilityAoEPatternProvider)blueprint).IsIgnoreLevelDifference, isDirectional: true, coveredTargetsOnly: false, blueprint.UseMeleeLos);
		}
	}

	public bool Contains(BaseUnitEntity unit)
	{
		return Shape.Contains(unit.Position, unit.SizeRect, unit.Forward);
	}

	public bool Contains(Vector3 point, IntRect size = default(IntRect))
	{
		return Shape.Contains(point, size, Vector3.forward);
	}

	public bool Contains(CustomGridNodeBase node, IntRect size = default(IntRect))
	{
		return Shape.Contains(node, size, Vector3.forward);
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		if (m_NavmeshCut != null)
		{
			UnityEngine.Object.Destroy(m_NavmeshCut);
		}
	}

	public override Entity CreateEntityData(bool load)
	{
		return Entity.Initialize(new AreaEffectEntity(this, m_Context, m_Blueprint.Get(), Target, m_CreationTime, m_Duration, OnUnit));
	}

	public void SpawnFxs()
	{
		if (!m_FxHidden)
		{
			AreaEffectFxSlotsPart areaEffectFxSlotsPart = Data?.GetOptional<AreaEffectFxSlotsPart>();
			if (areaEffectFxSlotsPart == null || !areaEffectFxSlotsPart.Has(AreaEffectFxSlot.Default))
			{
				ApplyFxSlot(AreaEffectFxSlot.Default, m_Blueprint.Get().Fx);
			}
			areaEffectFxSlotsPart?.ApplyTo(this);
		}
	}

	public void ApplyFxSlot(AreaEffectFxSlot slot, [CanBeNull] PrefabLink link)
	{
		AreaEffectEntity data = Data;
		if (data == null || !data.IsInGame || Data.IsEnded || m_FxHidden)
		{
			return;
		}
		string text = (string.IsNullOrEmpty(link?.AssetId) ? null : link.AssetId);
		for (int num = m_SpawnedFxObjects.Count - 1; num >= 0; num--)
		{
			if (m_SpawnedFxObjects[num].Slot == slot)
			{
				if (m_SpawnedFxObjects[num].AssetId == text)
				{
					return;
				}
				FxHelper.Destroy(m_SpawnedFxObjects[num].Instance);
				m_SpawnedFxObjects.RemoveAt(num);
			}
		}
		if (text != null)
		{
			GameObject gameObject = SpawnFxInstance(link);
			if (gameObject != null)
			{
				m_SpawnedFxObjects.Add(new SpawnedFx(slot, text, gameObject));
			}
		}
	}

	[CanBeNull]
	private GameObject SpawnFxInstance([NotNull] PrefabLink link)
	{
		GameObject gameObject = link.Load();
		if (gameObject == null)
		{
			return null;
		}
		if (!OnUnit)
		{
			return FxHelper.SpawnFxOnGameObject(gameObject, base.gameObject);
		}
		MechanicEntityView mechanicEntityView = m_Target.Entity?.View;
		if (mechanicEntityView == null)
		{
			LogChannel.Default.Error("Missing target unit view reference during FX spawn. m_Target " + m_Target.EntityRef.Id + ". AreaEffectView " + UniqueId);
			return null;
		}
		return FxHelper.SpawnFxOnEntity(gameObject, mechanicEntityView);
	}

	public void AttachManagedFx(GameObject[] effects)
	{
		if (effects == null || effects.Length == 0)
		{
			return;
		}
		foreach (GameObject gameObject in effects)
		{
			if (gameObject != null && !gameObject.TryGetComponent<AutoDestroy>(out var _))
			{
				m_ManagedFxSettingsEffects.Add(gameObject);
			}
		}
	}

	public void OnGameModeStart(GameModeType gameMode)
	{
		if (m_HideFxComponent == null)
		{
			return;
		}
		if (IsCutsceneOrDialogActive())
		{
			if (!m_FxHidden)
			{
				HideFxs();
			}
		}
		else
		{
			TryRestoreFxs();
		}
	}

	public void OnGameModeStop(GameModeType gameMode)
	{
	}

	public void HandlePartyCombatStateChanged(bool inCombat)
	{
		if (inCombat)
		{
			TryRestoreFxs();
		}
	}

	private void TryRestoreFxs()
	{
		if (m_FxHidden && !IsCutsceneOrDialogActive())
		{
			HideFxInCutscenesAndDialogs hideFxComponent = m_HideFxComponent;
			if (hideFxComponent == null || !hideFxComponent.RestoreOnlyInCombat || Game.Instance.Player.IsInCombat)
			{
				m_FxHidden = false;
				SpawnFxs();
			}
		}
	}

	private static bool IsCutsceneOrDialogActive()
	{
		if (!Game.Instance.IsModeActive(GameModeType.Cutscene))
		{
			return Game.Instance.IsModeActive(GameModeType.Dialog);
		}
		return true;
	}

	private void HideFxs()
	{
		m_FxHidden = true;
		foreach (SpawnedFx spawnedFxObject in m_SpawnedFxObjects)
		{
			FxHelper.Destroy(spawnedFxObject.Instance);
		}
		m_SpawnedFxObjects.Clear();
	}

	public void RemoveFxs()
	{
		foreach (SpawnedFx spawnedFxObject in m_SpawnedFxObjects)
		{
			FxHelper.Destroy(spawnedFxObject.Instance);
		}
		m_SpawnedFxObjects.Clear();
		foreach (GameObject managedFxSettingsEffect in m_ManagedFxSettingsEffects)
		{
			FxHelper.Destroy(managedFxSettingsEffect);
		}
		m_ManagedFxSettingsEffects.Clear();
		if (!m_FxHidden && !(m_Blueprint.Get().FxOnEndAreaEffect == null))
		{
			GameObject gameObject = m_Blueprint.Get().FxOnEndAreaEffect.Load();
			if (gameObject != null)
			{
				FxHelper.SpawnFxOnGameObject(gameObject, base.gameObject);
			}
		}
	}

	public void SetOutlineVisible(bool visible)
	{
		if (!visible)
		{
			m_OutlineObject?.SetActive(value: false);
			return;
		}
		if (m_OutlineObject == null)
		{
			Material orCreateOutlineMaterial = GetOrCreateOutlineMaterial();
			if (orCreateOutlineMaterial == null)
			{
				return;
			}
			m_OutlineObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			m_OutlineObject.name = "AreaEffectOutline";
			UnityEngine.Object.Destroy(m_OutlineObject.GetComponent<Collider>());
			m_OutlineObject.transform.SetParent(base.ViewTransform, worldPositionStays: false);
			MeshRenderer component = m_OutlineObject.GetComponent<MeshRenderer>();
			component.sharedMaterial = orCreateOutlineMaterial;
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
		}
		ApplyOutlineColor();
		UpdateOutlineTransform();
		m_OutlineObject.SetActive(value: true);
	}

	protected override void OnWillDetachFromData()
	{
		base.OnWillDetachFromData();
		if (!(m_OutlineObject == null))
		{
			UnityEngine.Object.Destroy(m_OutlineObject);
			m_OutlineObject = null;
		}
	}

	private void ApplyOutlineColor()
	{
		if (!(m_OutlineObject == null))
		{
			MeshRenderer component = m_OutlineObject.GetComponent<MeshRenderer>();
			if (s_OutlinePropertyBlock == null)
			{
				s_OutlinePropertyBlock = new MaterialPropertyBlock();
			}
			Color value = (Data?.Blueprint?.HighlightOutlineColor ?? OutlineColor) * 0.7f;
			value.a = 1f;
			s_OutlinePropertyBlock.SetColor("_BaseColor", value);
			s_OutlinePropertyBlock.SetColor("_Color", value);
			component.SetPropertyBlock(s_OutlinePropertyBlock);
		}
	}

	private void UpdateOutlineTransform()
	{
		if (!(m_OutlineObject == null))
		{
			Bounds bounds = Shape.GetBounds();
			float num = Mathf.Max(bounds.size.x, bounds.size.z);
			m_OutlineObject.transform.localPosition = new Vector3(0f, 0.05f, 0f);
			m_OutlineObject.transform.localScale = new Vector3(num, 0.02f, num);
		}
	}

	private static Material GetOrCreateOutlineMaterial()
	{
		if (s_OutlineMaterial != null)
		{
			return s_OutlineMaterial;
		}
		Shader shader = Shader.Find("Owlcat/Unlit");
		if (shader == null)
		{
			return null;
		}
		Texture2D value = CreateRingTexture(512);
		Material material = Resources.Load<Material>("AreaEffectOutline");
		s_OutlineMaterial = ((material != null) ? new Material(material)
		{
			name = "AreaEffectOutline (generated)"
		} : new Material(shader)
		{
			name = "AreaEffectOutline (generated)"
		});
		s_OutlineMaterial.SetTexture("_BaseMap", value);
		s_OutlineMaterial.SetTexture("_MainTex", value);
		Color value2 = OutlineColor * 0.7f;
		value2.a = 1f;
		s_OutlineMaterial.SetColor("_BaseColor", value2);
		s_OutlineMaterial.SetColor("_Color", value2);
		s_OutlineMaterial.SetFloat("_HdrColorScale", 4f);
		s_OutlineMaterial.EnableKeyword("_ALPHATEST_ON");
		s_OutlineMaterial.SetFloat("_Alphatest", 1f);
		s_OutlineMaterial.SetFloat("_Cutoff", 0.5f);
		s_OutlineMaterial.SetFloat("_CullMode", 0f);
		return s_OutlineMaterial;
	}

	private static Texture2D CreateRingTexture(int size)
	{
		Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
		{
			name = "AreaEffectOutlineRing",
			wrapMode = TextureWrapMode.Clamp
		};
		Color[] array = new Color[size * size];
		Vector2 b = new Vector2((float)size / 2f, (float)size / 2f);
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float num = Mathf.Abs(Vector2.Distance(new Vector2((float)j + 0.5f, (float)i + 0.5f), b) / (float)size - 0.48f);
				float a = 1f - Mathf.Clamp01(num / 0.0025f);
				array[i * size + j] = new Color(1f, 1f, 1f, a);
			}
		}
		texture2D.SetPixels(array);
		texture2D.Apply();
		return texture2D;
	}

	protected override void Awake()
	{
		base.Awake();
		m_Shape = GetComponent<IScriptZoneShape>();
	}

	private void LateUpdate()
	{
		if (OnUnit)
		{
			base.ViewTransform.position = m_Target.Point;
		}
		else
		{
			if (m_SpawnedFxObjects.Count <= 0)
			{
				return;
			}
			Vector3 position = base.ViewTransform.position;
			foreach (SpawnedFx spawnedFxObject in m_SpawnedFxObjects)
			{
				if (spawnedFxObject.Instance != null)
				{
					spawnedFxObject.Instance.transform.position = position;
				}
			}
		}
	}

	protected override void OnDestroy()
	{
		RemoveFxs();
		base.OnDestroy();
	}
}
