using System.Collections.Generic;
using System.Linq;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UniRx;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.PC;

public class ProcessionalPointOfInterestListPCView : ViewBase<ProcessionalPointOfInterestListVM>
{
	private readonly struct SlotLayout
	{
		private readonly Vector2 m_AnchorMin;

		private readonly Vector2 m_AnchorMax;

		private readonly Vector2 m_AnchoredPosition;

		private SlotLayout(Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition)
		{
			m_AnchorMin = anchorMin;
			m_AnchorMax = anchorMax;
			m_AnchoredPosition = anchoredPosition;
		}

		public static SlotLayout From(RectTransform rect)
		{
			return new SlotLayout(rect.anchorMin, rect.anchorMax, rect.anchoredPosition);
		}

		public void ApplyTo(RectTransform rect)
		{
			rect.anchorMin = m_AnchorMin;
			rect.anchorMax = m_AnchorMax;
			rect.anchoredPosition = m_AnchoredPosition;
		}
	}

	private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

	[SerializeField]
	private CanvasGroup m_CanvasGroup;

	[Tooltip("Pre-placed slots, in the order points of interest fill them. At most ProcessionalPointOfInterestListVM.MaxPoints of them. Their place here is the default layout, used for a point the scan object has no position for.")]
	[SerializeField]
	private ProcessionalPointOfInterestPCView[] m_Slots;

	private SlotLayout[] m_DefaultLayouts;

	private RectTransform RectTransform => (RectTransform)base.transform;

	protected override void BindViewImplementation()
	{
		CaptureDefaultLayouts();
		SetShown(isShown: false);
		UnbindAllSlots();
		AddDisposable(base.ViewModel.UpdatePoints.Subscribe(UpdatePoints));
		AddDisposable(base.ViewModel.IsShown.Subscribe(SetShown));
	}

	protected override void DestroyViewImplementation()
	{
		UnbindAllSlots();
	}

	public List<IFloatConsoleNavigationEntity> GetNavigationEntities()
	{
		return Slots().Cast<IFloatConsoleNavigationEntity>().ToList();
	}

	private void UpdatePoints()
	{
		UnbindAllSlots();
		List<ProcessionalPointOfInterestPCView> list = Slots().ToList();
		if (list.Count < base.ViewModel.Points.Count)
		{
			PFLog.UI.Warning($"Processional scan point list has {list.Count} slots but " + $"{base.ViewModel.Points.Count} points of interest to show; the rest are not drawn");
		}
		int num = Mathf.Min(base.ViewModel.Points.Count, list.Count);
		for (int i = 0; i < num; i++)
		{
			list[i].Bind(base.ViewModel.Points[i]);
			list[i].gameObject.SetActive(value: true);
		}
		ApplyPositions();
		SetShown(base.ViewModel.IsShown.Value);
	}

	private void ApplyPositions()
	{
		BlueprintProcessionalScanObject blueprintProcessionalScanObject = base.ViewModel?.ScanObject;
		List<ProcessionalPointOfInterestPCView> list = Slots().ToList();
		for (int i = 0; i < list.Count; i++)
		{
			RectTransform rectTransform = (RectTransform)list[i].transform;
			BlueprintPointOfInterest point = ((list[i].GetViewModel() is ProcessionalPointOfInterestVM processionalPointOfInterestVM) ? processionalPointOfInterestVM.Blueprint.Value : null);
			if (blueprintProcessionalScanObject != null && blueprintProcessionalScanObject.TryGetPointPosition(point, out var position))
			{
				PlaceCenterAt(rectTransform, position);
			}
			else if (m_DefaultLayouts != null && i < m_DefaultLayouts.Length)
			{
				m_DefaultLayouts[i].ApplyTo(rectTransform);
			}
		}
	}

	private void CaptureDefaultLayouts()
	{
		if (m_DefaultLayouts == null)
		{
			m_DefaultLayouts = (from slot in Slots(includeNull: true)
				select (!(slot != null)) ? default(SlotLayout) : SlotLayout.From((RectTransform)slot.transform)).ToArray();
		}
	}

	private static void PlaceCenterAt(RectTransform slotRect, Vector2 normalizedPosition)
	{
		slotRect.anchorMin = normalizedPosition;
		slotRect.anchorMax = normalizedPosition;
		slotRect.anchoredPosition = (slotRect.pivot - Center) * slotRect.rect.size;
	}

	private void UnbindAllSlots()
	{
		foreach (ProcessionalPointOfInterestPCView item in Slots())
		{
			item.Unbind();
			item.gameObject.SetActive(value: false);
		}
	}

	private IEnumerable<ProcessionalPointOfInterestPCView> Slots(bool includeNull = false)
	{
		return m_Slots?.Where((ProcessionalPointOfInterestPCView slot) => includeNull || slot != null) ?? Enumerable.Empty<ProcessionalPointOfInterestPCView>();
	}

	private void SetShown(bool isShown)
	{
		bool flag = isShown && !(base.ViewModel?.IsPreview ?? false);
		m_CanvasGroup.alpha = (isShown ? 1f : 0f);
		m_CanvasGroup.interactable = flag;
		m_CanvasGroup.blocksRaycasts = flag;
	}
}
