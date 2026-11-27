using System;
using System.Collections.Generic;
using Core.Cheats;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameCommands;
using Kingmaker.GameModes;
using Kingmaker.Networking;
using Kingmaker.UI.InputSystems;
using Kingmaker.Utility.BuildModeUtils;
using Kingmaker.Utility.FlagCountable;
using UnityEngine;

namespace Kingmaker.Controllers.Dialog;

public static class DialogRewind
{
	private sealed class LoadWatcher : MonoBehaviour
	{
		private void Update()
		{
			if (!_IsRewinding || !LoadingProcess.Instance.IsLoadingInProcess)
			{
				StopLoadWatcher();
				return;
			}
			CountableFlag isAwaitingUserInput = LoadingProcess.Instance.IsAwaitingUserInput;
			if ((bool)isAwaitingUserInput)
			{
				isAwaitingUserInput.Release();
			}
		}
	}

	public const string BindingName = "DialogRewind";

	private const string SlotName = "DialogRewind";

	private const string EnabledPrefsKey = "Kingmaker.DialogRewind.Enabled";

	private const string LogPrefix = "DialogRewind: ";

	private static readonly List<DialogData> _QueuedDuringSnapshot = new List<DialogData>();

	private static readonly HashSet<DialogData> _CutsceneOwnedRequests = new HashSet<DialogData>();

	private static DialogData _Snapshot;

	private static bool _SnapshotFromCutscene;

	private static string _SnapshotGameId;

	private static BlueprintDialog _SkipSnapshotFor;

	private static bool _SnapshotPending;

	private static bool _IsRewinding;

	private static string _SlotSaveId;

	private static GameObject _LoadWatcher;

	[Cheat(Name = "dialog_rewind_enabled", Description = "Snapshot save at every top-level dialog start; dialog_rewind (Ctrl+Alt+Shift+R) rolls the game back to it and restarts the dialog.", Category = "Dialogs")]
	public static bool Enabled
	{
		get
		{
			return PlayerPrefs.GetInt("Kingmaker.DialogRewind.Enabled", 0) == 1;
		}
		set
		{
			PlayerPrefs.SetInt("Kingmaker.DialogRewind.Enabled", value ? 1 : 0);
			PlayerPrefs.Save();
		}
	}

	private static bool IsAvailable
	{
		get
		{
			if (BuildModeUtility.CheatsEnabled && Enabled && !NetworkingManager.IsActive)
			{
				return !PhotonManager.Lobby.IsActive;
			}
			return false;
		}
	}

	public static void RegisterCommands(KeyboardAccess keyboard)
	{
		if (BuildModeUtility.CheatsEnabled)
		{
			keyboard.Bind("DialogRewind", Rewind);
		}
	}

	internal static void MarkCutsceneOwned(DialogData data)
	{
		if (IsAvailable)
		{
			_CutsceneOwnedRequests.Add(data);
		}
	}

	internal static bool TryDeferForSnapshot(DialogData scheduled)
	{
		BlueprintDialog dialog = scheduled.Dialog;
		bool snapshotFromCutscene = _CutsceneOwnedRequests.Remove(scheduled);
		if (_SkipSnapshotFor != null && _SkipSnapshotFor == dialog)
		{
			_SkipSnapshotFor = null;
			return false;
		}
		LoadingProcess instance = LoadingProcess.Instance;
		if (_IsRewinding && !instance.IsLoadingInProcess)
		{
			_IsRewinding = false;
		}
		if (!IsAvailable || _IsRewinding)
		{
			return false;
		}
		Game instance2 = Game.Instance;
		if (instance2.IsModeActive(GameModeType.Dialog) || instance2.DialogController.Dialog != null)
		{
			return false;
		}
		if (_SnapshotPending)
		{
			if (instance.IsLoadingInProcess)
			{
				_QueuedDuringSnapshot.Add(scheduled);
				return true;
			}
			PFLog.SmartConsole.Error("DialogRewind: the previous snapshot save never finished");
			_SnapshotPending = false;
			ReplayQueuedDuringSnapshot();
		}
		if (instance.IsLoadingInProcess)
		{
			PFLog.SmartConsole.Warning("DialogRewind: " + $"no snapshot for {dialog}: a loading process is running");
			return false;
		}
		if (!dialog.Conditions.Check() || !instance2.SaveManager.IsSaveAllowed(SaveInfo.SaveType.Bugreport))
		{
			return false;
		}
		_Snapshot = scheduled;
		_SnapshotFromCutscene = snapshotFromCutscene;
		_SnapshotGameId = instance2.Player.GameId;
		_SkipSnapshotFor = dialog;
		_SnapshotPending = true;
		DateTime requestTime = DateTime.Now;
		instance2.SaveGame(GetOrCreateSlot(), delegate
		{
			OnSnapshotSaved(scheduled, requestTime);
		});
		PFLog.SmartConsole.Log("DialogRewind: " + $"snapshot for {dialog}");
		return true;
	}

	[Cheat(Name = "dialog_rewind", Description = "Loads the dialog rewind snapshot and restarts its dialog from the first cue (needs dialog_rewind_enabled).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Dialogs")]
	public static void Rewind()
	{
		if (!IsAvailable)
		{
			PFLog.SmartConsole.Warning("DialogRewind: disabled (dialog_rewind_enabled) or unavailable in coop");
		}
		else
		{
			if (LoadingProcess.Instance.IsLoadingInProcess)
			{
				return;
			}
			SaveInfo saveInfo = ((_Snapshot != null) ? FindSlot() : null);
			if (saveInfo == null)
			{
				PFLog.SmartConsole.Warning("DialogRewind: no snapshot yet: start a dialog first");
				return;
			}
			if (Game.Instance.Player.GameId != _SnapshotGameId)
			{
				PFLog.SmartConsole.Warning("DialogRewind: snapshot is from another playthrough");
				return;
			}
			DialogData data = _Snapshot;
			bool fromCutscene = _SnapshotFromCutscene;
			_SkipSnapshotFor = data.Dialog;
			_IsRewinding = true;
			StartLoadWatcher();
			PFLog.SmartConsole.Log("DialogRewind: " + $"rewinding to {data.Dialog}");
			Game.Instance.LoadGame(saveInfo, delegate
			{
				RestartAfterLoad(data, fromCutscene);
			});
		}
	}

	private static void OnSnapshotSaved(DialogData scheduled, DateTime requestTime)
	{
		_SnapshotPending = false;
		SaveInfo saveInfo = FindSlot();
		if (saveInfo == null || saveInfo.SystemSaveTime < requestTime)
		{
			PFLog.SmartConsole.Error("DialogRewind: " + $"snapshot for {scheduled.Dialog} was not written");
			_Snapshot = null;
		}
		else
		{
			_SlotSaveId = saveInfo.SaveId;
		}
		Game.Instance.DialogController.StartDialog(scheduled);
		ReplayQueuedDuringSnapshot();
	}

	private static void ReplayQueuedDuringSnapshot()
	{
		DialogController dialogController = Game.Instance.DialogController;
		foreach (DialogData item in _QueuedDuringSnapshot)
		{
			dialogController.StartDialog(item);
		}
		_QueuedDuringSnapshot.Clear();
	}

	private static void RestartAfterLoad(DialogData data, bool fromCutscene)
	{
		_IsRewinding = false;
		StopLoadWatcher();
		if (!fromCutscene)
		{
			Game instance = Game.Instance;
			if (instance.DialogController.Dialog == null && !instance.GameCommandQueue.ContainsCommand<StartScheduledDialogCommand>())
			{
				instance.DialogController.StartDialog(data);
			}
		}
	}

	private static SaveInfo FindSlot()
	{
		SaveManager saveManager = Game.Instance.SaveManager;
		saveManager.UpdateSaveListIfNeeded();
		SaveInfo saveInfo = null;
		foreach (SaveInfo item in saveManager)
		{
			if (_SlotSaveId != null && item.SaveId == _SlotSaveId)
			{
				return item;
			}
			if (saveInfo == null && item.Name == "DialogRewind")
			{
				saveInfo = item;
			}
		}
		return saveInfo;
	}

	private static SaveInfo GetOrCreateSlot()
	{
		SaveInfo obj = FindSlot() ?? Game.Instance.SaveManager.CreateNewSave("DialogRewind");
		obj.Type = SaveInfo.SaveType.Bugreport;
		return obj;
	}

	private static void StartLoadWatcher()
	{
		if (!(_LoadWatcher != null))
		{
			_LoadWatcher = new GameObject("[DialogRewindLoadWatcher]");
			UnityEngine.Object.DontDestroyOnLoad(_LoadWatcher);
			_LoadWatcher.AddComponent<LoadWatcher>();
		}
	}

	private static void StopLoadWatcher()
	{
		if (_LoadWatcher != null)
		{
			UnityEngine.Object.Destroy(_LoadWatcher);
		}
		_LoadWatcher = null;
	}
}
