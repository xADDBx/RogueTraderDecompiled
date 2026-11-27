using DG.Tweening;
using Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.Globalmap.ProcessionalMap;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap.PC;

public class ProcessionalMapInteractionButtonPCView : ProcessionalMapInteractionIconView, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	[SerializeField]
	private OwlcatButton m_Button;

	[Header("ButtonIcon")]
	[Tooltip("Hover variant of the plate, crossfaded over it — UIConfig...BackHighlight, same placeholder rule as the plate itself.")]
	[SerializeField]
	private Image m_HighlightImage;

	[SerializeField]
	private CanvasGroup m_HighlightCanvasGroup;

	[Tooltip("Gray plate of the 'visible but inactive' state (Back_Disabled, no picture of its own), faded in over the plate while the interaction's InteractableConditions fail (e.g. Repair at full HP). ShowConditions still hide the whole button.")]
	[SerializeField]
	private Image m_DisableImage;

	[SerializeField]
	private CanvasGroup m_DisableCanvasGroup;

	private Sequence m_HighlightAnimator;

	private Tweener m_DisableAnimator;

	protected override void BindViewImplementation()
	{
		ApplyIcons(base.ViewModel.Type);
		m_HighlightCanvasGroup.alpha = 0f;
		AddDisposable(base.ViewModel.IsAvailable.Subscribe(m_Button.gameObject.SetActive));
		AddDisposable(base.ViewModel.IsInteractable.Subscribe(SetInteractable));
		AddDisposable(m_Button.OnLeftClickAsObservable().Subscribe(delegate
		{
			base.ViewModel.Run();
		}));
		AddDisposable(m_Button.SetHint(ProcessionalMapInteractionVM.GetName(base.ViewModel.Type)));
	}

	protected override void DestroyViewImplementation()
	{
		m_HighlightAnimator?.Kill();
		m_HighlightAnimator = null;
		m_DisableAnimator?.Kill();
		m_DisableAnimator = null;
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		SetHighlight(active: true);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		SetHighlight(active: false);
	}

	protected override void ApplyIcons(ProcessionalMapInteractionType type)
	{
		base.ApplyIcons(type);
		ProcessionalMapInteractionIconView.ApplySprite(m_HighlightImage, ProcessionalMapInteractionIconView.Icons?.BackHighlight);
	}

	private void SetHighlight(bool active)
	{
		m_HighlightAnimator?.Kill();
		m_HighlightAnimator = DOTween.Sequence().SetUpdate(isIndependentUpdate: true).SetAutoKill(autoKillOnCompletion: true);
		m_HighlightAnimator.Join(m_HighlightCanvasGroup.DOFade(active ? 1f : 0f, 0.2f));
		m_HighlightAnimator.Play();
	}

	private void SetInteractable(bool interactable)
	{
		m_Button.Interactable = interactable;
		ApplyIconInteractable(interactable);
		if (!(m_DisableCanvasGroup == null))
		{
			m_DisableAnimator?.Kill();
			m_DisableAnimator = m_DisableCanvasGroup.DOFade(interactable ? 0f : 1f, 0.2f).SetUpdate(isIndependentUpdate: true);
		}
	}
}
