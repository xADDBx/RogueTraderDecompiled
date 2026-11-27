using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kingmaker.UI.TMPExtention;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_Text))]
public class TextMeshProHalo : MonoBehaviour
{
	[Tooltip("How many shifted copies make the halo. More copies — a rounder halo and a higher cost.")]
	[SerializeField]
	[Range(1f, 16f)]
	private int m_Copies = 4;

	[Tooltip("How far the copies are shifted, in the text's local units.")]
	[SerializeField]
	[Min(0f)]
	private float m_Radius = 0.02f;

	[SerializeField]
	private Color m_Color = new Color(0.9f, 0.9f, 0.87f, 0.35f);

	[Tooltip("Underlay dilate of the copies, -1..1: how far each copy itself spreads.")]
	[SerializeField]
	[Range(-1f, 1f)]
	private float m_Dilate = 0.5f;

	[Tooltip("Underlay softness of the copies, 0..1.")]
	[SerializeField]
	[Range(0f, 1f)]
	private float m_Softness = 1f;

	private static readonly int FaceColorId = Shader.PropertyToID("_FaceColor");

	private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

	private static readonly int UnderlayColorId = Shader.PropertyToID("_UnderlayColor");

	private static readonly int UnderlayDilateId = Shader.PropertyToID("_UnderlayDilate");

	private static readonly int UnderlaySoftnessId = Shader.PropertyToID("_UnderlaySoftness");

	private static readonly int UnderlayOffsetXId = Shader.PropertyToID("_UnderlayOffsetX");

	private static readonly int UnderlayOffsetYId = Shader.PropertyToID("_UnderlayOffsetY");

	private TMP_Text _text;

	private Renderer _textRenderer;

	private readonly List<Renderer> _copies = new List<Renderer>();

	private readonly List<MeshFilter> _sources = new List<MeshFilter>();

	private readonly List<Mesh> _builtMeshes = new List<Mesh>();

	private readonly Dictionary<Material, Material> _materials = new Dictionary<Material, Material>();

	private readonly List<TMP_SubMesh> _subMeshBuffer = new List<TMP_SubMesh>();

	private bool _dirty = true;

	private bool _textChanged = true;

	private bool _appliedVisible;

	private int _appliedSortingLayer;

	private int _appliedSortingOrder;

	private bool _stateApplied;

	private void OnEnable()
	{
		_text = GetComponent<TMP_Text>();
		_textRenderer = _text.GetComponent<Renderer>();
		_dirty = true;
		TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
	}

	private void OnDisable()
	{
		TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
		Clear();
	}

	private void OnValidate()
	{
		_dirty = true;
	}

	private void OnTextChanged(UnityEngine.Object changed)
	{
		if (changed == _text)
		{
			_textChanged = true;
		}
	}

	private void LateUpdate()
	{
		if (_text == null || _textRenderer == null)
		{
			return;
		}
		if (_dirty || (_textChanged && SourcesChanged()))
		{
			Rebuild();
		}
		_textChanged = false;
		bool flag = _textRenderer.enabled && _text.gameObject.activeInHierarchy;
		int sortingLayerID = _textRenderer.sortingLayerID;
		int sortingOrder = _textRenderer.sortingOrder;
		if (_stateApplied && flag == _appliedVisible && sortingLayerID == _appliedSortingLayer && sortingOrder == _appliedSortingOrder)
		{
			return;
		}
		for (int i = 0; i < _copies.Count; i++)
		{
			Renderer renderer = _copies[i];
			if (renderer == null)
			{
				_dirty = true;
				continue;
			}
			renderer.enabled = flag;
			renderer.sortingLayerID = sortingLayerID;
			renderer.sortingOrder = sortingOrder;
		}
		_stateApplied = true;
		_appliedVisible = flag;
		_appliedSortingLayer = sortingLayerID;
		_appliedSortingOrder = sortingOrder;
	}

	private bool SourcesChanged()
	{
		CollectSources();
		if (_sources.Count != _builtMeshes.Count)
		{
			return true;
		}
		for (int i = 0; i < _sources.Count; i++)
		{
			if (_sources[i].sharedMesh != _builtMeshes[i])
			{
				return true;
			}
		}
		return false;
	}

	private void CollectSources()
	{
		_sources.Clear();
		MeshFilter component = _text.GetComponent<MeshFilter>();
		if (component != null)
		{
			_sources.Add(component);
		}
		_text.GetComponentsInChildren(includeInactive: true, _subMeshBuffer);
		foreach (TMP_SubMesh item in _subMeshBuffer)
		{
			MeshFilter component2 = item.GetComponent<MeshFilter>();
			if (component2 != null)
			{
				_sources.Add(component2);
			}
		}
	}

	private void Rebuild()
	{
		Clear();
		CollectSources();
		_dirty = false;
		foreach (MeshFilter source in _sources)
		{
			_builtMeshes.Add(source.sharedMesh);
			Renderer component = source.GetComponent<Renderer>();
			Material material = ((component != null) ? GetHaloMaterial(component.sharedMaterial) : null);
			if (!(source.sharedMesh == null) && !(material == null))
			{
				for (int i = 0; i < m_Copies; i++)
				{
					float f = (float)i * MathF.PI * 2f / (float)m_Copies;
					GameObject obj = new GameObject("Halo");
					obj.hideFlags = HideFlags.HideAndDontSave;
					obj.layer = source.gameObject.layer;
					obj.transform.SetParent(source.transform, worldPositionStays: false);
					obj.transform.localPosition = new Vector3(Mathf.Cos(f), Mathf.Sin(f), 0f) * m_Radius;
					obj.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
					MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
					meshRenderer.sharedMaterial = material;
					meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
					meshRenderer.receiveShadows = false;
					_copies.Add(meshRenderer);
				}
			}
		}
	}

	private Material GetHaloMaterial(Material source)
	{
		if (source == null)
		{
			return null;
		}
		if (_materials.TryGetValue(source, out var value) && value != null)
		{
			return value;
		}
		Material material = new Material(source)
		{
			name = source.name + " (Halo)",
			hideFlags = HideFlags.HideAndDontSave,
			renderQueue = source.renderQueue - 1
		};
		material.SetColor(FaceColorId, Color.clear);
		material.SetFloat(OutlineWidthId, 0f);
		material.DisableKeyword("GLOW_ON");
		material.EnableKeyword("UNDERLAY_ON");
		material.SetColor(UnderlayColorId, m_Color);
		material.SetFloat(UnderlayDilateId, m_Dilate);
		material.SetFloat(UnderlaySoftnessId, m_Softness);
		material.SetFloat(UnderlayOffsetXId, 0f);
		material.SetFloat(UnderlayOffsetYId, 0f);
		ShaderUtilities.GetPadding(material, enableExtraPadding: false, isBold: false);
		_materials[source] = material;
		return material;
	}

	private void Clear()
	{
		foreach (Renderer copy in _copies)
		{
			if (copy != null)
			{
				DestroyObject(copy.gameObject);
			}
		}
		foreach (Material value in _materials.Values)
		{
			if (value != null)
			{
				DestroyObject(value);
			}
		}
		_copies.Clear();
		_materials.Clear();
		_builtMeshes.Clear();
		_stateApplied = false;
	}

	private new static void DestroyObject(UnityEngine.Object obj)
	{
		if (Application.isPlaying)
		{
			UnityEngine.Object.Destroy(obj);
		}
		else
		{
			UnityEngine.Object.DestroyImmediate(obj);
		}
	}
}
