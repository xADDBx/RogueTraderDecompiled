using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Core.Cheats;
using ExitGames.Client.Photon;
using Kingmaker.Code.Utility.Debug;
using Kingmaker.Controllers;
using Kingmaker.GameCommands;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Networking.Hash;
using Kingmaker.Networking.NetGameFsm;
using Kingmaker.Networking.Serialization;
using Kingmaker.Networking.Tools;
using Kingmaker.StateHasher;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.Serialization;
using Kingmaker.Utility.UnityExtensions;
using Pathfinding;
using StateHasher.Core.Hashers;
using UnityEngine;
using Warhammer.SpaceCombat.StarshipLogic;

namespace Kingmaker.Networking;

public class CheatNetManager
{
	private static bool s_Initialized;

	public static void Init()
	{
		if (!s_Initialized)
		{
			s_Initialized = true;
		}
	}

	[Cheat(Name = "net_init", Description = "Initializes the networking (Photon net game) subsystem.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetInit()
	{
		PhotonManager.NetGame.InitNetSystem();
	}

	[Cheat(Name = "net_hash", Description = "Computes the current game state hash and logs how long it took (ms); desync debugging.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetHash()
	{
		using StateHasherContext stateHasherContext = StateHasherContext.Request();
		HashableState obj = stateHasherContext.GetHashableState();
		Stopwatch stopwatch = new Stopwatch();
		StructHasher<HashableState>.GetHash128(ref obj).GetHashCode();
		stopwatch.Stop();
		UnityEngine.Debug.Log($"StateHash: {stopwatch.ElapsedMilliseconds}ms");
	}

	[Cheat(Name = "net_join", Description = "Joins a multiplayer room by name (empty = default/matchmaking).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatJoinNet(string roomName = null)
	{
		PhotonManager.NetGame.Join(roomName);
	}

	[Cheat(Name = "net_stop", Description = "Stops the current multiplayer session.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatStopNet()
	{
		PhotonManager.Instance.StopPlaying("CheatNetManager");
	}

	[Cheat(Name = "net_players", Description = "Logs the players currently in the room.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatPrintPlayers()
	{
		PhotonManager.Instance.PrintPlayers();
	}

	[Cheat(Name = "net_regions", Description = "Logs the available Photon regions.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatPrintRegions()
	{
		PhotonManager.Instance.PrintRegions();
	}

	[Cheat(Name = "net_set_region", Description = "Switches the Photon connection to the given region.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatSetRegion(string region)
	{
		PhotonManager.NetGame.ChangeRegion(region);
	}

	[Cheat(Name = "net_invite", Description = "Opens the invite window.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatInvite()
	{
		PhotonManager.Invite.ShowInviteWindow();
	}

	[Cheat(Name = "net_desync", Description = "Deliberately desyncs by nudging a controllable unit's position; optional player index restricts who runs it. Desync-recovery testing.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatDesync(int playerIndex = -1)
	{
		if (playerIndex != -1 && NetworkingManager.LocalNetPlayer.Index != playerIndex)
		{
			PFLog.Net.Log($"[CheatDesync] [{Game.Instance.RealTimeController.CurrentNetworkTick}] Parameter={playerIndex} player={NetworkingManager.LocalNetPlayer.Index}. Ignoring...");
			return;
		}
		AbstractUnitEntity abstractUnitEntity = Game.Instance.State.AllUnits.Where((AbstractUnitEntity u) => u.IsDirectlyControllable).First((AbstractUnitEntity u) => u.IsStarship() == Game.Instance.CurrentlyLoadedArea.IsShipArea);
		float value = UnityEngine.Random.value;
		abstractUnitEntity.Position += Vector3.one * value;
		PFLog.Net.Log($"[CheatDesync] [{Game.Instance.RealTimeController.CurrentNetworkTick}] Executing with value={value.ToStrBit()}");
	}

	[Cheat(Name = "net_state", Description = "Serializes the hashable game state to a JSON file under persistentData/Net/Desync.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatState()
	{
		using StateHasherContext stateHasherContext = StateHasherContext.Request();
		HashableState hashableState = stateHasherContext.GetHashableState();
		string contents = GameStateJsonSerializer.Serializer.SerializeObject(hashableState);
		string text = System.IO.Path.Combine(ApplicationPaths.persistentDataPath, "Net", "Desync");
		Directory.CreateDirectory(text);
		string text2 = System.IO.Path.Combine(text, $"{DateTime.Now.ToFileTime()}.json");
		File.WriteAllText(text2, contents);
		PFLog.Net.Error("[CHEAT] State saved to file: '" + text2 + "'");
	}

	[Cheat(Name = "thread_sleep", Description = "Blocks the main thread for the given milliseconds; freeze/hitch testing.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Debug")]
	public static void CheatThreadSleep(int timeMs = 1)
	{
		Thread.Sleep(timeMs);
	}

	[Cheat(Name = "net_check_math", Description = "Runs a floating-point determinism check (WH-50288) and logs whether results match PC or MacOS ARM.", ExecutionPolicy = ExecutionPolicy.All, Category = "Multiplayer")]
	public static void CheatCheckMath()
	{
		float num = 0.7071067f;
		float num2 = 0.7071068f;
		int num3 = 1060439282;
		int num4 = 1060439284;
		if (BitConverter.SingleToInt32Bits(num) != num3)
		{
			PFLog.Net.Error($"'a' has different bit representation {BitConverter.SingleToInt32Bits(num)}");
		}
		if (BitConverter.SingleToInt32Bits(num2) != num4)
		{
			PFLog.Net.Error($"'b' has different bit representation {BitConverter.SingleToInt32Bits(num2)}");
		}
		float num5 = num * num;
		float num6 = num2 * num2;
		float f2 = num5 + num2 * num2;
		float f3 = num * num + num6;
		float f4 = num5 + num6;
		float num7 = num * num + num2 * num2;
		PFLog.Net.Log("Check math: " + GetCheckResult(num7) + "\na=" + Format(num) + ", b=" + Format(num2) + "\na2=" + Format(num5) + ", b2=" + Format(num6) + "\nr=" + Format(num7) + ", a2b2=" + Format(f4) + ", a2bb=" + Format(f2) + ", aab2=" + Format(f3));
		static string Format(float f)
		{
			return $"{f:G9}/{BitConverter.SingleToInt32Bits(f)}";
		}
		static string GetCheckResult(float r)
		{
			int num8 = BitConverter.SingleToInt32Bits(r);
			return num8 switch
			{
				1065353216 => "Result equal to MacOs Arm", 
				1065353215 => "Result equal to PC", 
				_ => $"Unknown result, diff={1065353216 - num8}", 
			};
		}
	}

	[Cheat(Name = "net_set_open", Description = "Opens or closes the current room to new joiners.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatSetRoomOpen(bool isOpen = true)
	{
		if (PhotonManager.Instance == null || !PhotonManager.Instance.InRoom)
		{
			PFLog.Net.Error((PhotonManager.Instance == null) ? "PhotonManager.Instance is null" : "!InRoom");
			return;
		}
		PFLog.Net.Log(string.Format("[{0}] {1}->{2}", "CheatSetRoomOpen", PhotonManager.Instance.IsRoomOpen, isOpen));
		PhotonManager.Instance.IsRoomOpen = isOpen;
	}

	[Cheat(Name = "net_is_open", Description = "Logs whether the current room is open to new joiners.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatIsRoomOpen(bool isOpen = true)
	{
		if (PhotonManager.Instance == null || !PhotonManager.Instance.InRoom)
		{
			PFLog.Net.Error((PhotonManager.Instance == null) ? "PhotonManager.Instance is null" : "!InRoom");
		}
		else
		{
			PFLog.Net.Log(string.Format("[{0}] {1}", "CheatIsRoomOpen", PhotonManager.Instance.IsRoomOpen));
		}
	}

	[Cheat(Name = "net_path", Description = "Logs every pathfinding graph node (index/position) to console and the replay log.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatPath()
	{
		NavGraph[] graphs = AstarPath.active.graphs;
		int i = 0;
		for (int num = graphs.TryCount(); i < num; i++)
		{
			graphs[i].GetNodes(delegate(GraphNode node)
			{
				UnityEngine.Debug.Log($"[AstarPath] {node.NodeIndex} {node.position} {node.Vector3Position}");
			});
		}
	}

	[Cheat(Name = "net_fsm", Description = "Fires a NetGame FSM trigger by name (parsed from NetGame.Trigger).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatRunFsmTrigger(string triggerName)
	{
		if (Enum.TryParse<NetGame.Trigger>(triggerName, out var result))
		{
			PhotonManager.NetGame.CheatFireTrigger(result);
		}
		else
		{
			PFLog.Net.Error("Can't parse string '" + triggerName + "' as Trigger");
		}
	}

	[Cheat(Name = "net_test_cmd", Description = "Enqueues a test loading-process game command N times (default 100).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatTestLoadingProcessCommandsLogic(int count = 100)
	{
		NetPlayer localNetPlayer = NetworkingManager.LocalNetPlayer;
		Game.Instance.GameCommandQueue.TestLoadingProcessCommandsLogicGameCommand(count, localNetPlayer);
	}

	[Cheat(Name = "net_avatar", Description = "Toggles always sending the character avatar via Photon.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatSendAvatarAlwaysViaPhoton()
	{
		DataTransporter.CheatAlwaysSendAvatarViaPhoton = !DataTransporter.CheatAlwaysSendAvatarViaPhoton;
		PFLog.Net.Log("Send avatar via photon: " + (DataTransporter.CheatAlwaysSendAvatarViaPhoton ? "enabled" : "disabled"));
	}

	[Cheat(Name = "net_av_clear", Description = "Clears the local player's cached custom-portrait GUID mapping.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatClearAvatarCache()
	{
		PhotonManager.Player.ClearCache(PhotonManager.Instance.LocalPlayerUserId);
	}

	[Cheat(Name = "net_allow_one", Description = "Toggles allowing the net game to run with a single player.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatAllowRunWithOnePlayer()
	{
		PhotonManager.Cheat.AllowRunWithOnePlayer = !PhotonManager.Cheat.AllowRunWithOnePlayer;
	}

	[Cheat(Name = "net_packet", Description = "Sets the maximum network packet size, in KB.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatSetMaxPacketSize(int packetSizeKb)
	{
		SaveMetaData.MaxPacketSize = packetSizeKb * 1024;
		SaveSender.MaxPacketSize = packetSizeKb * 1024;
	}

	[Cheat(Name = "net_streams", Description = "Sets the default number of data streams used for save transfer.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatSetStreamsCount(int cnt)
	{
		StreamsController.DefaultStreamsCount = cnt;
		SaveSender.StreamsCount = cnt;
		PFLog.Net.Error($"CheatSetStreamsCount {StreamsController.DefaultStreamsCount}");
	}

	[Cheat(Name = "net_photon_ack_pump", Description = "Enables the background Photon ACK pump (8 ms) and the larger save transfer window during save transfers.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatSetPhotonAckPump(bool enabled)
	{
		BackgroundPing.IsSaveTransferAckPumpEnabled = enabled;
		PFLog.Net.Log("Photon save transfer ACK pump: " + (enabled ? "enabled" : "disabled"));
	}

	[Cheat(Name = "net_steam_save", Description = "Enables save transfer over Steam networking; false sends saves over Photon only.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatSetSteamSaveTransfer(bool enabled)
	{
		SteamSaveTransferSettings.SetEnabled(enabled);
		PFLog.Net.Log("Steam save transfer: " + (enabled ? "enabled" : "disabled; Photon only"));
	}

	[Cheat(Name = "net_steam_save_parallel", Description = "Sends the save over Steam to all peers in parallel; false sends to one peer at a time.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatSetParallelSteamSaveTransfer(bool enabled)
	{
		SteamSaveTransferSettings.SetParallelSending(enabled);
		PFLog.Net.Log("Steam save transfer mode: " + (enabled ? "parallel" : "sequential"));
	}

	[Cheat(Name = "net_slow", Description = "Forces max time-speed delay (and 0.25x net-lag-test timescale) to simulate slow play; false resets.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatSlow(bool activate = true)
	{
		if (activate)
		{
			TimeSpeedController.ForceSpeedMode(8);
		}
		else
		{
			TimeSpeedController.ForceSpeedMode();
		}
	}

	[Cheat(Name = "net_clear_portraits", Description = "Clears the custom-portraits manager GUID mapping.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatPortraitManagerClearGuidMapping()
	{
		CustomPortraitsManager.Instance.CheatClearGuidMapping();
	}

	[Cheat(Name = "net_pause_send", Description = "Toggles pausing all outgoing network data.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatPauseDataSending()
	{
		PhotonManager.Cheat.PauseDataSending = !PhotonManager.Cheat.PauseDataSending;
	}

	[Cheat(Name = "net_sim", Description = "Enables/disables network simulation; reset zeroes all lag/jitter/loss settings.", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetIncomingLag(bool enabled, bool reset = false)
	{
		PhotonManager.Instance.IsSimulationEnabled = enabled;
		if (reset)
		{
			PhotonManager.Instance.SimulationSettings.IncomingLag = 0;
			PhotonManager.Instance.SimulationSettings.OutgoingLag = 0;
			PhotonManager.Instance.SimulationSettings.IncomingJitter = 0;
			PhotonManager.Instance.SimulationSettings.OutgoingJitter = 0;
			PhotonManager.Instance.SimulationSettings.IncomingLossPercentage = 0;
			PhotonManager.Instance.SimulationSettings.OutgoingLossPercentage = 0;
		}
		PFLog.Net.Log($"Cur settings: {PhotonManager.Instance.SimulationSettings}");
	}

	[Cheat(Name = "net_sim_lag", Description = "Sets simulated incoming+outgoing lag, in ms (enables simulation).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetLag(int lag)
	{
		SetSimulation(delegate(NetworkSimulationSet sim)
		{
			int incomingLag = (sim.OutgoingLag = lag);
			sim.IncomingLag = incomingLag;
		});
	}

	[Cheat(Name = "net_sim_inlag", Description = "Sets simulated incoming lag, in ms (enables simulation).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetIncomingLag(int lag)
	{
		SetSimulation(delegate(NetworkSimulationSet sim)
		{
			sim.IncomingLag = lag;
		});
	}

	[Cheat(Name = "net_sim_outlag", Description = "Sets simulated outgoing lag, in ms (enables simulation).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetOutgoingLag(int lag)
	{
		SetSimulation(delegate(NetworkSimulationSet sim)
		{
			sim.OutgoingLag = lag;
		});
	}

	[Cheat(Name = "net_sim_jit", Description = "Sets simulated incoming+outgoing jitter, in ms (enables simulation).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetJitter(int jit)
	{
		SetSimulation(delegate(NetworkSimulationSet sim)
		{
			int incomingJitter = (sim.OutgoingJitter = jit);
			sim.IncomingJitter = incomingJitter;
		});
	}

	[Cheat(Name = "net_sim_injit", Description = "Sets simulated incoming jitter, in ms (enables simulation).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetIncomingJitter(int jit)
	{
		SetSimulation(delegate(NetworkSimulationSet sim)
		{
			sim.IncomingJitter = jit;
		});
	}

	[Cheat(Name = "net_sim_outjit", Description = "Sets simulated outgoing jitter, in ms (enables simulation).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetOutgoingJitter(int jit)
	{
		SetSimulation(delegate(NetworkSimulationSet sim)
		{
			sim.OutgoingJitter = jit;
		});
	}

	[Cheat(Name = "net_sim_loss", Description = "Sets simulated incoming+outgoing packet loss, in percent (enables simulation).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetLossPercentage(int loss)
	{
		SetSimulation(delegate(NetworkSimulationSet sim)
		{
			int incomingLossPercentage = (sim.OutgoingLossPercentage = loss);
			sim.IncomingLossPercentage = incomingLossPercentage;
		});
	}

	[Cheat(Name = "net_sim_inloss", Description = "Sets simulated incoming packet loss, in percent (enables simulation).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetIncomingLossPercentage(int loss)
	{
		SetSimulation(delegate(NetworkSimulationSet sim)
		{
			sim.IncomingLossPercentage = loss;
		});
	}

	[Cheat(Name = "net_sim_outloss", Description = "Sets simulated outgoing packet loss, in percent (enables simulation).", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Multiplayer")]
	public static void CheatNetSimulationSetOutgoingLossPercentage(int loss)
	{
		SetSimulation(delegate(NetworkSimulationSet sim)
		{
			sim.OutgoingLossPercentage = loss;
		});
	}

	private static void SetSimulation(Action<NetworkSimulationSet> set)
	{
		if (PhotonManager.Instance != null)
		{
			PhotonManager.Instance.IsSimulationEnabled = true;
			set(PhotonManager.Instance.SimulationSettings);
			PFLog.Net.Log($"Cur settings: {PhotonManager.Instance.SimulationSettings}");
		}
		else
		{
			PFLog.Net.Error("[CheatNetManager.SetSimulation] Photon not initialized");
		}
	}
}
