using System.Collections.Generic;
using System.Linq;
using Kingmaker.Code.UI.MVVM.View.ActionBar;
using Kingmaker.Code.UI.MVVM.VM.SurfaceCombat.MomentumAndVeil;
using Kingmaker.UI.Common;
using Kingmaker.UI.Common.Animations;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Utility;
using Owlcat.Runtime.UniRx;
using UniRx;
using UnityEngine;
using UnityEngine.Serialization;

namespace Kingmaker.Code.UI.MVVM.View.SurfaceCombat.MomentumAndVeil;

public abstract class SurfaceMomentumView : ViewBase<SurfaceMomentumVM>
{
	[FormerlySerializedAs("SurfaceMomentumEntityPCView")]
	[SerializeField]
	protected SurfaceMomentumEntityView m_SurfaceMomentumEntityView;

	[SerializeField]
	protected WidgetListMVVM m_HeroicActWidgetList;

	[SerializeField]
	protected WidgetListMVVM m_DesperateMeasureWidgetList;

	[FormerlySerializedAs("m_SlotPCView")]
	[SerializeField]
	private SurfaceActionBarSlotAbilityView m_SlotView;

	[SerializeField]
	private FadeAnimator m_Animator;

	public readonly ReactiveCommand EntriesDrawn = new ReactiveCommand();

	public void Initialize()
	{
		m_Animator.Initialize();
		m_SurfaceMomentumEntityView.Initialize();
		m_Animator.DisappearAnimation();
	}

	protected override void BindViewImplementation()
	{
		AddDisposable(base.ViewModel.IsTurnBasedActive.CombineLatest(base.ViewModel.IsPlayerTurn, base.ViewModel.IsAppropriateGameMode, (bool isTurnBasedActive, bool isPlayerTurn, bool isAppropriateGameMode) => new { isTurnBasedActive, isPlayerTurn, isAppropriateGameMode }).ObserveLastValueOnLateUpdate().Subscribe(value =>
		{
			m_Animator.PlayAnimation(value.isAppropriateGameMode && value.isTurnBasedActive && value.isPlayerTurn);
		}));
		AddDisposable(base.ViewModel.MomentumEntityVM.Subscribe(m_SurfaceMomentumEntityView.Bind));
		AddDisposable(base.ViewModel.UnitChanged.Subscribe(DrawEntries));
		AddDisposable(base.ViewModel.AbilitiesListUpdated.ObserveLastValueOnLateUpdate().Subscribe(DrawEntries));
		DrawEntries();
	}

	protected override void DestroyViewImplementation()
	{
		m_HeroicActWidgetList.Clear();
		m_DesperateMeasureWidgetList.Clear();
		m_Animator.DisappearAnimation();
	}

	private void DrawEntries()
	{
		if (base.ViewModel.Unit == null)
		{
			m_HeroicActWidgetList.Clear();
			m_DesperateMeasureWidgetList.Clear();
		}
		else
		{
			DrawInPlace(m_HeroicActWidgetList, base.ViewModel.HeroicActSlots);
			DrawInPlace(m_DesperateMeasureWidgetList, base.ViewModel.DesperateMeasureSlots);
		}
		EntriesDrawn.Execute();
	}

	private void DrawInPlace(WidgetListMVVM list, IEnumerable<IViewModel> slots)
	{
		list.DrawEntries(slots, m_SlotView, strictMatching: true);
		if (list.Entries == null)
		{
			return;
		}
		foreach (IWidgetView entry in list.Entries)
		{
			if (!list.VisibleEntries.Contains(entry))
			{
				entry.BindWidgetVM(null);
			}
		}
	}

	protected static List<IConsoleNavigationEntity> GetVisibleNavigationEntities(WidgetListMVVM list)
	{
		return list.VisibleEntries.OfType<IConsoleNavigationEntity>().ToList();
	}
}
