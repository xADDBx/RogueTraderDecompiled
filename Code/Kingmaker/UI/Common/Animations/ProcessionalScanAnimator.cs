using System;
using DG.Tweening;
using Kingmaker.UI.Sound;
using UnityEngine;

namespace Kingmaker.UI.Common.Animations;

public class ProcessionalScanAnimator : MonoBehaviour
{
	[Header("References")]
	[SerializeField]
	private CanvasGroup m_MaskCanvasGroup;

	[SerializeField]
	private CanvasGroup m_GridCanvasGroup;

	[SerializeField]
	private CanvasGroup m_PixCanvasGroup;

	[SerializeField]
	private RectTransform m_MaskRect;

	[SerializeField]
	private RectTransform m_ScanBand;

	[SerializeField]
	private CanvasGroup m_ScanBandCanvasGroup;

	[Header("Mask fade in")]
	[SerializeField]
	private float m_MaskFadeInTime = 0.4f;

	[SerializeField]
	private Ease m_MaskFadeEase = Ease.OutQuad;

	[Header("Grid fade in")]
	[SerializeField]
	private float m_GridDelay = 0.15f;

	[SerializeField]
	private float m_GridFadeInTime = 0.35f;

	[SerializeField]
	private Ease m_GridFadeEase = Ease.OutQuad;

	[Header("Pixels fade in")]
	[SerializeField]
	private float m_PixDelay = 0.3f;

	[SerializeField]
	private float m_PixFadeInTime = 0.35f;

	[Header("Sweep")]
	[SerializeField]
	private float m_SweepDelay = 0.1f;

	[SerializeField]
	private float m_SweepTime = 0.6f;

	[SerializeField]
	private Ease m_SweepEase = Ease.InOutSine;

	[SerializeField]
	private float m_SweepOvershoot = 40f;

	[SerializeField]
	private float m_BandFadeOutTime = 0.2f;

	[Header("Finish")]
	[SerializeField]
	private float m_HoldTime = 0.2f;

	private Sequence m_Sequence;

	private Action m_OnComplete;

	private float SweepStartY => HalfMaskHeight + m_SweepOvershoot;

	private float SweepEndY => 0f - HalfMaskHeight - m_SweepOvershoot;

	private float HalfMaskHeight
	{
		get
		{
			if (!(m_MaskRect != null))
			{
				return 0f;
			}
			return m_MaskRect.rect.height * 0.5f;
		}
	}

	public void Play(Action onComplete)
	{
		Stop();
		m_OnComplete = onComplete;
		ResetToStart();
		UISounds.Instance.Sounds.ProcessionalMap.ScanAnimation.Play();
		float num = m_MaskFadeInTime + m_SweepDelay;
		float num2 = num + Mathf.Max(0f, m_SweepTime - m_BandFadeOutTime);
		float num3 = Mathf.Max(num + m_SweepTime, num2 + m_BandFadeOutTime);
		m_Sequence = DOTween.Sequence().SetUpdate(isIndependentUpdate: true);
		if (m_MaskCanvasGroup != null)
		{
			m_Sequence.Insert(0f, m_MaskCanvasGroup.DOFade(1f, m_MaskFadeInTime).SetEase(m_MaskFadeEase));
		}
		if (m_GridCanvasGroup != null)
		{
			m_Sequence.Insert(Mathf.Max(0f, m_GridDelay), m_GridCanvasGroup.DOFade(1f, m_GridFadeInTime).SetEase(m_GridFadeEase));
		}
		if (m_PixCanvasGroup != null)
		{
			m_Sequence.Insert(Mathf.Max(0f, m_PixDelay), m_PixCanvasGroup.DOFade(1f, m_PixFadeInTime));
		}
		if (m_ScanBand != null)
		{
			m_Sequence.Insert(num, m_ScanBand.DOAnchorPosY(SweepEndY, m_SweepTime).SetEase(m_SweepEase));
		}
		if (m_ScanBandCanvasGroup != null)
		{
			m_Sequence.Insert(num2, m_ScanBandCanvasGroup.DOFade(0f, m_BandFadeOutTime));
		}
		m_Sequence.InsertCallback(num3 + Mathf.Max(0f, m_HoldTime), Finish);
	}

	public void Stop()
	{
		m_OnComplete = null;
		m_Sequence?.Kill();
		m_Sequence = null;
	}

	private void ResetToStart()
	{
		if (m_MaskCanvasGroup != null)
		{
			m_MaskCanvasGroup.alpha = 0f;
		}
		if (m_GridCanvasGroup != null)
		{
			m_GridCanvasGroup.alpha = 0f;
		}
		if (m_PixCanvasGroup != null)
		{
			m_PixCanvasGroup.alpha = 0f;
		}
		if (m_ScanBandCanvasGroup != null)
		{
			m_ScanBandCanvasGroup.alpha = 1f;
		}
		if (m_ScanBand != null)
		{
			Vector2 anchoredPosition = m_ScanBand.anchoredPosition;
			anchoredPosition.y = SweepStartY;
			m_ScanBand.anchoredPosition = anchoredPosition;
		}
	}

	private void OnDisable()
	{
		if (m_Sequence != null)
		{
			m_Sequence.Kill();
			m_Sequence = null;
			Finish();
		}
	}

	private void Finish()
	{
		m_Sequence = null;
		Action onComplete = m_OnComplete;
		m_OnComplete = null;
		onComplete?.Invoke();
	}
}
