using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.ResourceLinks;
using UnityEngine;

namespace Kingmaker.Globalmap.Blueprints.ProcessionalMap;

[TypeId("9821f1be50348dd4ab2e038cb17beeb2")]
public class BlueprintProcessionalScanObject : BlueprintScriptableObject
{
	[Serializable]
	public class Reference : BlueprintReference<BlueprintProcessionalScanObject>
	{
	}

	[Serializable]
	public class PointPosition
	{
		public BlueprintPointOfInterestReference Point;

		[Tooltip("Fraction of the point list area: 0,0 bottom left, 1,1 top right.")]
		public Vector2 Position;
	}

	[Tooltip("The 3D model rendered in the scan screen's doll room. Authored at world scale — the doll room camera is fixed, so use Scale below to fit the model into frame rather than editing the asset.")]
	[SerializeField]
	private PrefabLink m_Model;

	[Tooltip("Yaw the model is turned to when the scan screen opens, and the angle it springs back to after the player drags it around.")]
	[SerializeField]
	private float m_RotationY;

	[Tooltip("Local scale applied to the spawned model. Leave at one unless the asset is authored at a different size than the doll room expects.")]
	[SerializeField]
	private Vector3 m_Scale = Vector3.one;

	[Tooltip("Where each point-of-interest button sits over this model, as a fraction of the point list area (0,0 bottom left, 1,1 top right). A point without an entry takes its slot's default place. Filled from play mode: the inspector of ProcessionalPointOfInterestListPCView saves the layout on screen.")]
	[SerializeField]
	private List<PointPosition> m_PointPositions = new List<PointPosition>();

	public PrefabLink Model => m_Model;

	public float RotationY => m_RotationY;

	public Vector3 Scale => m_Scale;

	public IReadOnlyList<PointPosition> PointPositions => m_PointPositions;

	public bool TryGetPointPosition([CanBeNull] BlueprintPointOfInterest point, out Vector2 position)
	{
		if (point != null)
		{
			foreach (PointPosition pointPosition in m_PointPositions)
			{
				if ((pointPosition?.Point?.Is(point)).GetValueOrDefault())
				{
					position = pointPosition.Position;
					return true;
				}
			}
		}
		position = default(Vector2);
		return false;
	}
}
