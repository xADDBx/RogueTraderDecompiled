using DG.Tweening;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.WarningNotification;
using Kingmaker.Utility.GameConst;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.WarningNotification;

public class WarningsTextView : ViewBase<WarningsTextVM>
{
	[SerializeField]
	[UsedImplicitly]
	private WarningTextElement m_CommonWarning;

	[SerializeField]
	[UsedImplicitly]
	private WarningTextWithCountElement m_CounterElement;

	[SerializeField]
	[UsedImplicitly]
	private WarningTextElement m_AttentionElement;

	[SerializeField]
	[UsedImplicitly]
	private WarningTextElement m_WarningElement;

	[SerializeField]
	[UsedImplicitly]
	private WarningTextElement m_BigNotificationElement;

	[Header("Timings")]
	[SerializeField]
	private float m_FadeShowHide = 0.2f;

	[SerializeField]
	private float m_FadeStayOnTheScreen = 2f;

	[Header("Placement")]
	[SerializeField]
	protected RectTransform m_MoveTransform;

	[SerializeField]
	private float m_ProcessionalScanShift = -90f;

	private float m_RestY;

	public void Initialize()
	{
		m_CommonWarning.Initialize();
		if (m_MoveTransform != null)
		{
			m_RestY = m_MoveTransform.localPosition.y;
		}
	}

	protected override void BindViewImplementation()
	{
		AddDisposable(base.ViewModel.ShowString.Skip(1).Subscribe(delegate
		{
			Show(base.ViewModel.ShowString.Value, base.ViewModel.ShowFormat.Value);
		}));
		AddDisposable(base.ViewModel.IsProcessionalScanOpen.Skip(1).Subscribe(delegate
		{
			UpdateMovePosition();
		}));
	}

	protected override void DestroyViewImplementation()
	{
	}

	protected virtual float GetMoveShift()
	{
		if (!base.ViewModel.IsProcessionalScanOpen.Value)
		{
			return 0f;
		}
		return m_ProcessionalScanShift;
	}

	protected void UpdateMovePosition()
	{
		if (!(m_MoveTransform == null))
		{
			m_MoveTransform.DOKill();
			m_MoveTransform.DOLocalMoveY(m_RestY + GetMoveShift(), UIConsts.BarkMoveTime);
		}
	}

	private void Show(string text, WarningNotificationFormat format)
	{
		WarningTextElement warningTextElement;
		switch (format)
		{
		case WarningNotificationFormat.Common:
			m_CommonWarning.SetText(text);
			warningTextElement = m_CommonWarning;
			break;
		case WarningNotificationFormat.Counter:
			m_CounterElement.SetText(UIStrings.Instance.SpaceCombatTexts.TimeSurvivalActionHint, text);
			warningTextElement = m_CounterElement;
			break;
		case WarningNotificationFormat.Attention:
			m_AttentionElement.SetText(text);
			warningTextElement = m_AttentionElement;
			break;
		case WarningNotificationFormat.Short:
			m_WarningElement.SetText(text);
			warningTextElement = m_WarningElement;
			break;
		case WarningNotificationFormat.BigNotification:
			m_BigNotificationElement.SetText(text);
			warningTextElement = m_BigNotificationElement;
			break;
		default:
			m_CommonWarning.SetText(text);
			warningTextElement = m_CommonWarning;
			break;
		}
		warningTextElement.ShowSequenceCanvasGroupFadeAnimation(m_FadeShowHide, m_FadeStayOnTheScreen, base.ViewModel.ShowWithSound);
	}
}
