using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Root;
using Kingmaker.Globalmap.Blueprints;
using Kingmaker.Utility.Attributes;
using UnityEngine;

namespace Kingmaker.SpaceCombat.SpaceCombatBackgroundComposer;

public class BackgroundComposerStandAlone : MonoBehaviour
{
	public Material m_DefaultSkyDomeMaterial;

	[Tooltip("Force use Default Sky Dome Material, ignoring the star system and previous visited area configs.")]
	public bool m_ForceUseDefaultMaterial;

	[Space]
	[Tooltip("Optional shader override for the generated sky dome, preserving the selected system material properties.")]
	public Shader m_SkyDomeShaderOverride;

	public float m_SkyDomeScale = 300f;

	public float m_CommonFadeOverride = 0.3f;

	[Space]
	[Tooltip("Take the sky dome from the space map the ship was last on (Player.PreviousVisitedArea). Falls back to the current star system, then to the default material.")]
	[HideIf("m_ForceUseDefaultMaterial")]
	public bool m_TakeMaterialFromPreviousVisitedArea;

	[HideInInspector]
	public BoxCollider m_FogOverrideCollider;

	[Header("Sky dome visibility area")]
	[Tooltip("Clip the sky dome to this fixed area of the map, independent of camera position and the fog Volume.")]
	public bool m_LimitSkyDomeVisibility;

	[Tooltip("Area center in this object's local space.")]
	public Vector3 m_VisibilityAreaCenter;

	public Vector3 m_VisibilityAreaSize = new Vector3(120f, 100f, 120f);

	[Min(0f)]
	[Tooltip("Fade width inside the boundary, in local units. Zero gives a hard boundary.")]
	public float m_VisibilityBlendDistance = 10f;

	[Tooltip("Extend the mask vertically and use only the area's X/Z footprint.")]
	public bool m_VisibilityIgnoreHeight = true;

	private MeshRenderer m_SkyDomeRenderer;

	private Material m_SkyDomeMaterial;

	private GameObject m_SkyDome;

	public float GetSkyDomeVisibility(Vector3 worldPosition)
	{
		if (!m_LimitSkyDomeVisibility)
		{
			return 1f;
		}
		Vector3 vector = base.transform.InverseTransformPoint(worldPosition) - m_VisibilityAreaCenter;
		Vector3 vector2 = m_VisibilityAreaSize * 0.5f;
		float num = Mathf.Min(Mathf.Abs(vector2.x) - Mathf.Abs(vector.x), Mathf.Abs(vector2.z) - Mathf.Abs(vector.z));
		if (!m_VisibilityIgnoreHeight)
		{
			num = Mathf.Min(num, Mathf.Abs(vector2.y) - Mathf.Abs(vector.y));
		}
		if (num <= 0f)
		{
			return 0f;
		}
		if (m_VisibilityBlendDistance <= 0f)
		{
			return 1f;
		}
		return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num / m_VisibilityBlendDistance));
	}

	private void LateUpdate()
	{
		UpdateSkyDomeVisibility();
	}

	private void UpdateSkyDomeVisibility()
	{
		if (!(m_SkyDomeRenderer == null) && !(m_SkyDomeMaterial == null))
		{
			m_SkyDomeRenderer.enabled = true;
			Matrix4x4 worldToLocalMatrix = base.transform.worldToLocalMatrix;
			m_SkyDomeMaterial.SetVector("_SkyDomeAreaCenter", m_VisibilityAreaCenter);
			m_SkyDomeMaterial.SetVector("_SkyDomeAreaHalfSize", m_VisibilityAreaSize * 0.5f);
			m_SkyDomeMaterial.SetVector("_SkyDomeAreaSettings", new Vector4(m_LimitSkyDomeVisibility ? 1f : 0f, Mathf.Max(0f, m_VisibilityBlendDistance), m_VisibilityIgnoreHeight ? 1f : 0f, 0f));
			m_SkyDomeMaterial.SetVector("_SkyDomeAreaRow0", worldToLocalMatrix.GetRow(0));
			m_SkyDomeMaterial.SetVector("_SkyDomeAreaRow1", worldToLocalMatrix.GetRow(1));
			m_SkyDomeMaterial.SetVector("_SkyDomeAreaRow2", worldToLocalMatrix.GetRow(2));
		}
	}

	private void OnEnable()
	{
		GetSkyDomeMaterial();
		CreateSkyDome(m_SkyDomeScale);
	}

	private void OnDisable()
	{
		Object.Destroy(m_SkyDomeMaterial);
		Object.Destroy(m_SkyDome);
	}

	private void GetSkyDomeMaterial()
	{
		SpaceCombatBackgroundComposerConfigs spaceCombatBackgroundComposerConfigs = (m_ForceUseDefaultMaterial ? null : GetBackgroundComposerConfig());
		if ((bool)spaceCombatBackgroundComposerConfigs)
		{
			m_SkyDomeMaterial = Object.Instantiate(spaceCombatBackgroundComposerConfigs.SkyDomeMaterial.Load());
		}
		else if ((bool)m_DefaultSkyDomeMaterial)
		{
			m_SkyDomeMaterial = Object.Instantiate(m_DefaultSkyDomeMaterial);
		}
		else
		{
			PFLog.TechArt.Error("DefaultSkyDomeMaterial not found");
		}
		if (!(m_SkyDomeMaterial == null))
		{
			if (m_SkyDomeShaderOverride != null)
			{
				m_SkyDomeMaterial.shader = m_SkyDomeShaderOverride;
				m_SkyDomeMaterial.renderQueue = -1;
			}
			m_SkyDomeMaterial.SetFloat("_Common_fade", m_CommonFadeOverride);
		}
	}

	private SpaceCombatBackgroundComposerConfigs GetBackgroundComposerConfig()
	{
		Player player = Game.Instance.Player;
		if (m_TakeMaterialFromPreviousVisitedArea)
		{
			BlueprintArea previousVisitedArea = player.PreviousVisitedArea;
			SpaceCombatBackgroundComposerConfigs spaceCombatBackgroundComposerConfigs = ((previousVisitedArea is BlueprintProcessionalMap blueprintProcessionalMap) ? blueprintProcessionalMap.BackgroundComposerConfig : ((!(previousVisitedArea is BlueprintStarSystemMap blueprintStarSystemMap)) ? null : blueprintStarSystemMap.BackgroundComposerConfig));
			SpaceCombatBackgroundComposerConfigs spaceCombatBackgroundComposerConfigs2 = spaceCombatBackgroundComposerConfigs;
			if ((bool)spaceCombatBackgroundComposerConfigs2)
			{
				return spaceCombatBackgroundComposerConfigs2;
			}
		}
		return player.CurrentStarSystem?.BackgroundComposerConfig;
	}

	public void CreateSkyDome(float skyDomeScale)
	{
		if (BlueprintRoot.Instance.SkyDome != null)
		{
			m_SkyDome = Object.Instantiate(BlueprintRoot.Instance.SkyDome, base.gameObject.transform);
			m_SkyDome.layer = base.gameObject.layer;
			m_SkyDome.transform.localScale = new Vector3(skyDomeScale, skyDomeScale, skyDomeScale);
			if ((bool)m_SkyDome && (bool)m_SkyDomeMaterial)
			{
				m_SkyDomeRenderer = m_SkyDome.GetComponent<MeshRenderer>();
				m_SkyDomeRenderer.sharedMaterial = m_SkyDomeMaterial;
				UpdateSkyDomeVisibility();
			}
			else
			{
				PFLog.TechArt.Error("m_SkyDome or m_SkyDomeMaterial not founded");
			}
		}
		else
		{
			PFLog.TechArt.Error("SkyDome prefab in BlueprintRoot not founded");
		}
	}
}
