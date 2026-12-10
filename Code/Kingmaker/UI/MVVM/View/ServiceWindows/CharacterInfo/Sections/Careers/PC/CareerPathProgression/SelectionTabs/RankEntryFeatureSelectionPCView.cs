using System;
using System.Linq;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Abilities;
using Kingmaker.Code.UI.MVVM.View.Slots;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Careers.Common;
using Kingmaker.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Careers.Common.CareerPathProgression.Items;
using Kingmaker.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Careers.RankEntry;
using Kingmaker.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Careers.RankEntry.Feature;
using Kingmaker.UI.Sound;
using Kingmaker.UnitLogic.Levelup.Selections;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.VirtualListSystem;
using Owlcat.Runtime.UniRx;
using TMPro;
using UniRx;
using UnityEngine;

namespace Kingmaker.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Careers.PC.CareerPathProgression.SelectionTabs;

public class RankEntryFeatureSelectionPCView : BaseCareerPathSelectionTabPCView<RankEntrySelectionVM>, IUIHighlighter, ISubscriber
{
	private const string ShowUnavailableOnLayer = "Opened";

	private const string ShowUnavailableOffLayer = "Closed";

	[Header("UltimateFeatures")]
	[SerializeField]
	private CharInfoFeatureSimpleBaseView m_UltimateFeaturePCView;

	[Header("Filters")]
	[SerializeField]
	private FeaturesFilterBaseView m_FeaturesFilter;

	[SerializeField]
	private OwlcatMultiButton m_ShowUnavailableButton;

	[SerializeField]
	private OwlcatMultiButton m_GroupByTypeButton;

	[SerializeField]
	private TextMeshProUGUI m_GroupByTypeButtonText;

	[SerializeField]
	private OwlcatMultiButton m_GroupBySourceButton;

	[SerializeField]
	private TextMeshProUGUI m_GroupBySourceButtonText;

	[SerializeField]
	private OwlcatMultiButton m_FavouriteGroupingButton;

	[SerializeField]
	private TextMeshProUGUI m_NoFeaturesText;

	[Header("Search")]
	[SerializeField]
	private ItemsFilterSearchPCView m_SearchView;

	[Header("Selector")]
	[SerializeField]
	private VirtualListVertical m_VirtualList;

	[Header("Elements")]
	[SerializeField]
	private SeparatorElementView m_SeparatorElementView;

	[SerializeField]
	private RankEntryStatItemCommonView m_RankEntryStatItemCommonView;

	[SerializeField]
	private RankEntryFeatureItemCommonView m_RankEntryFeatureItemCommonView;

	[SerializeField]
	private RankEntryUltimateFeatureUpgradeItemCommonView m_RankEntryUltimateFeatureUpgradeItemCommonView;

	[SerializeField]
	private AvailableTalentsDropDownCommonView m_AvailableTalentsDropDown;

	[SerializeField]
	private RankEntryDescriptionView m_RankEntryDescriptionView;

	private Action<bool> m_ReturnAction;

	private IDisposable m_HintsDisposables;

	private readonly ReactiveCollection<VirtualListElementVMBase> m_VMCollection = new ReactiveCollection<VirtualListElementVMBase>();

	RectTransform IUIHighlighter.RectTransform => RectTransform;

	public override void Initialize()
	{
		base.Initialize();
		m_VirtualList.Initialize(new VirtualListElementTemplate<RankEntrySelectionFeatureVM>(m_RankEntryFeatureItemCommonView, 0), new VirtualListElementTemplate<RankEntrySelectionFeatureVM>(m_RankEntryUltimateFeatureUpgradeItemCommonView, 1), new VirtualListElementTemplate<RankEntrySelectionStatVM>(m_RankEntryStatItemCommonView, 0), new VirtualListElementTemplate<SeparatorElementVM>(m_SeparatorElementView), new VirtualListElementTemplate<AvailableTalentsDropDownVM>(m_AvailableTalentsDropDown), new VirtualListElementTemplate<RankEntryDescriptionVM>(m_RankEntryDescriptionView));
		m_FeaturesFilter.Or(null)?.Initialize();
		m_SearchView.Or(null)?.Initialize();
	}

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		m_UltimateFeaturePCView.SetActiveState(base.ViewModel.UltimateFeature != null);
		m_UltimateFeaturePCView.Bind(base.ViewModel.UltimateFeature);
		AddDisposable(base.ViewModel.EntryState.Subscribe(delegate
		{
			SetHeader(UIStrings.Instance.CharacterSheet.GetFeatureGroupHint(base.ViewModel.FeatureGroup, base.ViewModel.CanChangeSelection));
		}));
		AddDisposable(m_VirtualList.Subscribe(m_VMCollection));
		m_FeaturesFilter.Or(null)?.Bind(base.ViewModel.FeaturesFilterVM);
		m_ShowUnavailableButton.gameObject.SetActive(!base.ViewModel.IsShipContext);
		if (base.ViewModel.IsShipContext)
		{
			m_FeaturesFilter.gameObject.SetActive(base.ViewModel.FeaturesFilterVM != null);
			m_GroupByTypeButton.gameObject.SetActive(value: false);
			m_GroupBySourceButton.gameObject.SetActive(value: false);
			if (m_FavouriteGroupingButton != null)
			{
				m_FavouriteGroupingButton.gameObject.SetActive(value: false);
			}
		}
		else
		{
			m_FeaturesFilter.gameObject.SetActive(value: false);
			m_GroupByTypeButton.gameObject.SetActive(value: true);
			m_GroupBySourceButton.gameObject.SetActive(value: true);
			if (m_FavouriteGroupingButton != null)
			{
				m_FavouriteGroupingButton.gameObject.SetActive(value: true);
			}
			m_GroupByTypeButtonText.text = UIStrings.Instance.CharGen.OrderByType;
			m_GroupBySourceButtonText.text = UIStrings.Instance.CharGen.OrderBySource;
			AddDisposable(ObservableExtensions.Subscribe(m_GroupByTypeButton.OnLeftClickAsObservable(), delegate
			{
				base.ViewModel.SetGroupingMode(FeatureGroupingMode.ByType);
			}));
			AddDisposable(ObservableExtensions.Subscribe(m_GroupBySourceButton.OnLeftClickAsObservable(), delegate
			{
				base.ViewModel.SetGroupingMode(FeatureGroupingMode.BySource);
			}));
			if (m_FavouriteGroupingButton != null)
			{
				AddDisposable(ObservableExtensions.Subscribe(m_FavouriteGroupingButton.OnLeftClickAsObservable(), delegate
				{
					base.ViewModel.ToggleFavouritesMode();
				}));
				AddDisposable(m_FavouriteGroupingButton.SetHint(UIStrings.Instance.InventoryScreen.FavoriteCategory));
			}
			UpdateShowUnavailableButton();
			AddDisposable(ObservableExtensions.Subscribe(m_ShowUnavailableButton.OnLeftClickAsObservable(), delegate
			{
				base.ViewModel.ToggleShowUnavailableFeatures();
				UpdateShowUnavailableButton();
			}));
			AddDisposable(base.ViewModel.GroupingMode.Subscribe(delegate(FeatureGroupingMode mode)
			{
				m_GroupByTypeButton.SetActiveLayer((mode == FeatureGroupingMode.ByType) ? "On" : "Off");
				m_GroupBySourceButton.SetActiveLayer((mode == FeatureGroupingMode.BySource) ? "On" : "Off");
				if (m_FavouriteGroupingButton != null)
				{
					m_FavouriteGroupingButton.SetActiveLayer((mode == FeatureGroupingMode.Favourites) ? "On" : "Off");
				}
			}));
		}
		bool showSearch = base.ViewModel.ShowSearch;
		if (showSearch)
		{
			base.ViewModel.SearchText.Value = string.Empty;
			m_SearchView.Or(null)?.Bind(base.ViewModel.SearchVM);
		}
		m_SearchView.Or(null)?.gameObject.SetActive(showSearch);
		AddDisposable(ObservableExtensions.Subscribe(base.ViewModel.OnFilterChange, delegate
		{
			UpdateCollection();
		}));
		if (base.ViewModel.SelectedFeature.Value != null)
		{
			m_VirtualList.ScrollController.ForceScrollToElement(base.ViewModel.SelectedFeature.Value);
		}
		SetNextButtonLabel(UIStrings.Instance.CharGen.Next);
		SetBackButtonLabel(UIStrings.Instance.CharGen.Back);
		SetFinishButtonLabel(UIStrings.Instance.Tutorial.Complete);
		SetButtonSound(UISounds.ButtonSoundsEnum.LevelupNextPress);
		AddDisposable(base.ViewModel.CareerPathVM.CanCommit.Subscribe(base.SetFinishInteractable));
		AddDisposable(base.ViewModel.CareerPathVM.CanCommit.CombineLatest(base.ViewModel.CareerPathVM.PointerItem, (bool canCommit, IRankEntrySelectItem pointerItem) => canCommit && pointerItem == null).Subscribe(delegate(bool value)
		{
			base.CanCommit = value;
			SetFinishInteractable(value);
		}));
		AddDisposable(base.ViewModel.CareerPathVM.ReadOnly.Subscribe(delegate(bool ro)
		{
			SetButtonVisibility(!ro);
		}));
		SetupNoFeaturesText();
		UpdateCollection();
		AddDisposable(EventBus.Subscribe(this));
		TextHelper.AppendTexts(m_NoFeaturesText);
	}

	protected override void DestroyViewImplementation()
	{
		base.DestroyViewImplementation();
		if (base.ViewModel.CareerPathVM.CanCommit.Value)
		{
			SetButtonVisibility(value: false);
		}
		else
		{
			UpdateState();
		}
		m_VMCollection.Clear();
		m_FeaturesFilter.Or(null)?.Unbind();
		m_SearchView.Or(null)?.Unbind();
		m_HintsDisposables?.Dispose();
		m_HighlightButton.Or(null)?.gameObject.SetActive(value: false);
		m_FeaturesFilter.gameObject.SetActive(value: false);
		m_ShowUnavailableButton.gameObject.SetActive(value: false);
		m_GroupByTypeButton.gameObject.SetActive(value: false);
		m_GroupBySourceButton.gameObject.SetActive(value: false);
		if (m_FavouriteGroupingButton != null)
		{
			m_FavouriteGroupingButton.gameObject.SetActive(value: false);
		}
		m_SearchView.Or(null)?.gameObject.SetActive(value: false);
	}

	private void UpdateCollection()
	{
		m_VMCollection.Clear();
		foreach (VirtualListElementVMBase filteredGroup in base.ViewModel.FilteredGroupList)
		{
			m_VMCollection.Add(filteredGroup);
		}
		m_NoFeaturesText.gameObject.SetActive(!Enumerable.Any(base.ViewModel.FilteredGroupList));
	}

	public override void UpdateState()
	{
		bool flag = base.ViewModel.CanSelect() && base.ViewModel.SelectionMadeAndValid && base.ViewModel.CareerPathVM.LastEntryToUpgrade != base.ViewModel;
		SetNextButtonInteractable(flag);
		m_HighlightButton.Or(null)?.gameObject.SetActive(!flag);
		bool backButtonInteractable = base.ViewModel.CareerPathVM.FirstEntryToUpgrade != base.ViewModel;
		SetBackButtonInteractable(backButtonInteractable);
		HintText.Value = GetHintText();
	}

	private string GetHintText()
	{
		if (base.ViewModel.SelectionMadeAndValid)
		{
			return string.Empty;
		}
		return UIStrings.Instance.CharacterSheet.SelectFeatureButtonHint.Text;
	}

	protected override void HandleClickNext()
	{
		if (base.ViewModel.CareerPathVM.CanCommit.Value && base.ViewModel.CareerPathVM.LastEntryToUpgrade == base.ViewModel)
		{
			base.ViewModel.CareerPathVM.SetRankEntry(null);
		}
		else
		{
			base.ViewModel.CareerPathVM.SelectNextItem();
		}
	}

	protected override void HandleClickBack()
	{
		base.ViewModel.CareerPathVM.SelectPreviousItem();
	}

	protected override void HandleClickFinish()
	{
		base.ViewModel.CareerPathVM.Commit();
	}

	private void SetupNoFeaturesText()
	{
		if (base.ViewModel.HasFeatures)
		{
			m_NoFeaturesText.text = UIStrings.Instance.CharacterSheet.NoFeaturesInFilter;
			return;
		}
		string text = base.ViewModel.FeatureGroup switch
		{
			FeatureGroup.FirstCareerTalent => UIStrings.Instance.CharacterSheet.AscensionFirstCareerTalentFeatureGroupDescription, 
			FeatureGroup.FirstCareerAbility => UIStrings.Instance.CharacterSheet.AscensionFirstCareerAbilityFeatureGroupDescription, 
			FeatureGroup.SecondCareerTalent => UIStrings.Instance.CharacterSheet.AscensionSecondCareerTalentFeatureGroupDescription, 
			FeatureGroup.SecondCareerAbility => UIStrings.Instance.CharacterSheet.AscensionSecondCareerAbilityFeatureGroupDescription, 
			FeatureGroup.FirstOrSecondCareerTalent => UIStrings.Instance.CharacterSheet.AscensionFirstOrSecondCareerTalentFeatureGroupDescription, 
			FeatureGroup.FirstOrSecondCareerAbility => UIStrings.Instance.CharacterSheet.AscensionFirstOrSecondCareerAbilityFeatureGroupDescription, 
			_ => UIStrings.Instance.CharacterSheet.NoFeaturesInFilter, 
		};
		m_NoFeaturesText.text = text;
	}

	public void StartHighlight(string key)
	{
	}

	public void StopHighlight(string key)
	{
	}

	public void Highlight(string key)
	{
	}

	public void HighlightOnce(string key)
	{
		if (m_VMCollection == null)
		{
			return;
		}
		int itemId = m_VMCollection.FindIndex((VirtualListElementVMBase vm) => (vm as RankEntrySelectionFeatureVM)?.Feature.AssetGuid == key);
		if (itemId < 0)
		{
			if (base.ViewModel.ContainsFeature(key) && !Game.Instance.Player.UISettings.ShowUnavailableFeatures)
			{
				base.ViewModel.ToggleShowUnavailableFeatures();
				UpdateShowUnavailableButton();
				HighlightOnce(key);
			}
			return;
		}
		m_VirtualList.ScrollController.ForceScrollToElement(m_VMCollection.ElementAt(itemId));
		DelayedInvoker.InvokeInFrames(delegate
		{
			(m_VirtualList.Elements.ElementAt(itemId).View as RankEntryFeatureItemCommonView)?.StartHighlight(key);
			EventBus.RaiseEvent(delegate(IUIHighlighter h)
			{
				h.StopHighlight(key);
			});
		}, 1);
	}

	private void UpdateShowUnavailableButton()
	{
		bool showUnavailableFeatures = Game.Instance.Player.UISettings.ShowUnavailableFeatures;
		m_ShowUnavailableButton.SetActiveLayer(showUnavailableFeatures ? "Opened" : "Closed");
		m_HintsDisposables?.Dispose();
		string text = (showUnavailableFeatures ? UIStrings.Instance.CharacterSheet.HideUnavailableFeaturesHint : UIStrings.Instance.CharacterSheet.ShowUnavailableFeaturesHint);
		m_HintsDisposables = m_ShowUnavailableButton.SetHint(text);
	}
}
