using Kingmaker.Code.UI.MVVM.View.Dialog.Dialog;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.UI.Common;
using Kingmaker.UI.Pointer;
using Kingmaker.View;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using Owlcat.Runtime.UniRx;
using Rewired;
using UniRx;
using UniRx.Triggers;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.Dialog.SurfaceDialog;

[RequireComponent(typeof(DialogColorsConfig))]
public class SurfaceDialogPCView : SurfaceDialogBaseView<DialogAnswerPCView>
{
	[SerializeField]
	private Image m_SpeakerHover;

	[SerializeField]
	private Image m_AnswererHover;

	[SerializeField]
	private OwlcatMultiButton m_ScrollToBottomButton;

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		if (m_ScrollToBottomButton != null)
		{
			AddDisposable(UniRxExtensionMethods.Subscribe(m_ScrollToBottomButton.OnLeftClickAsObservable(), delegate
			{
				m_SpeakerScrollRect.ScrollToBottom();
			}));
		}
		AddDisposable(m_SpeakerHover.OnPointerEnterAsObservable().Subscribe(delegate
		{
			base.ViewModel.ShowHideBigScreenshotSpeaker(state: true);
		}));
		AddDisposable(m_SpeakerHover.OnPointerExitAsObservable().Subscribe(delegate
		{
			base.ViewModel.ShowHideBigScreenshotSpeaker(state: false);
		}));
		AddDisposable(m_AnswererHover.OnPointerEnterAsObservable().Subscribe(delegate
		{
			base.ViewModel.ShowHideBigScreenshotAnswerer(state: true);
		}));
		AddDisposable(m_AnswererHover.OnPointerExitAsObservable().Subscribe(delegate
		{
			base.ViewModel.ShowHideBigScreenshotAnswerer(state: false);
		}));
		AddDisposable(base.ViewModel.SpeakerHasPortrait.Subscribe(m_SpeakerHover.transform.parent.gameObject.SetActive));
		AddDisposable(base.ViewModel.AnswererHasPortrait.Subscribe(m_AnswererHover.transform.parent.gameObject.SetActive));
	}

	protected override void OnPartsUpdating()
	{
		TooltipHelper.HideTooltip();
	}

	protected override void CreateInput()
	{
		base.CreateInput();
		if (GamePad.Instance.Switch2MouseModeActive)
		{
			AddDisposable(InputLayer.AddAxis2D(OnLeftStick, 0, 1, repeat: false));
			AddDisposable(InputLayer.AddAxis2D(OnRightStick, 2, 3, repeat: false));
		}
	}

	private void OnLeftStick(InputActionEventData data, Vector2 vector)
	{
		if (Mathf.Abs(vector.x) > Mathf.Abs(vector.y))
		{
			if (vector.x > 0f)
			{
				CameraRig.Instance.RotateLeft();
			}
			else
			{
				CameraRig.Instance.RotateRight();
			}
		}
	}

	private void OnRightStick(InputActionEventData data, Vector2 vector)
	{
		if (!(Mathf.Abs(vector.x) > Mathf.Abs(vector.y)))
		{
			GetScrollRectUnderCursor()?.Scroll(vector.y, smooth: true);
		}
	}

	private ScrollRectExtended GetScrollRectUnderCursor()
	{
		Vector2 screenPoint = ((PCCursor.Instance != null) ? PCCursor.Instance.RewiredMouse.screenPosition : ((Vector2)Input.mousePosition));
		if (IsCursorOver(m_AnswerScrollRect, screenPoint))
		{
			return m_AnswerScrollRect;
		}
		return m_SpeakerScrollRect;
	}

	private static bool IsCursorOver(ScrollRectExtended scrollRect, Vector2 screenPoint)
	{
		if (scrollRect == null)
		{
			return false;
		}
		RectTransform rect = ((scrollRect.viewport != null) ? scrollRect.viewport : (scrollRect.transform as RectTransform));
		Canvas componentInParent = scrollRect.GetComponentInParent<Canvas>();
		Camera cam = ((componentInParent != null && componentInParent.renderMode != 0) ? componentInParent.worldCamera : null);
		return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, cam);
	}

	public void ToggleFade(bool value)
	{
		if (value)
		{
			m_FadeView.AppearAnimation();
		}
		else
		{
			m_FadeView.DisappearAnimation();
		}
	}
}
