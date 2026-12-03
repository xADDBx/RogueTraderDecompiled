using System;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.QuestNotification;
using Kingmaker.Code.UI.MVVM.VM.Space;
using Kingmaker.GameModes;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.Common;
using Kingmaker.View;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;

public class ProcessionalMapBottomHUDVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IGameModeHandler, ISubscriber, INetRoleSetHandler, INetStopPlayingHandler, IAreaHandler, IProcessionalMapTravelStartedHandler, IProcessionalMapCurrentNodeHandler
{
	private const float ShipOnScreenAreaPercent = 35f;

	public readonly ShipHealthAndRepairVM ShipHealthAndRepairVM;

	public readonly ReactiveProperty<bool> IsExitAvailable = new ReactiveProperty<bool>(initialValue: true);

	public readonly ReactiveProperty<bool> HasAccessStarshipInventory = new ReactiveProperty<bool>();

	public readonly BoolReactiveProperty CanFocusOnShip = new BoolReactiveProperty();

	public static string FocusOnShipHint
	{
		get
		{
			string text = Game.Instance?.Player?.PlayerShip?.CharacterName;
			if (string.IsNullOrWhiteSpace(text))
			{
				return UIStrings.Instance.GlobalMap.SetCameraOnVoidship;
			}
			return string.Format(UIStrings.Instance.GlobalMap.SetCameraOnVoidshipWithShipName, text);
		}
	}

	private static bool IsTravelling => ProcessionalMapModel.Current?.IsTravelling ?? false;

	private static bool IsInQuestNotification => QuestNotificatorVM.Instance?.IsShowUp.Value ?? false;

	public ProcessionalMapBottomHUDVM()
	{
		AddDisposable(ShipHealthAndRepairVM = new ShipHealthAndRepairVM());
		RefreshExitAvailable();
		HasAccessStarshipInventory.Value = Game.Instance.Player.CanAccessStarshipInventory;
		AddDisposable(EventBus.Subscribe(this));
		AddDisposable(MainThreadDispatcher.UpdateAsObservable().Subscribe(delegate
		{
			OnUpdate();
		}));
	}

	protected override void DisposeImplementation()
	{
	}

	public void ExitToShip()
	{
		if (!IsTravelling)
		{
			Game.Instance.SectorMapController.JumpToShipArea();
		}
	}

	public void OpenShipCustomization()
	{
		EventBus.RaiseEvent(delegate(INewServiceWindowUIHandler h)
		{
			h.HandleOpenShipCustomization();
		});
	}

	public void FocusOnShip()
	{
		Vector3? vector = ProcessionalMapModel.Current?.ShipPosition;
		if (vector.HasValue && !(CameraRig.Instance == null))
		{
			CameraRig.Instance.ScrollTo(vector.Value);
		}
	}

	private void OnUpdate()
	{
		IProcessionalMapModel current = ProcessionalMapModel.Current;
		Vector3? vector = current?.ShipPosition;
		CanFocusOnShip.Value = vector.HasValue && !current.IsTravelling && !IsInQuestNotification && !UIUtilityGetRect.CheckObjectInRect(vector.Value, 35f, 35f);
	}

	public void OnGameModeStart(GameModeType gameMode)
	{
		HasAccessStarshipInventory.Value = Game.Instance.Player.CanAccessStarshipInventory;
	}

	public void OnGameModeStop(GameModeType gameMode)
	{
		HasAccessStarshipInventory.Value = Game.Instance.Player.CanAccessStarshipInventory;
	}

	public void OnAreaBeginUnloading()
	{
	}

	public void OnAreaDidLoad()
	{
		ForceOpenVoidshipUpgrade.TryOpen();
	}

	public void HandleRoleSet(string entityId)
	{
		RefreshExitAvailable();
	}

	public void HandleStopPlaying()
	{
		RefreshExitAvailable();
	}

	void IProcessionalMapTravelStartedHandler.HandleProcessionalMapTravelStarted()
	{
		RefreshExitAvailable();
	}

	void IProcessionalMapCurrentNodeHandler.HandleProcessionalMapCurrentNodeChanged()
	{
		RefreshExitAvailable();
	}

	private void RefreshExitAvailable()
	{
		IsExitAvailable.Value = UINetUtility.IsControlMainCharacter() && !IsTravelling;
	}
}
