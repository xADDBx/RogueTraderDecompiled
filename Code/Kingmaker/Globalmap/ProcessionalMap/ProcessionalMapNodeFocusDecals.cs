using System.Collections.Generic;
using Kingmaker.Globalmap.View;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
public class ProcessionalMapNodeFocusDecals : MonoBehaviour
{
	[Tooltip("Shown while the gamepad navigation focus sits on the map object. Gamepad only.")]
	[SerializeField]
	private SystemPlanetDecalConsoleFocusController m_FocusDecalPrefab;

	[Tooltip("World-space shift of the decal from the map object it belongs to. The decal is centred on the map object — the default only lifts it off the map plane to keep it from fighting the ground.")]
	[SerializeField]
	private Vector3 m_DecalOffset = new Vector3(0f, 0.05f, 0f);

	private readonly List<ProcessionalMapObject> _owners = new List<ProcessionalMapObject>();

	private bool _decalsSpawned;

	private void Start()
	{
		if (m_FocusDecalPrefab == null)
		{
			Debug.LogWarning("[ProcessionalMapNodeFocusDecals] " + base.name + ": focus decal prefab is not set up.", this);
			return;
		}
		ProcessionalMapObject[] componentsInChildren = GetComponentsInChildren<ProcessionalMapObject>(includeInactive: true);
		foreach (ProcessionalMapObject item in componentsInChildren)
		{
			if (!_owners.Contains(item))
			{
				_owners.Add(item);
			}
		}
		TrySpawnDecals();
	}

	private void Update()
	{
		TrySpawnDecals();
	}

	private void OnDestroy()
	{
		foreach (ProcessionalMapObject owner in _owners)
		{
			if (owner != null)
			{
				owner.FocusDecal = null;
			}
		}
		_owners.Clear();
	}

	private void TrySpawnDecals()
	{
		if (_decalsSpawned || m_FocusDecalPrefab == null || !Game.HasInstance || !Game.Instance.IsControllerGamepad)
		{
			return;
		}
		_decalsSpawned = true;
		foreach (ProcessionalMapObject owner in _owners)
		{
			if (!(owner == null) && !(owner.FocusDecal != null))
			{
				SystemPlanetDecalConsoleFocusController systemPlanetDecalConsoleFocusController = Object.Instantiate(m_FocusDecalPrefab, base.transform);
				systemPlanetDecalConsoleFocusController.transform.position = owner.Position + m_DecalOffset;
				systemPlanetDecalConsoleFocusController.SetFocusState(state: false);
				owner.FocusDecal = systemPlanetDecalConsoleFocusController;
			}
		}
	}
}
