using System.Collections.Generic;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Globalmap.Interaction;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
public class ProcessionalMapObjectVisuals : MonoBehaviour, IProcessionalMapScanHandler, ISubscriber<ProcessionalMapObjectEntity>, ISubscriber, IExplorationHandler, IProcessionalMapNodeVisibilityHandler, IProcessionalMapCurrentNodeHandler
{
	[SerializeField]
	private ProcessionalMapObjectVisual m_VisualPrefab;

	[Tooltip("World-space shift of the visual from the map object it belongs to. Lifts it off the map plane.")]
	[SerializeField]
	private Vector3 m_VisualOffset = new Vector3(0f, 0.03f, 0f);

	[Tooltip("Drop the placeholder mesh the map objects carry in the scene.")]
	[SerializeField]
	private bool m_HidePlaceholderMesh = true;

	private readonly List<ProcessionalMapObject> _owners = new List<ProcessionalMapObject>();

	private bool _isDirty;

	private void Start()
	{
		if (m_VisualPrefab == null)
		{
			Debug.LogWarning("[ProcessionalMapObjectVisuals] " + base.name + ": visual prefab is not set up.", this);
			return;
		}
		ProcessionalMapObject[] componentsInChildren = GetComponentsInChildren<ProcessionalMapObject>(includeInactive: true);
		foreach (ProcessionalMapObject processionalMapObject in componentsInChildren)
		{
			if (!(processionalMapObject.Visual != null))
			{
				ProcessionalMapObjectVisual processionalMapObjectVisual = Object.Instantiate(m_VisualPrefab, base.transform);
				processionalMapObjectVisual.transform.position = processionalMapObject.Position + m_VisualOffset;
				processionalMapObjectVisual.Initialize(processionalMapObject);
				processionalMapObject.Visual = processionalMapObjectVisual;
				_owners.Add(processionalMapObject);
				if (m_HidePlaceholderMesh && processionalMapObject.TryGetComponent<MeshFilter>(out var component))
				{
					component.sharedMesh = null;
				}
				processionalMapObject.RefreshVisual();
			}
		}
		EventBus.Subscribe(this);
	}

	private void LateUpdate()
	{
		if (!_isDirty)
		{
			return;
		}
		_isDirty = false;
		foreach (ProcessionalMapObject owner in _owners)
		{
			if (owner != null)
			{
				owner.RefreshVisual();
			}
		}
	}

	private void OnDestroy()
	{
		EventBus.Unsubscribe(this);
		foreach (ProcessionalMapObject owner in _owners)
		{
			if (owner != null)
			{
				owner.Visual = null;
			}
		}
		_owners.Clear();
	}

	public void HandleProcessionalMapObjectScanned()
	{
		_isDirty = true;
	}

	public void HandlePointOfInterestInteracted(BasePointOfInterest pointOfInterest)
	{
		_isDirty = true;
	}

	public void HandleProcessionalMapNodeVisibilityChanged()
	{
		_isDirty = true;
	}

	public void HandleProcessionalMapCurrentNodeChanged()
	{
		_isDirty = true;
	}
}
