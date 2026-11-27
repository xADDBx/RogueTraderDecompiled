using DG.Tweening;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap.Console;

public class ProcessionalMapInteractionIconConsoleView : ProcessionalMapInteractionIconView
{
	[Tooltip("Gray plate of the 'visible but inactive' state (Back_Disabled), faded in while the interaction's InteractableConditions fail (e.g. Repair at full HP). Optional: left empty, the plate stays as is.")]
	[SerializeField]
	private CanvasGroup m_DisableCanvasGroup;

	private Tweener m_DisableAnimator;

	protected override void BindViewImplementation()
	{
		ApplyIcons(base.ViewModel.Type);
		AddDisposable(base.ViewModel.IsInteractable.Subscribe(SetInteractable));
	}

	protected override void DestroyViewImplementation()
	{
		m_DisableAnimator?.Kill();
		m_DisableAnimator = null;
	}

	private void SetInteractable(bool interactable)
	{
		ApplyIconInteractable(interactable);
		if (!(m_DisableCanvasGroup == null))
		{
			m_DisableAnimator?.Kill();
			m_DisableAnimator = m_DisableCanvasGroup.DOFade(interactable ? 0f : 1f, 0.2f).SetUpdate(isIndependentUpdate: true);
		}
	}
}
