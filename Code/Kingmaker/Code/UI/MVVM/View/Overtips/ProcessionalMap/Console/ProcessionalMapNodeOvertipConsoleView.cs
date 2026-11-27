using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.UI.ConsoleTools;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.ConsoleTools.HintTool;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.Utility;
using Rewired;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap.Console;

public class ProcessionalMapNodeOvertipConsoleView : ProcessionalMapNodeOvertipView, IFloatConsoleNavigationEntity, IConsoleNavigationEntity, IConsoleEntity
{
	[Header("Console Input")]
	[Tooltip("Hint of the Confirm interaction — Land or ToWarp, whichever the node offers. The label follows the offered type.")]
	[SerializeField]
	private ConsoleHint m_LandHint;

	[SerializeField]
	private ConsoleHint m_ScanHint;

	[Tooltip("Hint of the Repair interaction — long press of the Scan button. Hidden while the repair is shown but inactive (full HP); the icon carries that state.")]
	[SerializeField]
	private ConsoleHint m_RepairHint;

	[Tooltip("Screen-space nudge so the overtip floats below the node instead of centering on it. Same mechanism as the PC node overtip — negative Y is down in anchoredPosition.")]
	[SerializeField]
	private float m_VerticalOffset = -40f;

	[Header("Cosmetic Icons")]
	[Tooltip("Row the interaction icons are pooled into. Cosmetic twin of the PC button row — the gamepad binds and their ConsoleHints above are what actually runs an interaction. Leave both fields empty and the overtip simply draws no icons.")]
	[SerializeField]
	private RectTransform m_IconsContainer;

	[SerializeField]
	private ProcessionalMapInteractionIconConsoleView m_InteractionIconView;

	private readonly BoolReactiveProperty m_ConfirmInteractionAvailable = new BoolReactiveProperty();

	private readonly BoolReactiveProperty m_ScanAvailable = new BoolReactiveProperty();

	private bool m_RepairOffered;

	private readonly BoolReactiveProperty m_RepairAvailable = new BoolReactiveProperty();

	private ProcessionalMapInteractionType m_ConfirmHintType;

	private readonly List<(ProcessionalMapInteractionVM Interaction, ProcessionalMapInteractionIconConsoleView View)> m_IconViews = new List<(ProcessionalMapInteractionVM, ProcessionalMapInteractionIconConsoleView)>();

	private bool m_IsFocused;

	private static bool IsMapInputBlocked => GamePad.Instance.Layers.Count > 0;

	public IDisposable AddInput(InputLayer inputLayer, Func<bool> wasConfirmPressedOnMap)
	{
		CompositeDisposable obj = new CompositeDisposable { m_LandHint.Bind(inputLayer.AddButton(delegate
		{
			if (wasConfirmPressedOnMap())
			{
				FindAvailableConfirmInteraction()?.Run();
			}
		}, 8, m_ConfirmInteractionAvailable, InputActionEventType.ButtonJustReleased)) };
		SetConfirmHintLabel(ProcessionalMapInteractionType.Land);
		obj.Add(m_ScanHint.Bind(inputLayer.AddButton(delegate
		{
			FindAvailableInteraction(ProcessionalMapInteractionType.Scan)?.Run();
		}, 11, m_ScanAvailable, InputActionEventType.ButtonJustReleased)));
		m_ScanHint.SetLabel(UIStrings.Instance.Overtips.Scan);
		InputBindStruct inputBindStruct = inputLayer.AddButton(delegate
		{
			FindInteractableInteraction(ProcessionalMapInteractionType.Repair)?.Run();
		}, 11, m_RepairAvailable, InputActionEventType.ButtonJustLongPressed);
		IDisposable item;
		if (!(m_RepairHint != null))
		{
			IDisposable disposable = inputBindStruct;
			item = disposable;
		}
		else
		{
			item = m_RepairHint.Bind(inputBindStruct);
		}
		obj.Add(item);
		ConsoleHint repairHint = m_RepairHint;
		if ((object)repairHint != null)
		{
			repairHint.SetLabel(ProcessionalMapInteractionVM.GetName(ProcessionalMapInteractionType.Repair));
			return obj;
		}
		return obj;
	}

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		PositionCorrectionFromView = new Vector2(0f, m_VerticalOffset);
		if (m_IconsContainer != null && m_InteractionIconView != null)
		{
			base.ViewModel.Interactions.ForEach(AddIconView);
			AddDisposable(base.ViewModel.Interactions.ObserveAdd().Subscribe(delegate(CollectionAddEvent<ProcessionalMapInteractionVM> value)
			{
				AddIconView(value.Value);
			}));
			AddDisposable(base.ViewModel.Interactions.ObserveReset().Subscribe(delegate
			{
				ClearIconViews();
			}));
		}
	}

	protected override void UpdateActive(bool isActive)
	{
		base.UpdateActive(isActive);
		bool isMapInputBlocked = IsMapInputBlocked;
		ProcessionalMapInteractionVM processionalMapInteractionVM = FindAvailableConfirmInteraction();
		m_ConfirmInteractionAvailable.Value = isActive && !isMapInputBlocked && m_IsFocused && processionalMapInteractionVM != null;
		m_ScanAvailable.Value = isActive && !isMapInputBlocked && FindAvailableInteraction(ProcessionalMapInteractionType.Scan) != null;
		m_RepairOffered = isActive && !isMapInputBlocked && FindAvailableInteraction(ProcessionalMapInteractionType.Repair) != null;
		m_RepairAvailable.Value = m_RepairOffered && FindInteractableInteraction(ProcessionalMapInteractionType.Repair) != null;
		if (processionalMapInteractionVM != null && processionalMapInteractionVM.Type != m_ConfirmHintType)
		{
			SetConfirmHintLabel(processionalMapInteractionVM.Type);
		}
		RefreshIcons();
	}

	private void SetConfirmHintLabel(ProcessionalMapInteractionType type)
	{
		m_ConfirmHintType = type;
		m_LandHint.SetLabel(ProcessionalMapInteractionVM.GetName(type));
	}

	private void RefreshIcons()
	{
		foreach (var iconView in m_IconViews)
		{
			iconView.View.gameObject.SetActive(iconView.Interaction.IsAvailable.Value && IsOffered(iconView.Interaction.Type));
		}
	}

	private bool IsOffered(ProcessionalMapInteractionType type)
	{
		switch (type)
		{
		case ProcessionalMapInteractionType.Land:
		case ProcessionalMapInteractionType.ToWarp:
			return m_ConfirmInteractionAvailable.Value;
		case ProcessionalMapInteractionType.Scan:
			return m_ScanAvailable.Value;
		case ProcessionalMapInteractionType.Repair:
			return m_RepairOffered;
		default:
			return false;
		}
	}

	private void AddIconView(ProcessionalMapInteractionVM interactionVM)
	{
		ProcessionalMapInteractionIconConsoleView widget = WidgetFactory.GetWidget(m_InteractionIconView);
		widget.transform.SetParent(m_IconsContainer, worldPositionStays: false);
		widget.Bind(interactionVM);
		m_IconViews.Add((interactionVM, widget));
	}

	private void ClearIconViews()
	{
		foreach (var iconView in m_IconViews)
		{
			WidgetFactory.DisposeWidget(iconView.View);
		}
		m_IconViews.Clear();
	}

	protected override void DestroyViewImplementation()
	{
		m_ConfirmInteractionAvailable.Value = false;
		m_ScanAvailable.Value = false;
		m_RepairOffered = false;
		m_RepairAvailable.Value = false;
		ClearIconViews();
		SetFocus(value: false);
		base.DestroyViewImplementation();
	}

	public void SetFocus(bool value)
	{
		m_IsFocused = value;
		base.ViewModel?.SetConsoleFocus(value);
		if (!value)
		{
			m_ConfirmInteractionAvailable.Value = false;
		}
	}

	public bool IsValid()
	{
		if (base.ViewModel != null)
		{
			return base.ViewModel.IsVisible.Value;
		}
		return false;
	}

	public Vector2 GetPosition()
	{
		return ProcessionalOvertipsConsoleView.GetNavigationPosition(base.ViewModel.Position.Value);
	}

	public List<IFloatConsoleNavigationEntity> GetNeighbours()
	{
		return null;
	}

	private ProcessionalMapInteractionVM FindAvailableConfirmInteraction()
	{
		return FindAvailableInteraction(ProcessionalMapInteractionType.Land) ?? FindAvailableInteraction(ProcessionalMapInteractionType.ToWarp);
	}

	private ProcessionalMapInteractionVM FindAvailableInteraction(ProcessionalMapInteractionType type)
	{
		if (base.ViewModel == null)
		{
			return null;
		}
		foreach (ProcessionalMapInteractionVM interaction in base.ViewModel.Interactions)
		{
			if (interaction.Type == type && interaction.IsAvailable.Value)
			{
				return interaction;
			}
		}
		return null;
	}

	private ProcessionalMapInteractionVM FindInteractableInteraction(ProcessionalMapInteractionType type)
	{
		if (base.ViewModel == null)
		{
			return null;
		}
		foreach (ProcessionalMapInteractionVM interaction in base.ViewModel.Interactions)
		{
			if (interaction.Type == type && interaction.IsInteractable.Value)
			{
				return interaction;
			}
		}
		return null;
	}
}
