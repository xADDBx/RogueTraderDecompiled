using System;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.GameCommands;
using Kingmaker.GameModes;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.Common;
using Kingmaker.UI.MVVM.VM.Exploration;
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;

public class ProcessionalScanVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IProcessionalMapScanHandler, ISubscriber<ProcessionalMapObjectEntity>, ISubscriber, IProcessionalMapNodeNameHandler, IGameModeHandler
{
	public readonly ReactiveProperty<string> Title = new ReactiveProperty<string>();

	public readonly BoolReactiveProperty IsScanned = new BoolReactiveProperty();

	public readonly BoolReactiveProperty IsLockedForDialog = new BoolReactiveProperty();

	public readonly ProcessionalPointOfInterestListVM PointsVM;

	public readonly ExplorationSpaceResourcesVM ResourcesVM;

	private readonly Action m_CloseAction;

	private readonly ProcessionalMapObjectEntity m_MapObject;

	public ProcessionalScanVM(Action closeAction)
	{
		m_CloseAction = closeAction;
		m_MapObject = Game.Instance.ProcessionalMapController.SavedCurrentMapObject;
		Title.Value = m_MapObject?.DisplayName;
		IsScanned.Value = m_MapObject?.IsScanned ?? false;
		IsLockedForDialog.Value = Game.Instance.CurrentMode == GameModeType.Dialog;
		AddDisposable(PointsVM = new ProcessionalPointOfInterestListVM(m_MapObject));
		AddDisposable(ResourcesVM = new ExplorationSpaceResourcesVM());
		AddDisposable(EventBus.Subscribe(this));
		EventBus.RaiseEvent(delegate(IProcessionalScanScreenStateHandler h)
		{
			h.HandleProcessionalScanScreenStateChanged(isOpen: true);
		});
	}

	protected override void DisposeImplementation()
	{
		EventBus.RaiseEvent(delegate(IProcessionalScanScreenStateHandler h)
		{
			h.HandleProcessionalScanScreenStateChanged(isOpen: false);
		});
	}

	public void FinishScan()
	{
		if (m_MapObject == null || m_MapObject.IsScanned)
		{
			ShowPoints();
		}
		else if (UINetUtility.IsControlMainCharacterWithWarning())
		{
			Game.Instance.GameCommandQueue.ScanProcessionalMapObject(m_MapObject);
		}
	}

	public void ShowPoints()
	{
		PointsVM.Show();
	}

	void IProcessionalMapScanHandler.HandleProcessionalMapObjectScanned()
	{
		IsScanned.Value = true;
		ShowPoints();
	}

	void IProcessionalMapNodeNameHandler.HandleProcessionalMapNodeNameChanged()
	{
		Title.Value = m_MapObject?.DisplayName;
	}

	void IGameModeHandler.OnGameModeStart(GameModeType gameMode)
	{
		IsLockedForDialog.Value = gameMode == GameModeType.Dialog;
	}

	void IGameModeHandler.OnGameModeStop(GameModeType gameMode)
	{
		if (gameMode == GameModeType.Dialog)
		{
			IsLockedForDialog.Value = false;
		}
	}

	public void Close()
	{
		m_CloseAction?.Invoke();
	}
}
