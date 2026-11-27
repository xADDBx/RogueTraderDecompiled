using System;
using System.Collections.Generic;
using Kingmaker.GameCommands;
using Kingmaker.Globalmap.Blueprints;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.Common;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Utility;

namespace Kingmaker.Code.UI.MVVM.VM.Transition;

public class TransitionVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IAreaTransitionHandler, ISubscriber, IScreenUIHandler
{
	public readonly BlueprintMultiEntrance.BlueprintMultiEntranceMap Map;

	public readonly string Name;

	public readonly List<TransitionEntryVM> EntryVms = new List<TransitionEntryVM>();

	public readonly AutoDisposingList<TransitionLegendButtonVM> ObjectsList = new AutoDisposingList<TransitionLegendButtonVM>();

	private readonly Action m_Close;

	private readonly TransitionEntryVM m_KoronusEntryVm;

	private static readonly Action _EmptyAction = delegate
	{
	};

	public TransitionVM(BlueprintMultiEntrance entrance, Action close)
	{
		m_Close = close;
		Map = entrance.Map;
		Name = entrance.Name;
		entrance.Entries.ForEach(delegate(BlueprintMultiEntranceEntry e)
		{
			EntryVms.Add(new TransitionEntryVM(e, Close));
		});
		if (entrance.NeedKoronusEntry)
		{
			m_KoronusEntryVm = new TransitionEntryVM(entrance.KoronusEntryName, entrance.OnGlobalMap, entrance.IsKoronusEntryAvailable, Close);
		}
		AddDisposable(EventBus.Subscribe(this));
	}

	protected override void DisposeImplementation()
	{
		EntryVms.ForEach(delegate(TransitionEntryVM vm)
		{
			vm.Dispose();
		});
		EntryVms.Clear();
		m_KoronusEntryVm?.Dispose();
		ObjectsList.Clear();
	}

	public void AddObjectsInfo(List<Action> hoverAction, List<Action> unHoverAction)
	{
		ObjectsList.Clear();
		for (int i = 0; i < EntryVms.Count; i++)
		{
			ObjectsList.Add(new TransitionLegendButtonVM(EntryVms[i], hoverAction[i], unHoverAction[i]));
		}
		if (m_KoronusEntryVm != null)
		{
			ObjectsList.Add(new TransitionLegendButtonVM(m_KoronusEntryVm, _EmptyAction, _EmptyAction));
		}
	}

	public void EnterLocation()
	{
		ObjectsList.FirstOrDefault((TransitionLegendButtonVM o) => o.IsHover.Value)?.OnClick();
	}

	public void Close()
	{
		bool flag = Game.Instance.CurrentlyLoadedArea.IsShipArea || (Game.Instance.LoadedAreaState?.Settings.CapitalPartyMode).Value;
		if (!flag || UINetUtility.IsControlMainCharacterWithWarning())
		{
			Game.Instance.GameCommandQueue.CloseScreen(IScreenUIHandler.ScreenType.Transition, flag);
		}
	}

	void IScreenUIHandler.CloseScreen(IScreenUIHandler.ScreenType screen)
	{
		m_Close?.Invoke();
	}

	void IAreaTransitionHandler.HandleAreaTransition()
	{
		m_Close?.Invoke();
	}
}
