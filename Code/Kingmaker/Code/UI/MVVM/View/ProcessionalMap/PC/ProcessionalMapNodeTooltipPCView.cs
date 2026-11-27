using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Templates;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.UI.Common;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Tooltips;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.PC;

public class ProcessionalMapNodeTooltipPCView : ViewBase<ProcessionalMapNodeTooltipVM>
{
	private static readonly List<Vector2> s_TooltipPivots = new List<Vector2>
	{
		new Vector2(0f, 0.5f)
	};

	[Tooltip("Empty rect the tooltip is anchored to, kept over the hovered node — no graphic, no raycast. Its Width/Height are the clearance around the node: SetPopupWindowPosition offsets the tooltip by half the rect, so at zero size the tooltip lands right under the cursor.")]
	[SerializeField]
	private RectTransform m_TooltipAnchor;

	private ProcessionalMapObjectEntity m_Node;

	protected override void BindViewImplementation()
	{
		AddDisposable(base.ViewModel.HoveredNode.Subscribe(OnHoveredNodeChanged));
		AddDisposable(MainThreadDispatcher.LateUpdateAsObservable().Subscribe(delegate
		{
			UpdateAnchorPosition();
		}));
	}

	protected override void DestroyViewImplementation()
	{
		HideTooltip();
	}

	private void OnHoveredNodeChanged(ProcessionalMapObjectEntity node)
	{
		if (node == null || node.View == null)
		{
			HideTooltip();
			return;
		}
		m_Node = node;
		UpdateAnchorPosition();
		this.ShowTooltip(new TooltipTemplateProcessionalMapNode(node), new TooltipConfig(InfoCallPCMethod.None, InfoCallConsoleMethod.LongRightStickButton, isGlossary: false, isEncyclopedia: false, m_TooltipAnchor, 0, 0, 0, s_TooltipPivots));
	}

	private void HideTooltip()
	{
		if (m_Node != null)
		{
			m_Node = null;
			TooltipHelper.HideTooltip();
		}
	}

	private void UpdateAnchorPosition()
	{
		if (m_Node != null)
		{
			if (m_Node.View == null)
			{
				HideTooltip();
			}
			else
			{
				m_TooltipAnchor.anchoredPosition = UIUtilityGetRect.ObjectPixelPositionInRect(m_Node.View.Position, m_TooltipAnchor);
			}
		}
	}
}
