using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kingmaker.UI.Common;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class HorizontalScaleToFit : UIBehaviour, ILayoutSelfController, ILayoutController
{
	private RectTransform _rect;

	private DrivenRectTransformTracker _tracker;

	private RectTransform Rect
	{
		get
		{
			if (!(_rect != null))
			{
				return _rect = (RectTransform)base.transform;
			}
			return _rect;
		}
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		SetDirty();
	}

	protected override void OnDisable()
	{
		_tracker.Clear();
		Rect.localScale = Vector3.one;
		LayoutRebuilder.MarkLayoutForRebuild(Rect);
		base.OnDisable();
	}

	protected override void OnRectTransformDimensionsChange()
	{
		SetDirty();
	}

	public void SetLayoutHorizontal()
	{
		_tracker.Clear();
		if (Rect.parent is RectTransform rectTransform)
		{
			_tracker.Add(this, Rect, DrivenTransformProperties.Scale | DrivenTransformProperties.SizeDeltaX);
			float width = rectTransform.rect.width;
			float preferredWidth = LayoutUtility.GetPreferredWidth(Rect);
			float num = ((width > 0f && preferredWidth > width) ? (width / preferredWidth) : 1f);
			Rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width / num);
			Rect.localScale = new Vector3(num, num, 1f);
		}
	}

	public void SetLayoutVertical()
	{
	}

	private void SetDirty()
	{
		if (IsActive())
		{
			LayoutRebuilder.MarkLayoutForRebuild(Rect);
		}
	}
}
