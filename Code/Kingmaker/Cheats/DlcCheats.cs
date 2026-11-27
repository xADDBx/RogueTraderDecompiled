using Core.Cheats;
using Kingmaker.DLC;
using Kingmaker.Stores;
using Kingmaker.Stores.DlcInterfaces;

namespace Kingmaker.Cheats;

internal static class DlcCheats
{
	[Cheat(Name = "refresh_all_dlc_statuses", Description = "Refreshes the store status of all DLCs.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void RefreshAllDLCStatuses()
	{
		StoreManager.RefreshAllDLCStatuses();
	}

	[Cheat(Name = "set_dlc_available", Description = "Cheats the given DLC to Available (errors if already available).", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void SetDlcAvailable(BlueprintDlc dlc)
	{
		StoreManager.RefreshAllDLCStatuses();
		if (dlc.IsAvailable)
		{
			PFLog.Default.Error($"Can not set {dlc} status cause it is already IsAvailable=true");
			return;
		}
		DlcStoreCheat.AvailableDlc(dlc);
		StoreManager.RefreshAllDLCStatuses();
	}

	[Cheat(Name = "set_dlc_unavailable", Description = "Cheats the given DLC to Unavailable (errors if already unavailable).", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void SetDlcUnAvailable(BlueprintDlc dlc)
	{
		StoreManager.RefreshAllDLCStatuses();
		if (!dlc.IsAvailable)
		{
			PFLog.Default.Error($"Can not set {dlc} status cause it is already IsAvailable=false");
			return;
		}
		DlcStoreCheat.UnAvailableDlc(dlc);
		StoreManager.RefreshAllDLCStatuses();
	}

	[Cheat(Name = "set_dlc_enabled", Description = "Enables the given DLC.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void SetDlcEnabled(BlueprintDlc dlc)
	{
		SetDlcStatus(dlc, isEnabled: true);
	}

	[Cheat(Name = "set_dlc_disabled", Description = "Disables the given DLC.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void SetDlcDisabled(BlueprintDlc dlc)
	{
		SetDlcStatus(dlc, isEnabled: false);
	}

	[Cheat(Name = "check_dlc_status", Description = "Logs the given DLC's purchase/download/mount/enabled status.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static string CheckDlcStatus(BlueprintDlc dlc)
	{
		string dlcStatus = GetDlcStatus(dlc);
		PFLog.Default.Log(dlcStatus);
		return dlcStatus;
	}

	[Cheat(Name = "check_all_dlc_statuses", Description = "Logs the status of every DLC.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void CheckAllDlcStatuses()
	{
		foreach (IBlueprintDlc dlc in Game.Instance.BlueprintRoot.DlcSettings.Dlcs)
		{
			CheckDlcStatus(dlc as BlueprintDlc);
		}
	}

	[Cheat(Name = "set_all_dlc_enabled", Description = "Enables all DLCs.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void SetAllDlcEnabled()
	{
		foreach (IBlueprintDlc dlc in Game.Instance.BlueprintRoot.DlcSettings.Dlcs)
		{
			SetDlcEnabled(dlc as BlueprintDlc);
		}
	}

	[Cheat(Name = "set_all_dlc_disabled", Description = "Disables all DLCs.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void SetAllDlcDisabled()
	{
		foreach (IBlueprintDlc dlc in Game.Instance.BlueprintRoot.DlcSettings.Dlcs)
		{
			SetDlcDisabled(dlc as BlueprintDlc);
		}
	}

	private static string GetDlcStatus(BlueprintDlc dlc)
	{
		IDLCStatus iDLCStatus = StoreManager.DLCCache.Get(dlc);
		if (iDLCStatus == null)
		{
			return $"Dlc {dlc} status is null";
		}
		return $"Dlc {dlc} status is Purchased={iDLCStatus.Purchased}, DownloadState={iDLCStatus.DownloadState}, IsMounted={iDLCStatus.IsMounted}, IsEnabled={dlc.IsEnabled}";
	}

	private static void SetDlcStatus(BlueprintDlc dlc, bool isEnabled)
	{
		StoreManager.RefreshAllDLCStatuses();
		if (dlc.IsEnabled == isEnabled)
		{
			PFLog.Default.Error($"Can not set {dlc} status cause it is already IsEnabled={isEnabled}");
			return;
		}
		if (isEnabled)
		{
			DlcStoreCheat.EnableDlc(dlc);
		}
		else
		{
			DlcStoreCheat.DisableDlc(dlc);
		}
		StoreManager.RefreshAllDLCStatuses();
	}
}
