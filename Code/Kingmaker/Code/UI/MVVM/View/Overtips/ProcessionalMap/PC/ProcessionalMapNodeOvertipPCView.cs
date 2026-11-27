using Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.UI.Utility;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap.PC;

public class ProcessionalMapNodeOvertipPCView : ProcessionalMapNodeOvertipView
{
	[SerializeField]
	private RectTransform m_ButtonsContainer;

	[SerializeField]
	private ProcessionalMapInteractionButtonPCView m_InteractionButtonView;

	[Tooltip("Screen-space nudge so the overtip floats above the node instead of centering on it. Same mechanism as OvertipLocatorView/OvertipAreaEffectView — positive Y is up in anchoredPosition. It has to clear the node's own marker on the map, and this rect is centered on the offset, so the clearance is the offset minus half the rect minus whatever the background/decor hang below it. Retune it whenever the overtip art changes height.")]
	[SerializeField]
	private float m_VerticalOffset = 110f;

	private readonly ReactiveCollection<ProcessionalMapInteractionButtonPCView> m_ButtonViews = new ReactiveCollection<ProcessionalMapInteractionButtonPCView>();

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		PositionCorrectionFromView = new Vector2(0f, m_VerticalOffset);
		base.ViewModel.Interactions.ForEach(AddButtonView);
		AddDisposable(base.ViewModel.Interactions.ObserveAdd().Subscribe(delegate(CollectionAddEvent<ProcessionalMapInteractionVM> value)
		{
			AddButtonView(value.Value);
		}));
		AddDisposable(base.ViewModel.Interactions.ObserveReset().Subscribe(delegate
		{
			ClearButtonViews();
		}));
	}

	protected override void DestroyViewImplementation()
	{
		ClearButtonViews();
		base.DestroyViewImplementation();
	}

	private void AddButtonView(ProcessionalMapInteractionVM interactionVM)
	{
		ProcessionalMapInteractionButtonPCView widget = WidgetFactory.GetWidget(m_InteractionButtonView);
		widget.transform.SetParent(m_ButtonsContainer, worldPositionStays: false);
		widget.Bind(interactionVM);
		m_ButtonViews.Add(widget);
	}

	private void ClearButtonViews()
	{
		m_ButtonViews.ForEach(WidgetFactory.DisposeWidget);
		m_ButtonViews.Clear();
	}
}
