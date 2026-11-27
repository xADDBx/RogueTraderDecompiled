using System.Collections.Generic;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.Common.Animations;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
public class ProcessionalMapNodeHighlights : MonoBehaviour, IProcessionalMapNodeHoverUIHandler, ISubscriber
{
	[Tooltip("Shown on a map object while the cursor is over it and the ship can travel there, and on the map object under the gamepad navigation focus.")]
	[SerializeField]
	private FadeAnimator m_HighlightPrefab;

	[Tooltip("World-space shift of the highlight from the map object it belongs to. The highlight is centred on the map object — the default only lifts it off the map plane to keep it from fighting the ground.")]
	[SerializeField]
	private Vector3 m_HighlightOffset = new Vector3(0f, 0.05f, 0f);

	private readonly List<ProcessionalMapObject> _owners = new List<ProcessionalMapObject>();

	private ProcessionalMapObject _hovered;

	private void Start()
	{
		if (m_HighlightPrefab == null)
		{
			Debug.LogWarning("[ProcessionalMapNodeHighlights] " + base.name + ": highlight prefab is not set up.", this);
			return;
		}
		ProcessionalMapObject[] componentsInChildren = GetComponentsInChildren<ProcessionalMapObject>(includeInactive: true);
		foreach (ProcessionalMapObject processionalMapObject in componentsInChildren)
		{
			if (!(processionalMapObject.Highlight != null))
			{
				FadeAnimator fadeAnimator = Object.Instantiate(m_HighlightPrefab, base.transform);
				fadeAnimator.transform.position = processionalMapObject.Position + m_HighlightOffset;
				fadeAnimator.gameObject.SetActive(value: false);
				processionalMapObject.Highlight = fadeAnimator;
				_owners.Add(processionalMapObject);
				processionalMapObject.RefreshHighlight();
			}
		}
		EventBus.Subscribe(this);
	}

	private void LateUpdate()
	{
		if (!(_hovered == null))
		{
			_hovered.SetHoverHighlight(CanHighlight(_hovered));
		}
	}

	private void OnDestroy()
	{
		EventBus.Unsubscribe(this);
		foreach (ProcessionalMapObject owner in _owners)
		{
			if (owner != null)
			{
				owner.Highlight = null;
			}
		}
		_owners.Clear();
		_hovered = null;
	}

	public void HandleProcessionalMapNodeHoverChanged(ProcessionalMapObjectEntity node, bool isHover)
	{
		ProcessionalMapObject processionalMapObject = node?.View;
		if (!isHover)
		{
			if (_hovered != null && _hovered == processionalMapObject)
			{
				_hovered.SetHoverHighlight(state: false);
				_hovered = null;
			}
			return;
		}
		if (_hovered != null && _hovered != processionalMapObject)
		{
			_hovered.SetHoverHighlight(state: false);
		}
		_hovered = processionalMapObject;
		_hovered.Or(null)?.SetHoverHighlight(CanHighlight(_hovered));
	}

	private static bool CanHighlight(ProcessionalMapObject mapObject)
	{
		if (mapObject == null || !Game.HasInstance || !Game.Instance.IsControllerMouse || Game.Instance.CurrentMode != GameModeType.ProcessionalMap)
		{
			return false;
		}
		return Game.Instance.ProcessionalMapController.CanTravelTo(mapObject.Data);
	}
}
