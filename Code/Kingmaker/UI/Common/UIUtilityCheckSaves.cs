using System;
using System.Collections;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.MessageBox;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameInfo;
using Kingmaker.Stores;
using UnityEngine;

namespace Kingmaker.UI.Common;

public class UIUtilityCheckSaves
{
	public static IEnumerator WaitForSaveUpdated(Action finishAction, bool waitForDlc = false)
	{
		while (!Game.Instance.SaveManager.AreSavesUpToDate)
		{
			PFLog.UI.Log("[WaitForSaveUpdated] waiting for saves...");
			yield return null;
		}
		if (waitForDlc)
		{
			yield return WaitForDlcStatusesReceived();
		}
		finishAction();
	}

	public static IEnumerator WaitForDlcStatusesReceived()
	{
		float startTime = Time.realtimeSinceStartup;
		while (StoreManager.IsEgsDlcStatusAwaiting)
		{
			PFLog.UI.Log("[WaitForSaveUpdated] waiting for dlc...");
			if (Time.realtimeSinceStartup - startTime > 5f)
			{
				PFLog.UI.Log("[WaitForSaveUpdated] timed out while waiting for dlc.");
				break;
			}
			yield return null;
		}
	}

	[CanBeNull]
	public static string GetModdedSaveWarning([CanBeNull] SaveInfo save)
	{
		if (save == null)
		{
			return null;
		}
		GameMetaData gameMetaData = save.ReadGameMetaData();
		if (gameMetaData == null || !gameMetaData.Mod)
		{
			return null;
		}
		if (string.Equals(gameMetaData.Version, GameVersion.GetVersion(), StringComparison.Ordinal))
		{
			return null;
		}
		return UIStrings.Instance.SaveLoadTexts.ModdedSaveVersionWarning.Text;
	}

	[CanBeNull]
	public static string GetModdedSaveLoadConfirmText([CanBeNull] SaveInfo save)
	{
		string moddedSaveWarning = GetModdedSaveWarning(save);
		if (moddedSaveWarning != null)
		{
			return moddedSaveWarning + "\n" + UIStrings.Instance.SaveLoadTexts.ModdedSaveLoadQuestion.Text;
		}
		return null;
	}

	public static void ConfirmModdedSaveLoad([CanBeNull] SaveInfo save, [NotNull] Action load)
	{
		string moddedSaveLoadConfirmText = GetModdedSaveLoadConfirmText(save);
		if (moddedSaveLoadConfirmText == null)
		{
			load();
			return;
		}
		UIUtility.ShowMessageBox(moddedSaveLoadConfirmText, DialogMessageBoxBase.BoxType.Dialog, delegate(DialogMessageBoxBase.BoxButton button)
		{
			if (button == DialogMessageBoxBase.BoxButton.Yes)
			{
				load();
			}
		});
	}
}
