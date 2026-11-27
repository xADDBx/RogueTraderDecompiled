using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.ResourceManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kingmaker.UI.DollRoom;

public class ProcessionalShipDollRoom : ShipDollRoom
{
	private GameObject m_ScanModel;

	private BundledResourceHandle<GameObject> m_ScanModelHandle;

	public bool SetupScanObject([NotNull] BlueprintProcessionalScanObject scanObject)
	{
		string text = scanObject.Model?.AssetId;
		BundledResourceHandle<GameObject> bundledResourceHandle = (string.IsNullOrEmpty(text) ? null : BundledResourceHandle<GameObject>.Request(text));
		GameObject gameObject = bundledResourceHandle?.Object;
		if (gameObject == null)
		{
			bundledResourceHandle?.Dispose();
			PFLog.UI.Error("[ProcessionalShipDollRoom] scan object '" + scanObject.name + "' has no model prefab to load");
			return false;
		}
		Cleanup();
		m_ScanModelHandle = bundledResourceHandle;
		SetShipRotation(scanObject.RotationY);
		m_ScanModel = Object.Instantiate(gameObject, m_TargetPlaceholder, worldPositionStays: false);
		m_ScanModel.transform.localPosition = Vector3.zero;
		m_ScanModel.transform.localRotation = Quaternion.identity;
		m_ScanModel.transform.localScale = scanObject.Scale;
		Transform[] componentsInChildren = m_ScanModel.GetComponentsInChildren<Transform>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].gameObject.layer = 15;
		}
		Renderer[] componentsInChildren2 = m_ScanModel.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].shadowCastingMode = ShadowCastingMode.Off;
		}
		return true;
	}

	public override void Hide()
	{
		if (!base.IsVisible)
		{
			Cleanup();
		}
		else
		{
			base.Hide();
		}
	}

	protected override void Cleanup()
	{
		if (m_ScanModel != null)
		{
			Object.DestroyImmediate(m_ScanModel);
			m_ScanModel = null;
		}
		if (m_ScanModelHandle != null)
		{
			string assetId = m_ScanModelHandle.AssetId;
			m_ScanModelHandle.Dispose();
			m_ScanModelHandle = null;
			ResourcesLibrary.TryUnloadUnrequestedResource(assetId);
		}
		base.Cleanup();
	}
}
