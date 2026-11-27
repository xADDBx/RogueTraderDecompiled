using System.Collections.Generic;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
public class ProcessionalMapNameLabels : MonoBehaviour
{
	[SerializeField]
	private ProcessionalMapNameLabel m_LabelPrefab;

	[Tooltip("World-space shift of the label from the map object it belongs to. The label is centred on the map object — its text arcs around it — so the default only lifts it off the map plane to keep it from fighting the ground.")]
	[SerializeField]
	private Vector3 m_LabelOffset = new Vector3(0f, 0.05f, 0f);

	private readonly List<ProcessionalMapObject> _owners = new List<ProcessionalMapObject>();

	private void Start()
	{
		if (m_LabelPrefab == null)
		{
			Debug.LogWarning("[ProcessionalMapNameLabels] " + base.name + ": label prefab is not set up.", this);
			return;
		}
		ProcessionalMapObject[] componentsInChildren = GetComponentsInChildren<ProcessionalMapObject>(includeInactive: true);
		foreach (ProcessionalMapObject processionalMapObject in componentsInChildren)
		{
			if (!(processionalMapObject.NameLabel != null))
			{
				ProcessionalMapNameLabel processionalMapNameLabel = Object.Instantiate(m_LabelPrefab, base.transform);
				processionalMapNameLabel.transform.position = processionalMapObject.Position + m_LabelOffset;
				processionalMapNameLabel.Initialize(processionalMapObject);
				processionalMapObject.NameLabel = processionalMapNameLabel;
				_owners.Add(processionalMapObject);
				processionalMapObject.RefreshNameLabel();
			}
		}
	}

	private void OnDestroy()
	{
		foreach (ProcessionalMapObject owner in _owners)
		{
			if (owner != null)
			{
				owner.NameLabel = null;
			}
		}
		_owners.Clear();
	}
}
