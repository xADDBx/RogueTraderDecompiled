using System.Collections.Generic;
using Dreamteck.Splines;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.View;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
[RequireComponent(typeof(SplineComputer))]
[KnowledgeDatabaseID("f0e296f77b79886499ebbc31d4c7aeba")]
public class ProcessionalMapRouteView : EntityViewBase
{
	private const float DefaultFlightSpeed = 3f;

	public ProcessionalMapObject NodeA;

	public ProcessionalMapObject NodeB;

	[Tooltip("World units per second the ship travels along this route.")]
	public float FlightSpeed = 3f;

	[Tooltip("Route stays off the map and cannot be flown until the RevealProcessionalMapRoute action opens it.")]
	public bool HiddenAtStart;

	private SplineComputer _spline;

	private readonly List<GameObject> _corridors = new List<GameObject>();

	private bool _hasVisibilityState;

	private bool _wasVisible;

	public override bool CreatesDataOnLoad => true;

	public new ProcessionalMapRouteEntity Data => (ProcessionalMapRouteEntity)base.Data;

	public SplineComputer Spline
	{
		get
		{
			if (!(_spline != null))
			{
				return _spline = GetComponent<SplineComputer>();
			}
			return _spline;
		}
	}

	public bool IsValid
	{
		get
		{
			if (NodeA != null && NodeB != null)
			{
				return NodeA != NodeB;
			}
			return false;
		}
	}

	public override Entity CreateEntityData(bool load)
	{
		return Entity.Initialize(new ProcessionalMapRouteEntity(this));
	}

	protected override void Awake()
	{
		base.Awake();
		if (Application.isPlaying)
		{
			ClaimCorridors();
		}
	}

	protected override void OnDidAttachToData()
	{
		base.OnDidAttachToData();
		SetCorridorsActive(Data.IsCorridorRevealed);
		RefreshLineStyle();
		RefreshVisibility();
	}

	public void RefreshVisibility()
	{
		if (Data != null)
		{
			bool flag = !Data.IsLocked && EndpointOnMap(NodeA) && EndpointOnMap(NodeB) && (EndpointVisited(NodeA) || EndpointVisited(NodeB));
			bool flag2 = !_hasVisibilityState || LoadingProcess.Instance.IsLoadingInProcess;
			bool num = flag && (flag2 || !_wasVisible);
			_hasVisibilityState = true;
			_wasVisible = flag;
			SetVisible(flag, force: true);
			if (num)
			{
				PlayDrawIfDue(flag2);
			}
			if (flag && !Data.IsCorridorRevealed)
			{
				Data.IsCorridorRevealed = true;
				SetCorridorsActive(active: true);
			}
		}
	}

	private void PlayDrawIfDue(bool isFirstState)
	{
		ProcessionalMapRouteLine component = GetComponent<ProcessionalMapRouteLine>();
		if (!(component == null) && IsValid && Game.HasInstance && Game.Instance.Player != null)
		{
			ProcessionalMapState processionalMapState = Game.Instance.Player.ProcessionalMapState;
			if (processionalMapState != null && processionalMapState.TryTakePendingRouteDraw(NodeA.Blueprint, NodeB.Blueprint, out var fromB))
			{
				component.PlayDraw(fromB);
			}
			else if (!isFirstState)
			{
				ProcessionalMapObject processionalMapObject = Game.Instance.ProcessionalMapController.CurrentMapObject?.View;
				bool fromEnd = processionalMapObject == NodeB || (processionalMapObject != NodeA && EndpointVisited(NodeB) && !EndpointVisited(NodeA));
				component.PlayDraw(fromEnd);
			}
		}
	}

	public void ResetCorridor()
	{
		if (Data != null)
		{
			Data.IsCorridorRevealed = false;
			Data.IsTraversed = false;
			SetCorridorsActive(active: false);
			RefreshLineStyle();
		}
	}

	public void MarkTraversed()
	{
		if (Data != null && !Data.IsTraversed)
		{
			Data.IsTraversed = true;
			RefreshLineStyle();
		}
	}

	public void SetFlightProgress(double percent, bool reverse)
	{
		ProcessionalMapRouteLine component = GetComponent<ProcessionalMapRouteLine>();
		if (component != null && Data != null && !Data.IsTraversed)
		{
			component.SetFlightProgress(percent, reverse);
		}
	}

	public void RefreshLineStyle()
	{
		ProcessionalMapRouteLine component = GetComponent<ProcessionalMapRouteLine>();
		if (component != null && Data != null)
		{
			component.SetTraversed(Data.IsTraversed);
		}
	}

	private void ClaimCorridors()
	{
		_corridors.Clear();
		if (IsValid)
		{
			ClaimCorridorsFrom(NodeA);
			ClaimCorridorsFrom(NodeB);
		}
	}

	private void ClaimCorridorsFrom(ProcessionalMapObject endpoint)
	{
		foreach (GameObject revealRegion in endpoint.RevealRegions)
		{
			ProcessionalMapRevealRegion processionalMapRevealRegion = ((revealRegion != null) ? revealRegion.GetComponent<ProcessionalMapRevealRegion>() : null);
			if (processionalMapRevealRegion != null && processionalMapRevealRegion.Route == null && processionalMapRevealRegion.IsCorridorOf(NodeA, NodeB))
			{
				processionalMapRevealRegion.Route = this;
				_corridors.Add(revealRegion);
			}
		}
	}

	private void SetCorridorsActive(bool active)
	{
		foreach (GameObject corridor in _corridors)
		{
			if (corridor != null && corridor.activeSelf != active)
			{
				corridor.SetActive(active);
			}
		}
	}

	private static bool EndpointOnMap(ProcessionalMapObject mapObject)
	{
		if (!(mapObject == null) && mapObject.Data != null)
		{
			return mapObject.Data.IsVisibleOnMap;
		}
		return true;
	}

	private static bool EndpointVisited(ProcessionalMapObject mapObject)
	{
		if (mapObject != null && mapObject.Data != null)
		{
			return mapObject.Data.IsVisited;
		}
		return false;
	}

	public bool Connects(ProcessionalMapObject mapObject)
	{
		if (mapObject != null)
		{
			if (!(mapObject == NodeA))
			{
				return mapObject == NodeB;
			}
			return true;
		}
		return false;
	}

	public ProcessionalMapObject Other(ProcessionalMapObject from)
	{
		if (!(from == NodeA))
		{
			if (!(from == NodeB))
			{
				return null;
			}
			return NodeA;
		}
		return NodeB;
	}

	public bool IsReverseFrom(ProcessionalMapObject from)
	{
		return from == NodeB;
	}

	[ContextMenu("Update View")]
	public void UpdateView()
	{
		SnapEndsToMapObjects();
		RebuildLine();
	}

	public void RebuildLine()
	{
		ProcessionalMapRouteLine component = GetComponent<ProcessionalMapRouteLine>();
		if (component != null)
		{
			component.Rebuild();
		}
	}

	[ContextMenu("Reset Spline To Straight Line")]
	public void RebuildSpline()
	{
		if (!IsValid)
		{
			Debug.LogWarning("[ProcessionalMapRouteView] " + base.name + ": NodeA/NodeB are not set up.", this);
			return;
		}
		Spline.SetPoints(new SplinePoint[2]
		{
			new SplinePoint(NodeA.Position),
			new SplinePoint(NodeB.Position)
		});
		Spline.RebuildImmediate(calculateSamples: true, forceUpdateAll: true);
	}

	[ContextMenu("Snap Ends To Map Objects")]
	public void SnapEndsToMapObjects()
	{
		if (IsValid)
		{
			SplinePoint[] points = Spline.GetPoints();
			if (points == null || points.Length < 2)
			{
				RebuildSpline();
				return;
			}
			points[0].position = NodeA.Position;
			points[^1].position = NodeB.Position;
			Spline.SetPoints(points);
			Spline.RebuildImmediate(calculateSamples: true, forceUpdateAll: true);
		}
	}
}
