using System;
using System.Collections.Generic;
using Dreamteck.Splines;
using Kingmaker.View;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
[RequireComponent(typeof(SplineComputer))]
public class ProcessionalMapRevealRegion : MonoBehaviour
{
	private const float DefaultPixelsPerUnit = 10f;

	private const float DefaultFeatherUnits = 1f;

	private const float DefaultEdgeNoiseStrength = 0.35f;

	private const float DefaultEdgeNoiseScale = 1.5f;

	private const float GizmoHeight = 0.05f;

	[Tooltip("Map object that reveals this region on arrival. Baking wires it into that map object's RevealRegions. Leave empty to wire it by hand instead.")]
	public ProcessionalMapObject Node;

	[Tooltip("Further map objects that also reveal this region. A route corridor belongs to both of its endpoints: standing at either end, the player should see the path out.")]
	public List<ProcessionalMapObject> ExtraNodes = new List<ProcessionalMapObject>();

	[Tooltip("Reveal everything OUTSIDE the outline instead of inside. Use it for the table the map lies on: the outline traces the map's footprint and everything around it stays visible. The mask then spans the whole fog area, not just the outline's bounds.")]
	public bool Invert;

	[Tooltip("Open from the start and never close — no node has to reveal it. That is what the table wants.")]
	public bool AlwaysRevealed;

	[Tooltip("Open as soon as the owner is REVEALED (found), not only when the ship arrives. Use it for the small patch under the node marker, so a found-but-unvisited node is not sitting in fog. A normal region opens on arrival (Visit).")]
	public bool RevealOnReveal;

	[Tooltip("Radius of the circle around Node, in world units. Used while Custom Shape is off. Only a region of a single map object can be a circle — not a corridor, the table or an always-on region. 0 on a region drawn before this field existed: the editor tools take it from the outline on first use.")]
	public float Radius;

	[Tooltip("Off: the outline is generated on every bake — a circle of Radius around Node, or for a route corridor a band of Width along the route — so it follows the map objects and the route when they are moved. On: the spline outline is shaped by hand with the point handles.")]
	public bool CustomShape;

	[Tooltip("Width of a route corridor, in world units; its length is the route itself. Used while Custom Shape is off. 0 on a corridor made before this field existed: the editor tools take it from the outline on first use.")]
	public float Width;

	[Tooltip("For a route corridor while Custom Shape is off: a straight rectangle of Width from one map object to the other, ignoring the route's bends. Off: the band follows the route.")]
	public bool Box;

	[HideInInspector]
	public Vector3 NodeAnchor;

	[Tooltip("Mask resolution per world unit. 10 matches the global fog TextureDensity.")]
	public float PixelsPerUnit = 10f;

	[Tooltip("Soft edge width in world units. 0 gives a hard edge.")]
	public float FeatherUnits = 1f;

	[Tooltip("Breaks the soft edge up with noise so the advancing front reads as drawing rather than as a gradient. 0 keeps the plain feather. Only the transition band is disturbed — a solid interior stays solid and the outside stays empty, so no holes and no specks.")]
	[Range(0f, 1f)]
	public float EdgeNoiseStrength = 0.35f;

	[Tooltip("Noise cells per world unit. Low is a few big tears in the edge, high is fine fraying. The mask is only about 10 px per unit, so above ~4 the pattern stops resolving.")]
	public float EdgeNoiseScale = 1.5f;

	[Tooltip("Filled in by the baker — the revealer it configured on this object.")]
	public FogOfWarRevealerSettings Revealer;

	[NonSerialized]
	public ProcessionalMapRouteView Route;

	private SplineComputer _spline;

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

	public bool IsRevealed
	{
		get
		{
			if (Revealer != null)
			{
				return Revealer.gameObject.activeInHierarchy;
			}
			return false;
		}
	}

	public bool SupportsCircle
	{
		get
		{
			if (AlwaysRevealed || Invert || Node == null)
			{
				return false;
			}
			if (ExtraNodes != null)
			{
				foreach (ProcessionalMapObject extraNode in ExtraNodes)
				{
					if (extraNode != null)
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	public bool IsCircle
	{
		get
		{
			if (SupportsCircle)
			{
				return !CustomShape;
			}
			return false;
		}
	}

	public static event Action<ProcessionalMapRevealRegion> Activated;

	private void OnEnable()
	{
		ProcessionalMapRevealRegion.Activated?.Invoke(this);
	}

	public IEnumerable<ProcessionalMapObject> OwnerNodes()
	{
		if (Node != null)
		{
			yield return Node;
		}
		if (ExtraNodes == null)
		{
			yield break;
		}
		foreach (ProcessionalMapObject extraNode in ExtraNodes)
		{
			if (extraNode != null && extraNode != Node)
			{
				yield return extraNode;
			}
		}
	}

	public bool IsCorridorOf(ProcessionalMapObject a, ProcessionalMapObject b)
	{
		if (AlwaysRevealed || RevealOnReveal || Invert || a == null || b == null || a == b)
		{
			return false;
		}
		bool flag = false;
		bool flag2 = false;
		foreach (ProcessionalMapObject item in OwnerNodes())
		{
			if (item == a)
			{
				flag = true;
				continue;
			}
			if (item == b)
			{
				flag2 = true;
				continue;
			}
			return false;
		}
		return flag && flag2;
	}
}
