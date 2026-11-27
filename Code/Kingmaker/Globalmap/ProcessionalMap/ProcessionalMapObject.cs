using System;
using System.Collections;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.View;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UI.Common;
using Kingmaker.UI.Common.Animations;
using Kingmaker.UI.Sound;
using Kingmaker.View.Mechanics;
using Owlcat.QA.Validation;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
[KnowledgeDatabaseID("0d125b19eeec22141b6eb647650fc403")]
public class ProcessionalMapObject : MechanicEntityView, IDetectHover
{
	private const float GizmoRadius = 0.4f;

	private const float RevealArrowHeadSize = 0.25f;

	private const float RevealArrowShorten = 0.75f;

	[SerializeField]
	[ValidateNotNull]
	private BlueprintProcessionalMapObjectReference m_Blueprint;

	[Tooltip("Map object stays invisible until another map object reveals it.")]
	public bool HiddenAtStart;

	[Tooltip("Arriving at this map object reveals these map objects.")]
	public List<ProcessionalMapObject> RevealsNodes = new List<ProcessionalMapObject>();

	[Tooltip("GameObjects activated when this map object is revealed. Placeholder for fog-of-war reveal regions.")]
	public List<GameObject> RevealRegions = new List<GameObject>();

	private Renderer[] _renderers;

	private Collider[] _colliders;

	[NonSerialized]
	public readonly List<ProcessionalMapObject> RevealedBy = new List<ProcessionalMapObject>();

	[NonSerialized]
	public ProcessionalMapNameLabel NameLabel;

	[NonSerialized]
	public ProcessionalMapQuestMark QuestMark;

	[NonSerialized]
	public ProcessionalMapObjectVisual Visual;

	[NonSerialized]
	public SystemPlanetDecalConsoleFocusController FocusDecal;

	[NonSerialized]
	public FadeAnimator Highlight;

	private bool _isHoverHighlighted;

	private bool _isConsoleFocused;

	private bool _isHighlightShown;

	private Coroutine _appearSound;

	public override bool CreatesDataOnLoad => true;

	public BlueprintProcessionalMapObject Blueprint => m_Blueprint?.Get();

	public new ProcessionalMapObjectEntity Data => (ProcessionalMapObjectEntity)base.Data;

	public Vector3 Position => base.transform.position;

	public bool IsRevealed => Data?.IsRevealed ?? false;

	public bool IsVisited => Data?.IsVisited ?? false;

	public bool IsVisibleOnMap => Data?.IsVisibleOnMap ?? false;

	public override Entity CreateEntityData(bool load)
	{
		return Entity.Initialize(new ProcessionalMapObjectEntity(this));
	}

	protected override void OnDidAttachToData()
	{
		base.OnDidAttachToData();
		ApplyVisibility(Data.IsVisibleOnMap);
		SetRevealRegionsActive(Data.IsRevealed, Data.IsVisited);
		RefreshNameLabel();
		RefreshConnectedRoutes();
	}

	public void HandleHoverChange(bool isHover)
	{
		ProcessionalMapObjectEntity mapObject = Data;
		if (mapObject != null)
		{
			EventBus.RaiseEvent(delegate(IProcessionalMapNodeHoverUIHandler h)
			{
				h.HandleProcessionalMapNodeHoverChanged(mapObject, isHover);
			});
		}
	}

	public void RefreshConnectedRoutes(bool resetCorridors = false)
	{
		ProcessionalMapRouteView[] array = UnityEngine.Object.FindObjectsByType<ProcessionalMapRouteView>(FindObjectsSortMode.None);
		foreach (ProcessionalMapRouteView processionalMapRouteView in array)
		{
			if (processionalMapRouteView.Connects(this))
			{
				if (resetCorridors)
				{
					processionalMapRouteView.ResetCorridor();
				}
				processionalMapRouteView.RefreshVisibility();
			}
		}
	}

	public void ApplyVisibility(bool visible)
	{
		if (_renderers == null)
		{
			_renderers = GetComponentsInChildren<Renderer>(includeInactive: true);
		}
		if (_colliders == null)
		{
			_colliders = GetComponentsInChildren<Collider>(includeInactive: true);
		}
		Renderer[] renderers = _renderers;
		foreach (Renderer renderer in renderers)
		{
			if (renderer != null)
			{
				renderer.enabled = visible;
			}
		}
		Collider[] colliders = _colliders;
		foreach (Collider collider in colliders)
		{
			if (collider != null)
			{
				collider.enabled = visible;
			}
		}
		RefreshNameLabel();
		RefreshQuestMark();
		RefreshVisual();
		RefreshHighlight();
	}

	public void PlayAppearSound()
	{
		if (_appearSound != null)
		{
			StopCoroutine(_appearSound);
			_appearSound = null;
		}
		if (base.isActiveAndEnabled)
		{
			_appearSound = StartCoroutine(PlayAppearSoundWithLook());
		}
		else
		{
			UISounds.Instance.Sounds.ProcessionalMap.NodeAppear.Play(base.gameObject);
		}
	}

	private IEnumerator PlayAppearSoundWithLook()
	{
		while (Visual != null && Visual.SecondsUntilAppear > 0f)
		{
			yield return null;
		}
		_appearSound = null;
		if (IsVisibleOnMap)
		{
			UISounds.Instance.Sounds.ProcessionalMap.NodeAppear.Play(base.gameObject);
		}
	}

	public void RefreshVisual()
	{
		ProcessionalMapObjectVisual processionalMapObjectVisual = ObjectExtensions.Or(Visual, null);
		if (!(processionalMapObjectVisual == null))
		{
			processionalMapObjectVisual.SetHighlighted(_isHighlightShown);
			processionalMapObjectVisual.Refresh();
		}
	}

	public void RefreshNameLabel()
	{
		if (!(NameLabel == null))
		{
			string text = Data?.AuthoredName;
			NameLabel.SetText(text);
			NameLabel.SetVisibility(!string.IsNullOrEmpty(text) && IsVisibleOnMap);
		}
	}

	public void RefreshQuestMark()
	{
		if (!(QuestMark == null))
		{
			ProcessionalMapObjectEntity data = Data;
			bool visibility = data != null && data.IsVisibleOnMap && UIUtilitySpaceQuests.GetQuestsForProcessionalMapObject(data).Count > 0;
			QuestMark.SetVisibility(visibility);
		}
	}

	public void SetConsoleFocusState(bool state)
	{
		SystemPlanetDecalConsoleFocusController systemPlanetDecalConsoleFocusController = ObjectExtensions.Or(FocusDecal, null);
		systemPlanetDecalConsoleFocusController?.SetFocusState(state);
		if (state && !_isConsoleFocused && systemPlanetDecalConsoleFocusController == null)
		{
			UISounds.Instance.Sounds.Buttons.ButtonHover.Play();
		}
		_isConsoleFocused = state;
		RefreshHighlight();
	}

	public void SetHoverHighlight(bool state)
	{
		_isHoverHighlighted = state;
		RefreshHighlight();
	}

	public void RefreshHighlight()
	{
		FadeAnimator fadeAnimator = ObjectExtensions.Or(Highlight, null);
		if (fadeAnimator == null)
		{
			return;
		}
		bool flag = (_isHoverHighlighted || _isConsoleFocused) && IsVisibleOnMap;
		if (flag != _isHighlightShown)
		{
			_isHighlightShown = flag;
			fadeAnimator.PlayAnimation(flag);
			ObjectExtensions.Or(Visual, null)?.SetHighlighted(flag);
			if (flag && _isHoverHighlighted && !_isConsoleFocused)
			{
				UISounds.Instance.Sounds.ProcessionalMap.NodeHover.Play();
			}
		}
	}

	public void SetRevealRegionsActive(bool revealed, bool visited)
	{
		foreach (GameObject revealRegion in RevealRegions)
		{
			if (revealRegion != null && !IsRouteCorridor(revealRegion))
			{
				revealRegion.SetActive(OpensOnReveal(revealRegion) ? revealed : visited);
			}
		}
	}

	public void ActivateRevealRegions(bool revealed, bool visited)
	{
		foreach (GameObject revealRegion in RevealRegions)
		{
			if (revealRegion != null && !IsRouteCorridor(revealRegion) && (OpensOnReveal(revealRegion) ? revealed : visited))
			{
				revealRegion.SetActive(value: true);
			}
		}
	}

	private static bool OpensOnReveal(GameObject region)
	{
		ProcessionalMapRevealRegion component = region.GetComponent<ProcessionalMapRevealRegion>();
		if (component != null)
		{
			return component.RevealOnReveal;
		}
		return false;
	}

	private static bool IsRouteCorridor(GameObject region)
	{
		ProcessionalMapRevealRegion component = region.GetComponent<ProcessionalMapRevealRegion>();
		if (component != null)
		{
			return component.Route != null;
		}
		return false;
	}
}
