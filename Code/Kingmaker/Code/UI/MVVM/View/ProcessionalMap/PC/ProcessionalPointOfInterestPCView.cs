using System;
using System.Collections.Generic;
using DG.Tweening;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Owlcat.Runtime.UI.ConsoleTools;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.PC;

public class ProcessionalPointOfInterestPCView : ViewBase<ProcessionalPointOfInterestVM>, IFloatConsoleNavigationEntity, IConsoleNavigationEntity, IConsoleEntity
{
	public enum ProcessionalPointOfInterestKind
	{
		Unsupported,
		GroundOperation,
		Loot,
		BookEvent
	}

	[Serializable]
	public class ProcessionalPointOfInterestVisuals
	{
		public ProcessionalPointOfInterestKind Kind;

		public Sprite Icon;
	}

	private const float HoverScale = 1.05f;

	private const float HoverTime = 0.1f;

	private const float ExploredAlpha = 0.5f;

	[SerializeField]
	private Image m_Icon;

	[SerializeField]
	private Image m_UnavailableEffect;

	[Tooltip("Shown while an active quest objective points at this ground operation; carries the quest list hint.")]
	[SerializeField]
	private Image m_QuestMarkImage;

	[Tooltip("Optional quest highlight under the point, shown together with the quest mark.")]
	[SerializeField]
	private Image m_QuestAreaImage;

	[SerializeField]
	private CanvasGroup m_CanvasGroup;

	[SerializeField]
	private OwlcatButton m_Button;

	[SerializeField]
	private Color m_HeaderColor = Color.white;

	[Tooltip("Icon fallback for points whose blueprint has none. Pairs, not an indexed array: an indexed one throws the day a kind is added.")]
	[SerializeField]
	private ProcessionalPointOfInterestVisuals[] m_Visuals;

	private IDisposable m_Hint;

	private readonly List<Tweener> m_StartedTweeners = new List<Tweener>();

	protected override void BindViewImplementation()
	{
		m_CanvasGroup.alpha = 1f;
		AddDisposable(base.ViewModel.Blueprint.Subscribe(delegate(BlueprintPointOfInterest blueprint)
		{
			m_Icon.sprite = GetIcon(blueprint);
		}));
		AddDisposable(base.ViewModel.IsVisible.Subscribe(base.gameObject.SetActive));
		AddDisposable(base.ViewModel.IsInteractable.Subscribe(SetInteractableState));
		AddDisposable(base.ViewModel.IsExplored.Subscribe(SetExploredState));
		SetQuestState(base.ViewModel.IsQuest.Value, base.ViewModel.QuestObjectiveName.Value);
		AddDisposable(m_Button.OnLeftClickAsObservable().Subscribe(delegate
		{
			base.ViewModel.Interact();
		}));
		AddDisposable(m_Button.OnConfirmClickAsObservable().Subscribe(delegate
		{
			base.ViewModel.Interact();
		}));
		AddDisposable(m_Button.OnHoverAsObservable().Subscribe(AnimateHover));
		AddDisposable(m_Button.OnFocusAsObservable().Subscribe(AnimateHover));
	}

	protected override void DestroyViewImplementation()
	{
		m_Hint?.Dispose();
		m_Hint = null;
		m_StartedTweeners.ForEach(delegate(Tweener tweener)
		{
			tweener.Kill();
		});
		m_StartedTweeners.Clear();
	}

	public void SetFocus(bool value)
	{
		m_Button.SetFocus(value);
	}

	public bool IsValid()
	{
		return base.isActiveAndEnabled;
	}

	public Vector2 GetPosition()
	{
		return base.transform.position;
	}

	public List<IFloatConsoleNavigationEntity> GetNeighbours()
	{
		return null;
	}

	public void Interact()
	{
		base.ViewModel?.Interact();
	}

	private Sprite GetIcon(BlueprintPointOfInterest blueprint)
	{
		if (blueprint == null)
		{
			return null;
		}
		if (blueprint.Icon != null)
		{
			return blueprint.Icon;
		}
		ProcessionalPointOfInterestKind kind = GetKind(blueprint);
		ProcessionalPointOfInterestVisuals[] visuals = m_Visuals;
		foreach (ProcessionalPointOfInterestVisuals processionalPointOfInterestVisuals in visuals)
		{
			if (processionalPointOfInterestVisuals != null && processionalPointOfInterestVisuals.Kind == kind)
			{
				return processionalPointOfInterestVisuals.Icon;
			}
		}
		return null;
	}

	private static ProcessionalPointOfInterestKind GetKind(BlueprintPointOfInterest blueprint)
	{
		if (!(blueprint is BlueprintPointOfInterestGroundOperation))
		{
			if (!(blueprint is BlueprintPointOfInterestLoot))
			{
				if (blueprint is BlueprintPointOfInterestBookEvent)
				{
					return ProcessionalPointOfInterestKind.BookEvent;
				}
				return ProcessionalPointOfInterestKind.Unsupported;
			}
			return ProcessionalPointOfInterestKind.Loot;
		}
		return ProcessionalPointOfInterestKind.GroundOperation;
	}

	private void SetInteractableState(bool isInteractable)
	{
		m_UnavailableEffect.enabled = !isInteractable;
		if (!isInteractable)
		{
			SetHint(UIStrings.Instance.ExplorationTexts.ExploNotInteractable);
		}
	}

	private void SetExploredState(bool isExplored)
	{
		if (base.ViewModel.IsInteractable.Value)
		{
			SetHint(isExplored ? UIStrings.Instance.ExplorationTexts.ExploAlreadyExplored : UIStrings.Instance.ExplorationTexts.ExploNotExplored);
			m_CanvasGroup.alpha = (isExplored ? 0.5f : 1f);
		}
	}

	private void SetHint(string stateText)
	{
		m_Hint?.Dispose();
		string text = ((base.ViewModel.Blueprint.Value is BlueprintPointOfInterestGroundOperation) ? base.ViewModel.Name.Value : (stateText + "\n<b><color=#" + ColorUtility.ToHtmlStringRGB(m_HeaderColor) + ">" + base.ViewModel.Name.Value));
		m_Hint = m_Icon.SetHint(text);
	}

	private void SetQuestState(bool isQuest, string questNames)
	{
		if (m_QuestAreaImage != null)
		{
			m_QuestAreaImage.enabled = isQuest;
		}
		if (!(m_QuestMarkImage == null))
		{
			m_QuestMarkImage.enabled = isQuest;
			if (isQuest && !string.IsNullOrWhiteSpace(questNames))
			{
				AddDisposable(m_QuestMarkImage.SetHint(questNames));
			}
		}
	}

	private void AnimateHover(bool isHover)
	{
		m_StartedTweeners.Add(m_CanvasGroup.transform.DOScale(isHover ? (Vector3.one * 1.05f) : Vector3.one, 0.1f).SetUpdate(isIndependentUpdate: true).SetAutoKill(autoKillOnCompletion: true));
	}
}
