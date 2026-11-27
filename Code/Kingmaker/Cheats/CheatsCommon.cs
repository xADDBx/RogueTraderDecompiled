using System;
using System.Collections.Generic;
using Core.Cheats;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.MessageBox;
using Kingmaker.Controllers.Dialog;
using Kingmaker.Designers;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Items;
using Kingmaker.Localization;
using Kingmaker.Localization.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.Settings;
using Kingmaker.UI.Common;
using Kingmaker.UI.InputSystems;
using Kingmaker.UI.Models.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Kingmaker.Utility.BuildModeUtils;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View.MapObjects;
using Kingmaker.Visual.Particles;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.Visual.Effects.ParticleSumEmitter;
using Owlcat.Runtime.Visual.Effects.WeatherSystem;
using UnityEngine;
using UnityHeapEx;

namespace Kingmaker.Cheats;

public class CheatsCommon
{
	public class CheatedDice : IGlobalRulebookHandler<RuleRollDice>, IRulebookHandler<RuleRollDice>, ISubscriber, IGlobalRulebookSubscriber
	{
		public static readonly CheatedDice Singletone = new CheatedDice();

		public int Additive;

		private bool m_IsSubscribed;

		public void OnEventAboutToTrigger(RuleRollDice evt)
		{
		}

		public void OnEventDidTrigger(RuleRollDice evt)
		{
			if (evt.Initiator.IsPlayerFaction && !evt.ResultOverride.HasValue)
			{
				evt.Override(Additive);
			}
		}

		public void Subscribe()
		{
			if (!m_IsSubscribed)
			{
				EventBus.Subscribe(Singletone);
				m_IsSubscribed = true;
			}
		}

		public void Unsubscribe()
		{
			if (m_IsSubscribed)
			{
				EventBus.Unsubscribe(Singletone);
				m_IsSubscribed = false;
			}
		}
	}

	private static bool s_HudHidden;

	private static Canvas[] s_HiddenCanvases;

	private static int s_Grade = 1;

	private static readonly int[] Grades = new int[3] { -999, 0, 999 };

	private static readonly System.Random s_Rnd = new System.Random(42);

	[Cheat(Name = "random_enc", Description = "When false, random encounters on the global map are disabled.", Category = "GlobalMap")]
	public static bool RandomEncounters { get; set; } = true;


	[Cheat(Name = "send_unity_events", Description = "When true, sends Unity analytics events as the shipping game does.", Category = "System")]
	public static bool SendAnalyticEvents { get; set; }

	[Cheat(Name = "ignore_encumbrance", Description = "When true, party encumbrance is always treated as Light.", Category = "Items")]
	public static bool IgnoreEncumbrance { get; set; }

	public static void RegisterCheats(KeyboardAccess keyboard)
	{
		CheatsTransfer.RegisterCommands(keyboard);
		CheatsUnlock.RegisterCommands(keyboard);
		CheatsStats.RegisterCommands();
		CheatsPooling.RegisterCommands(keyboard);
		CheatsTime.RegisterCommands(keyboard);
		CheatsDebug.RegisterCommands(keyboard);
		CheatsItems.RegisterCommands(keyboard);
		CheatsCombat.RegisterCommands(keyboard);
		CheatsSaves.RegisterCommands(keyboard);
		DialogRewind.RegisterCommands(keyboard);
		CheatsRomance.RegisterCheats();
		if (BuildModeUtility.CheatsEnabled)
		{
			keyboard.Bind("Action", delegate
			{
				CheatsHelper.Run("action @mouseover");
			});
			keyboard.Bind("ChecksFail", delegate
			{
				CheatsHelper.Run("checks_fail");
			});
			keyboard.Bind("ChecksSuccess", delegate
			{
				CheatsHelper.Run("checks_success");
			});
			keyboard.Bind("RandomEncounterStatusSwitch", delegate
			{
				CheatsHelper.Run("random_encounter_status_switch");
			});
			keyboard.Bind("StatCoercion", delegate
			{
				CheatsHelper.Run("stat_coercion");
			});
			keyboard.Bind("SwitchHighlightCovers", delegate
			{
				CheatsHelper.Run("switch_highlight_covers");
			});
			keyboard.Bind("ShowDebugBubble", delegate
			{
				CheatsHelper.Run("emperor_open_my_eyes");
			});
			keyboard.Bind("DisableQaAndStacktrace", delegate
			{
				CheatsHelper.Run("qa_mode 0");
				CheatsHelper.Run("spam_stacktrace_detection 0 1 10000000");
			});
			SmartConsole.RegisterCommand("produce_exception", "Throws a test exception (to exercise exception handling).", CheatsDebug.ProduceException);
			SmartConsole.RegisterCommand("gain_xp", "Grants the party the given amount of experience.", GainExperience);
			SmartConsole.RegisterCommand("remove_untyped_ac", "Not implemented (stub): logs a message only.", RemoveUntypedAC);
			SmartConsole.RegisterCommand("set_locale", "Switches the current localization locale (e.g. enGB, ruRU).", SetLocale);
			SmartConsole.RegisterCommand("dumpmem", "Dumps the managed heap (UnityHeapEx) to a file.", delegate
			{
				HeapDump.DoStuff();
			});
			SmartConsole.RegisterCommand("shuffle_party", "Randomly shuffles the party member order (fixed seed).", ShuffleParty);
			SmartConsole.RegisterCommand("reload_area", "Reloads the current area.", delegate
			{
				Game.Instance.ReloadArea();
			});
			SmartConsole.RegisterCommand("force_weather", "Forces a specific weather inclemency type; no argument refreshes the weather system.", ForceWeather);
			SmartConsole.RegisterCommand("change_weather", "Triggers the next scheduled weather change immediately.", ChangeWeather);
			SmartConsole.RegisterCommand("ui_toggle", "Toggles all HUD canvases on/off.", ToggleHUD);
			SmartConsole.RegisterCommand("item_dialog", "Starts the ItemDialog of the first main-character inventory item that has one.", ItemDialog);
			SmartConsole.RegisterCommand("hardware_detect", "Logs the detected hardware config level (Low/Medium/High).", TestHardwareDetect);
			SmartConsole.RegisterCommand("show_titles", "Shows the end-game titles/credits sequence.", ShowTitles);
			SmartConsole.RegisterCommand("show_net", "Raises the net lobby request (opens the multiplayer lobby).", ShowNet);
		}
	}

	private static void ShowNet(string parameters)
	{
		EventBus.RaiseEvent(delegate(INetLobbyRequest h)
		{
			h.HandleNetLobbyRequest();
		});
	}

	private static void ItemDialog(string parameters)
	{
		foreach (ItemEntity item in Game.Instance.Player.MainCharacterEntity.Inventory)
		{
			if (item.Blueprint.ComponentsArray.TryFind((BlueprintComponent x) => x is ItemDialog, out var result) && result is ItemDialog itemDialog)
			{
				itemDialog.StartDialog();
			}
		}
	}

	private static void ToggleHUD(string parameters)
	{
		s_HudHidden = !s_HudHidden;
		if (s_HudHidden)
		{
			s_HiddenCanvases = UnityEngine.Object.FindObjectsOfType<Canvas>();
		}
		Canvas[] array = s_HiddenCanvases;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].gameObject.SetActive(!s_HudHidden);
		}
	}

	private static void ChangeWeather(string parameters)
	{
		Game.Instance.Player.Weather.NextWeatherChange = TimeSpan.MinValue;
	}

	private static void ForceWeather(string parameters)
	{
		InclemencyType? paramEnum = Utilities.GetParamEnum<InclemencyType>(parameters, 1, "Usage: force_weather <inclemency_type>");
		if (paramEnum.HasValue)
		{
			Game.Instance.Player.Weather.CurrentWeather = paramEnum.Value;
			EventBus.RaiseEvent(delegate(IWeatherUpdateHandler h)
			{
				h.OnUpdateWeatherSystem(overrideWeather: true);
			});
		}
		else
		{
			EventBus.RaiseEvent(delegate(IWeatherUpdateHandler h)
			{
				h.OnUpdateWeatherSystem(overrideWeather: false);
			});
		}
	}

	[Cheat(Name = "action", Description = "Runs the cheat TestAction, scoped to the picked target entity when one is given.", Category = "Debug", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ExecuteAction(MechanicEntity target)
	{
		if (target != null)
		{
			using (new MechanicsContext(Game.Instance.DefaultUnit, null, BlueprintRoot.Instance).GetDataScope((TargetWrapper)target))
			{
				BlueprintRoot.Instance.Cheats.TestAction.Run();
				return;
			}
		}
		BlueprintRoot.Instance.Cheats.TestAction.Run();
	}

	[Cheat(Name = "random_encounter_status_switch", Description = "Toggles global-map random encounters on/off.", Category = "GlobalMap", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void RandomEncounterStatusSwitch()
	{
		RandomEncounters = !RandomEncounters;
		string text = "Random encounter is " + (RandomEncounters ? "enabled" : "disabled");
		PFLog.Default.Log(text);
		UIUtility.SendWarning(text);
	}

	[Cheat(Name = "checks_fail", Description = "Steps the cheated player dice one grade toward guaranteed failure (-999).", Category = "Dice", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ChecksFail()
	{
		s_Grade = Math.Max(0, s_Grade - 1);
		SetPlayerDice(Grades[s_Grade]);
	}

	[Cheat(Name = "checks_success", Description = "Steps the cheated player dice one grade toward guaranteed success (+999).", Category = "Dice", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ChecksSuccess()
	{
		s_Grade = Math.Min(Grades.Length - 1, s_Grade + 1);
		SetPlayerDice(Grades[s_Grade]);
	}

	[Cheat(Name = "set_dice", Description = "Overrides player-faction dice rolls with the given additive value (min 1); subscribes the cheated-dice handler.", Category = "Dice", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void SetPlayerDice(int value)
	{
		CheatedDice.Singletone.Subscribe();
		CheatedDice.Singletone.Additive = Math.Max(1, value);
		PFLog.Default.Log("Dice was cheated with " + CheatedDice.Singletone.Additive);
	}

	[Cheat(Name = "release_dice", Description = "Stops overriding dice rolls (unsubscribes the cheated-dice handler).", Category = "Dice", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ReleasePlayerDice()
	{
		CheatedDice.Singletone.Unsubscribe();
	}

	private static void GainExperience(string parameters)
	{
		int? paramInt = Utilities.GetParamInt(parameters, 1, "Can't parse xp amount");
		if (paramInt.HasValue)
		{
			GameHelper.GainExperience(paramInt.Value);
		}
	}

	private static void RemoveUntypedAC(string parameters)
	{
		PFLog.SmartConsole.Log("Not implemented");
	}

	private static void SetLocale(string parameters)
	{
		try
		{
			string paramString = Utilities.GetParamString(parameters, 1, "Locale not specified");
			Locale locale = (Locale)Enum.Parse(typeof(Locale), paramString, ignoreCase: true);
			if (Enum.IsDefined(typeof(Locale), locale))
			{
				LocalizationManager.Instance.CurrentLocale = locale;
			}
		}
		catch (Exception)
		{
		}
	}

	private static SoulMarkDirection? ParseSoulMark(string p, bool logError = true)
	{
		SoulMarkDirection value;
		switch (p)
		{
		case "faith":
			value = SoulMarkDirection.Faith;
			break;
		case "hope":
			value = SoulMarkDirection.Hope;
			break;
		case "corruption":
			value = SoulMarkDirection.Corruption;
			break;
		default:
			if (logError)
			{
				SmartConsole.Print("Can't parse soulmark, use one of these: hope|faith|corruption");
			}
			return null;
		}
		return value;
	}

	[Cheat(Name = "show_soul_marks", Description = "Logs the current Faith, Hope and Corruption soul-mark ranks.", Category = "Progression", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static string ShowSoulMarks()
	{
		SoulMark soulMark = SoulMarkShiftExtension.GetSoulMark(SoulMarkDirection.Faith);
		SoulMark soulMark2 = SoulMarkShiftExtension.GetSoulMark(SoulMarkDirection.Hope);
		SoulMark soulMark3 = SoulMarkShiftExtension.GetSoulMark(SoulMarkDirection.Corruption);
		return "Faith: " + (soulMark?.Rank.ToString() ?? "not available") + ", Hope: " + (soulMark2?.Rank.ToString() ?? "not available") + ", Corruption " + (soulMark3?.Rank.ToString() ?? "not available");
	}

	[Cheat(Name = "shift_soul_mark", Description = "Shifts a soul mark (faith|hope|corruption) by the given value via a dialog answer shift.", Category = "Progression", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ShiftSoulMark(string soulMark, int value)
	{
		SoulMarkDirection? soulMarkDirection = ParseSoulMark(soulMark);
		if (soulMarkDirection.HasValue)
		{
			SoulMarkShift soulMarkShift = new SoulMarkShift
			{
				Direction = soulMarkDirection.Value,
				Value = value
			};
			new BlueprintAnswer
			{
				SoulMarkShift = soulMarkShift
			}.ApplyShiftDialog();
		}
	}

	[Cheat(Name = "change_localization", Description = "Switches the game locale and reloads the UI to apply it (saves settings first).", Category = "System", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ChangeLocalization(Locale locale)
	{
		if (locale == LocalizationManager.Instance.CurrentLocale)
		{
			return;
		}
		SettingsController.Instance.Sync();
		SettingsController.Instance.ConfirmAllTempValues();
		SettingsController.Instance.SaveAll();
		UISettingsRoot.Instance.UIGameMainSettings.LocalizationSetting.SetIndexValueAndConfirm((int)locale);
		bool isMainMenu = Game.Instance.SceneLoader.LoadedUIScene == GameScenes.MainMenu;
		Game.ResetUI(delegate
		{
			EventBus.RaiseEvent(delegate(ISettingsUIHandler h)
			{
				h.HandleOpenSettings(isMainMenu);
			});
		});
	}

	[Cheat(Name = "emperor_open_my_eyes", Description = "Toggles the on-screen debug blueprint-info bubble for objects.", Category = "Debug", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ShowDebugBubble()
	{
		Game.Instance.RootUiContext.IsDebugBlueprintsInformationShow = !Game.Instance.RootUiContext.IsDebugBlueprintsInformationShow;
		if (Game.Instance.RootUiContext.IsDebugBlueprintsInformationShow)
		{
			EventBus.RaiseEvent(delegate(IDebugInformationUIHandler h)
			{
				h.HandleShowDebugBubble();
			});
		}
		else
		{
			EventBus.RaiseEvent(delegate(IDebugInformationUIHandler h)
			{
				h.HandleHideDebugBubble();
			});
		}
	}

	[Cheat(Name = "show_message_box", Description = "Opens a debug message box (dialog type).", Category = "Debug", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ShowDebugMessageBox()
	{
		UIUtility.ShowMessageBox("this is debug message box. Hallo!", DialogMessageBoxBase.BoxType.Dialog, null);
	}

	private static void ShuffleParty(string parameters)
	{
		List<BaseUnitEntity> party = Game.Instance.Player.Party;
		int num = party.Count;
		while (num > 1)
		{
			int index = s_Rnd.Next(0, num) % num;
			num--;
			BaseUnitEntity value = party[index];
			party[index] = party[num];
			party[num] = value;
		}
	}

	[Cheat(Name = "stat_coercion", Description = "Sets the main character's Coercion skill to 40.", Category = "Stats", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void StatCoercion()
	{
		GameHelper.GetPlayerCharacter().Skills.SkillCoercion.BaseValue = 40;
		UIUtility.SendWarning("Skill perception setted to 40");
	}

	private static void TestHardwareDetect(string parameters)
	{
		switch (HardwareConfigDetect.GetConfigIndex())
		{
		case HardwareConfigDetect.HardwareLevel.Low:
			Debug.Log("Test hardware detected: LOW");
			break;
		case HardwareConfigDetect.HardwareLevel.Medium:
			Debug.Log("Test hardware detected: MEDIUM");
			break;
		case HardwareConfigDetect.HardwareLevel.High:
			Debug.Log("Test hardware detected: HIGH");
			break;
		default:
			Debug.Log("Test hardware detected: UNKNOWN");
			break;
		}
	}

	private static void ShowTitles(string parameters)
	{
		EventBus.RaiseEvent(delegate(IEndGameTitlesUIHandler h)
		{
			h.HandleShowEndGameTitles(returnToMainMenu: false);
		});
	}

	[Cheat(Name = "clean_space", Description = "Destroys all finally-dead units and dropped loot, and clears all FX/particles.", Category = "Debug", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void CleanSpace()
	{
		foreach (Entity entity2 in Game.Instance.State.Entities)
		{
			if (entity2 is BaseUnitEntity baseUnitEntity && baseUnitEntity.LifeState.IsFinallyDead)
			{
				Game.Instance.EntityDestroyer.Destroy(baseUnitEntity);
			}
			if (entity2 is DroppedLoot.EntityData entity)
			{
				Game.Instance.EntityDestroyer.Destroy(entity);
			}
		}
		FxHelper.DestroyAll();
		MonoSingleton<ParticleSystemCustomSubEmitterDelegate>.Instance.ClearAllParticles();
	}

	[Cheat(Name = "block_service_windows", Description = "Blocks or unblocks access to service windows (inventory, character, etc.).", Category = "System", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ServiceWindowsBlock(bool block)
	{
		if (block)
		{
			Game.Instance.Player.ServiceWindowsBlocked.Retain();
		}
		else
		{
			Game.Instance.Player.ServiceWindowsBlocked.Release();
		}
		EventBus.RaiseEvent(delegate(ICanAccessServiceWindowsHandler h)
		{
			h.HandleServiceWindowsBlocked();
		});
	}
}
