using System.Collections.Generic;
using System.Linq;
using Kingmaker.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Careers.Common.CareerPathProgression.SelectionTabs;
using Kingmaker.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Careers.RankEntry;
using Kingmaker.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Careers.RankEntry.Feature;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.ConsoleTools.HintTool;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UniRx;
using UniRx;
using UnityEngine;

namespace Kingmaker.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Careers.Console.CareerPathProgression.SelectionTabs;

public class CareerPathSelectionTabsConsoleView : CareerPathSelectionTabsCommonView
{
	[SerializeField]
	protected CareerPathDescriptionConsoleView m_CareerPathDescriptionConsoleView;

	[SerializeField]
	protected CareerPathSelectionsSummaryConsoleView m_CareerPathSelectionsSummaryConsoleView;

	[SerializeField]
	protected RankEntryFeatureDescriptionConsoleView m_RankEntryFeatureDescriptionConsoleView;

	[SerializeField]
	protected RankEntryFeatureSelectionConsoleView m_RankEntryFeatureSelectionConsoleView;

	private GridConsoleNavigationBehaviour m_NavigationBehaviour;

	private InputLayer m_InputLayer;

	private ConsoleHintsWidget m_HintsWidget;

	private readonly BoolReactiveProperty m_CanToggleFavourites = new BoolReactiveProperty();

	private readonly BoolReactiveProperty m_CanToggleFavouritesMode = new BoolReactiveProperty();

	public IReadOnlyReactiveProperty<bool> CanToggleFavourites => m_CanToggleFavourites;

	public IReadOnlyReactiveProperty<bool> CanToggleFavouritesMode => m_CanToggleFavouritesMode;

	public override void Initialize()
	{
		Tabs = new List<ICareerPathSelectionTabView> { m_CareerPathDescriptionConsoleView, m_CareerPathSelectionsSummaryConsoleView, m_RankEntryFeatureDescriptionConsoleView, m_RankEntryFeatureSelectionConsoleView };
		Tabs.ForEach(delegate(ICareerPathSelectionTabView tab)
		{
			tab.Initialize();
		});
	}

	protected override void SetNewTab(SelectionTab newTab, IRankEntrySelectItem currentItem)
	{
		switch (newTab)
		{
		case SelectionTab.CareerPathDescription:
			m_CareerPathDescriptionConsoleView.Bind(base.ViewModel);
			break;
		case SelectionTab.FeatureDescription:
			m_RankEntryFeatureDescriptionConsoleView.Bind(currentItem as RankEntryFeatureItemVM);
			break;
		case SelectionTab.FeatureSelection:
			m_RankEntryFeatureSelectionConsoleView.Bind(currentItem as RankEntrySelectionVM);
			break;
		}
		RankEntrySelectionVM rankEntrySelectionVM = ((newTab == SelectionTab.FeatureSelection) ? (currentItem as RankEntrySelectionVM) : null);
		m_CanToggleFavourites.Value = rankEntrySelectionVM != null && rankEntrySelectionVM.FeaturesFilterVM != null;
		m_CanToggleFavouritesMode.Value = rankEntrySelectionVM != null && rankEntrySelectionVM.FeaturesFilterVM != null && !rankEntrySelectionVM.IsShipContext;
		bool isShipUnit = base.IsShipUnit;
		DelayedInvoker.InvokeInFrames(delegate
		{
			if (!(currentItem is RankEntrySelectionVM selectionVM))
			{
				m_GroupByButtonsObject.SetActive(value: false);
			}
			else
			{
				m_GroupByButtonsObject?.Or(null).SetActive(!isShipUnit && GetOrderButtonsState(selectionVM));
			}
			UpdateNavigation();
		}, 1);
	}

	protected override void DestroyViewImplementation()
	{
		base.DestroyViewImplementation();
		m_CanToggleFavourites.Value = false;
		m_CanToggleFavouritesMode.Value = false;
	}

	public void ToggleFavouritesMode()
	{
		if (m_CanToggleFavouritesMode.Value && m_RankEntryFeatureSelectionConsoleView.IsBinded)
		{
			m_RankEntryFeatureSelectionConsoleView.ToggleFavouritesMode();
		}
	}

	private bool GetOrderButtonsState(RankEntrySelectionVM selectionVM)
	{
		if (m_RankEntryFeatureSelectionConsoleView.gameObject.activeInHierarchy)
		{
			return selectionVM.FeaturesFilterVM != null;
		}
		return false;
	}

	private void CreateNavigation()
	{
		m_NavigationBehaviour = new GridConsoleNavigationBehaviour();
		UpdateNavigation();
	}

	private void UpdateNavigation()
	{
		if (m_NavigationBehaviour != null)
		{
			m_NavigationBehaviour.Clear();
			GridConsoleNavigationBehaviour gridConsoleNavigationBehaviour = null;
			switch (SavedTab)
			{
			case SelectionTab.CareerPathDescription:
				gridConsoleNavigationBehaviour = m_CareerPathDescriptionConsoleView.GetNavigationBehaviour();
				break;
			case SelectionTab.FeatureDescription:
				gridConsoleNavigationBehaviour = m_RankEntryFeatureDescriptionConsoleView.GetNavigationBehaviour();
				break;
			case SelectionTab.FeatureSelection:
				gridConsoleNavigationBehaviour = m_RankEntryFeatureSelectionConsoleView.GetNavigationBehaviour();
				break;
			}
			if (gridConsoleNavigationBehaviour != null)
			{
				m_NavigationBehaviour.AddColumn<GridConsoleNavigationBehaviour>(gridConsoleNavigationBehaviour);
				m_NavigationBehaviour.SetCurrentEntity(gridConsoleNavigationBehaviour);
			}
			if (m_InputLayer != null)
			{
				AddInput(ref m_InputLayer, ref m_HintsWidget);
			}
		}
	}

	public GridConsoleNavigationBehaviour GetNavigationBehaviour()
	{
		if (m_NavigationBehaviour == null)
		{
			CreateNavigation();
		}
		return m_NavigationBehaviour;
	}

	public void AddInput(ref InputLayer inputLayer, ref ConsoleHintsWidget hintsWidget)
	{
		m_InputLayer = inputLayer;
		m_HintsWidget = hintsWidget;
		foreach (ICareerPathSelectionTabConsoleView item in from ICareerPathSelectionTabConsoleView i in Tabs
			where i.IsTabActive()
			select i)
		{
			item.AddInput(inputLayer, hintsWidget);
		}
	}
}
