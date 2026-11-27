using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.VM.BossHPBar;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.UI.Common.Animations;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.ConsoleTools.HintTool;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Tooltips;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.BossHPBar;

public class BossHPBarCommonView : ViewBase<BossHPBarVM>
{
	[SerializeField]
	private GameObject m_ContentObject;

	[SerializeField]
	private FadeAnimator m_FadeAnimator;

	[SerializeField]
	private TextMeshProUGUI m_Label;

	[SerializeField]
	private TextMeshProUGUI m_HPLabel;

	[SerializeField]
	private Image m_SliderImage;

	[Header("Threshold Mark")]
	[SerializeField]
	private GameObject m_ThresholdMark;

	[SerializeField]
	private RectTransform m_ThresholdMarkRect;

	[SerializeField]
	private Image m_ThresholdMarkTooltipArea;

	[SerializeField]
	private RectTransform m_ThresholdTooltipPlace;

	[SerializeField]
	private ConsoleHint m_ThresholdConsoleHint;

	private readonly BoolReactiveProperty m_IsConsoleTooltipShown = new BoolReactiveProperty();

	protected override void BindViewImplementation()
	{
		base.gameObject.SetActive(value: false);
		m_ContentObject.transform.localPosition = (Game.Instance.IsControllerGamepad ? new Vector3(0f, 350f, 0f) : new Vector3(0f, 370f, 0f));
		AddDisposable(base.ViewModel.BossName.Subscribe(delegate(string value)
		{
			m_Label.text = value;
		}));
		AddDisposable(base.ViewModel.HPLabel.Subscribe(delegate(string value)
		{
			m_HPLabel.text = value;
		}));
		AddDisposable(base.ViewModel.Progress.Subscribe(delegate(float value)
		{
			m_SliderImage.fillAmount = value;
		}));
		AddDisposable(base.ViewModel.IsShowing.Subscribe(OnShowHide));
		AddDisposable(base.ViewModel.HasThresholdMark.Subscribe(OnThresholdMarkShowHide));
		AddDisposable(base.ViewModel.ThresholdProgress.Subscribe(SetThresholdMarkPosition));
		if (m_ThresholdMarkTooltipArea != null)
		{
			AddDisposable(m_ThresholdMarkTooltipArea.SetTooltip(base.ViewModel.ThresholdTooltip, GetTooltipConfig()));
		}
	}

	protected override void DestroyViewImplementation()
	{
		if (m_IsConsoleTooltipShown.Value)
		{
			HideConsoleTooltip();
		}
	}

	public void AddInput(InputLayer inputLayer)
	{
		InputBindStruct inputBindStruct = inputLayer.AddButton(delegate
		{
			ToggleConsoleTooltip();
		}, 14, base.ViewModel.HasThresholdMark);
		if (m_ThresholdConsoleHint != null)
		{
			AddDisposable(m_ThresholdConsoleHint.Bind(inputBindStruct));
		}
		AddDisposable(inputBindStruct);
		AddDisposable(GamePad.Instance.OnLayerPushed.Subscribe(delegate
		{
			HideConsoleTooltip();
		}));
		AddDisposable(base.ViewModel.HasThresholdMark.Subscribe(delegate(bool value)
		{
			if (!value && m_IsConsoleTooltipShown.Value)
			{
				HideConsoleTooltip();
			}
		}));
	}

	private void OnShowHide(bool showing)
	{
		if (showing)
		{
			base.gameObject.SetActive(value: true);
			m_FadeAnimator.AppearAnimation();
		}
		else
		{
			m_FadeAnimator.DisappearAnimation(delegate
			{
				base.gameObject.SetActive(value: false);
			});
		}
	}

	private void OnThresholdMarkShowHide(bool showing)
	{
		if (m_ThresholdMark != null)
		{
			m_ThresholdMark.SetActive(showing);
		}
	}

	private void SetThresholdMarkPosition(float progress)
	{
		if (!(m_ThresholdMarkRect == null))
		{
			m_ThresholdMarkRect.anchorMin = new Vector2(progress, m_ThresholdMarkRect.anchorMin.y);
			m_ThresholdMarkRect.anchorMax = new Vector2(progress, m_ThresholdMarkRect.anchorMax.y);
			m_ThresholdMarkRect.anchoredPosition = new Vector2(0f, m_ThresholdMarkRect.anchoredPosition.y);
		}
	}

	private TooltipConfig GetTooltipConfig()
	{
		TooltipConfig result = default(TooltipConfig);
		result.TooltipPlace = m_ThresholdTooltipPlace;
		result.PriorityPivots = new List<Vector2>
		{
			new Vector2(0.5f, 1f),
			new Vector2(0f, 1f),
			new Vector2(1f, 1f),
			new Vector2(0.5f, 0f)
		};
		return result;
	}

	private void ToggleConsoleTooltip()
	{
		if (m_IsConsoleTooltipShown.Value)
		{
			HideConsoleTooltip();
		}
		else
		{
			ShowConsoleTooltip();
		}
	}

	private void ShowConsoleTooltip()
	{
		this.ShowConsoleTooltip(base.ViewModel.ThresholdTooltip.Value, null, GetTooltipConfig());
		m_IsConsoleTooltipShown.Value = true;
	}

	private void HideConsoleTooltip()
	{
		TooltipHelper.HideTooltip();
		m_IsConsoleTooltipShown.Value = false;
	}
}
