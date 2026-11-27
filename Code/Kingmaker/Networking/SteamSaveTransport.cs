using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Kingmaker.Stores;
using Steamworks;

namespace Kingmaker.Networking;

internal sealed class SteamSaveTransport : IDisposable
{
	private readonly struct ConfigSnapshot
	{
		internal readonly ESteamNetworkingConfigValue Key;

		internal readonly bool Captured;

		internal readonly bool HasExplicitValue;

		internal readonly int Value;

		internal ConfigSnapshot(ESteamNetworkingConfigValue key, bool captured, bool hasExplicitValue, int value)
		{
			Key = key;
			Captured = captured;
			HasExplicitValue = hasExplicitValue;
			Value = value;
		}
	}

	private sealed class TransferTuningLease : IDisposable
	{
		private SteamSaveTransport? m_Owner;

		internal TransferTuningLease(SteamSaveTransport owner)
		{
			m_Owner = owner;
		}

		public void Dispose()
		{
			Interlocked.Exchange(ref m_Owner, null)?.ReleaseTransferTuning();
		}
	}

	private sealed class NoopDisposable : IDisposable
	{
		internal static readonly NoopDisposable Instance = new NoopDisposable();

		public void Dispose()
		{
		}
	}

	internal const int Channel = 48;

	private const int ReceiveBatchSize = 16;

	private const int AvailabilityRetrySeconds = 5;

	private const int InitialSendRateBytesPerSecond = 1048576;

	private const int MaximumSendRateBytesPerSecond = 67108864;

	private const int SendBufferBytes = 4194304;

	private const int MtuPacketSizeBytes = 1200;

	private const int IdleCloseDelaySeconds = 30;

	private const int SendFlags = 40;

	private readonly SteamSaveChannelLifetime m_ChannelLifetime = new SteamSaveChannelLifetime();

	private readonly List<ulong> m_PeersToClose = new List<ulong>();

	private readonly IntPtr[] m_ReceiveBuffer = new IntPtr[16];

	private Callback<SteamNetworkingMessagesSessionRequest_t>? m_SessionRequestCallback;

	private Callback<SteamNetworkingMessagesSessionFailed_t>? m_SessionFailedCallback;

	private bool m_Initialized;

	private bool m_Available;

	private bool m_LoggedUnavailable;

	private DateTime m_NextAvailabilityProbeUtc;

	private ulong m_LocalUserId;

	private int m_TransferTuningLeaseCount;

	private ConfigSnapshot[]? m_TransferConfigSnapshots;

	internal Action<ulong, byte[], int>? MessageReceived { get; set; }

	internal Action<ulong>? SessionFailed { get; set; }

	internal bool IsAvailable
	{
		get
		{
			if (StoreManager.Store != StoreType.Steam || !SteamManager.Initialized)
			{
				return false;
			}
			if (m_Available)
			{
				return true;
			}
			if (DateTime.UtcNow < m_NextAvailabilityProbeUtc)
			{
				return false;
			}
			m_NextAvailabilityProbeUtc = DateTime.UtcNow.AddSeconds(5.0);
			try
			{
				m_LocalUserId = SteamUser.GetSteamID().m_SteamID;
				m_Available = m_LocalUserId != 0;
				if (m_Available)
				{
					m_LoggedUnavailable = false;
				}
			}
			catch (Exception ex)
			{
				m_Available = false;
				if (!m_LoggedUnavailable)
				{
					m_LoggedUnavailable = true;
					PFLog.Net.Warning("[SteamSaveTransport] Steam is unavailable; using Photon: " + ex.Message);
				}
			}
			return m_Available;
		}
	}

	internal ulong LocalUserId => m_LocalUserId;

	internal bool EnsureInitialized()
	{
		if (m_Initialized)
		{
			return true;
		}
		if (!IsAvailable)
		{
			return false;
		}
		try
		{
			m_SessionRequestCallback = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(OnSessionRequest);
			m_SessionFailedCallback = Callback<SteamNetworkingMessagesSessionFailed_t>.Create(OnSessionFailed);
			try
			{
				SteamNetworkingUtils.InitRelayNetworkAccess();
			}
			catch (Exception ex)
			{
				PFLog.Net.Warning("[SteamSaveTransport] Relay network warm-up failed: " + ex.Message);
			}
			m_Initialized = true;
			PFLog.Net.Log($"[SteamSaveTransport] Initialized. LocalSteamId={m_LocalUserId}");
			return true;
		}
		catch (Exception ex2)
		{
			PFLog.Net.Warning("[SteamSaveTransport] Initialization failed: " + ex2.Message);
			m_SessionRequestCallback?.Dispose();
			m_SessionRequestCallback = null;
			m_SessionFailedCallback?.Dispose();
			m_SessionFailedCallback = null;
			m_Available = false;
			return false;
		}
	}

	internal void AllowSessionFrom(ulong steamId)
	{
		m_ChannelLifetime.Allow(steamId);
	}

	internal void DisallowSessionFrom(ulong steamId)
	{
		m_ChannelLifetime.Disallow(steamId);
	}

	internal void ScheduleIdleClose(ulong steamId)
	{
		if (m_Initialized && steamId != 0L)
		{
			m_ChannelLifetime.ScheduleIdleClose(steamId, DateTime.UtcNow.AddSeconds(30.0));
		}
	}

	internal IDisposable AcquireTransferTuning()
	{
		if (!m_Initialized)
		{
			return NoopDisposable.Instance;
		}
		if (m_TransferTuningLeaseCount++ == 0)
		{
			m_TransferConfigSnapshots = new ConfigSnapshot[5]
			{
				CaptureConfig(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMin),
				CaptureConfig(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMax),
				CaptureConfig(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendBufferSize),
				CaptureConfig(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_P2P_Transport_ICE_Enable),
				CaptureConfig(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_MTU_PacketSize)
			};
			SetGlobalConfigInt(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMin, 1048576);
			SetGlobalConfigInt(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMax, 67108864);
			SetGlobalConfigInt(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendBufferSize, 4194304);
			SetGlobalConfigInt(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_P2P_Transport_ICE_Enable, int.MaxValue);
			SetGlobalConfigInt(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_MTU_PacketSize, 1200);
		}
		return new TransferTuningLease(this);
	}

	internal SteamSendResult Send(ulong peerSteamId, byte[] frame, int length)
	{
		if (!m_Initialized || peerSteamId == 0L || length <= 0 || length > frame.Length)
		{
			return SteamSendResult.TransportUnavailable;
		}
		SteamNetworkingIdentity identityRemote = default(SteamNetworkingIdentity);
		identityRemote.SetSteamID64(peerSteamId);
		GCHandle gCHandle = GCHandle.Alloc(frame, GCHandleType.Pinned);
		try
		{
			EResult eResult = SteamNetworkingMessages.SendMessageToUser(ref identityRemote, gCHandle.AddrOfPinnedObject(), (uint)length, 40, 48);
			if (eResult != EResult.k_EResultOK && eResult != EResult.k_EResultLimitExceeded)
			{
				PFLog.Net.Warning($"[SteamSaveTransport] Send returned {eResult}");
			}
			return eResult switch
			{
				EResult.k_EResultOK => SteamSendResult.Ok, 
				EResult.k_EResultLimitExceeded => SteamSendResult.Backpressure, 
				_ => SteamSendResult.Failed, 
			};
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning("[SteamSaveTransport] Send failed: " + ex.Message);
			return SteamSendResult.Failed;
		}
		finally
		{
			gCHandle.Free();
		}
	}

	internal void CloseSession(ulong peerSteamId)
	{
		if (m_Initialized && peerSteamId != 0L)
		{
			m_ChannelLifetime.Close(peerSteamId);
			CloseSessionCore(peerSteamId);
		}
	}

	internal void CloseAllSessions()
	{
		if (!m_Initialized)
		{
			return;
		}
		m_ChannelLifetime.DrainAll(m_PeersToClose);
		foreach (ulong item in m_PeersToClose)
		{
			CloseSessionCore(item);
		}
		m_PeersToClose.Clear();
	}

	private void CloseSessionCore(ulong peerSteamId)
	{
		try
		{
			SteamNetworkingIdentity identityRemote = default(SteamNetworkingIdentity);
			identityRemote.SetSteamID64(peerSteamId);
			SteamNetworkingMessages.CloseChannelWithUser(ref identityRemote, 48);
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning("[SteamSaveTransport] Close channel failed: " + ex.Message);
		}
	}

	internal void Update()
	{
		if (!m_Initialized)
		{
			return;
		}
		CloseIdleSessions();
		if (MessageReceived == null)
		{
			return;
		}
		int num;
		try
		{
			num = SteamNetworkingMessages.ReceiveMessagesOnChannel(48, m_ReceiveBuffer, m_ReceiveBuffer.Length);
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning("[SteamSaveTransport] Receive failed: " + ex.Message);
			return;
		}
		for (int i = 0; i < num; i++)
		{
			IntPtr pointer = m_ReceiveBuffer[i];
			byte[] array = null;
			try
			{
				SteamNetworkingMessage_t steamNetworkingMessage_t = SteamNetworkingMessage_t.FromIntPtr(pointer);
				ulong steamID = steamNetworkingMessage_t.m_identityPeer.GetSteamID64();
				array = ArrayPool<byte>.Shared.Rent(steamNetworkingMessage_t.m_cbSize);
				Marshal.Copy(steamNetworkingMessage_t.m_pData, array, 0, steamNetworkingMessage_t.m_cbSize);
				MessageReceived?.Invoke(steamID, array, steamNetworkingMessage_t.m_cbSize);
			}
			catch (Exception ex2)
			{
				PFLog.Net.Exception(ex2);
			}
			finally
			{
				if (array != null)
				{
					ArrayPool<byte>.Shared.Return(array);
				}
				SteamNetworkingMessage_t.Release(pointer);
			}
		}
	}

	public void Dispose()
	{
		RestoreTransferTuning();
		CloseAllSessions();
		MessageReceived = null;
		SessionFailed = null;
		m_SessionRequestCallback?.Dispose();
		m_SessionRequestCallback = null;
		m_SessionFailedCallback?.Dispose();
		m_SessionFailedCallback = null;
		m_Initialized = false;
	}

	private void CloseIdleSessions()
	{
		m_ChannelLifetime.DrainExpired(DateTime.UtcNow, m_PeersToClose);
		foreach (ulong item in m_PeersToClose)
		{
			CloseSessionCore(item);
		}
		m_PeersToClose.Clear();
	}

	private void ReleaseTransferTuning()
	{
		if (m_TransferTuningLeaseCount > 0 && --m_TransferTuningLeaseCount == 0)
		{
			RestoreTransferTuning();
		}
	}

	private void RestoreTransferTuning()
	{
		m_TransferTuningLeaseCount = 0;
		if (m_TransferConfigSnapshots == null)
		{
			return;
		}
		ConfigSnapshot[] transferConfigSnapshots = m_TransferConfigSnapshots;
		for (int i = 0; i < transferConfigSnapshots.Length; i++)
		{
			ConfigSnapshot configSnapshot = transferConfigSnapshots[i];
			if (configSnapshot.Captured)
			{
				if (configSnapshot.HasExplicitValue)
				{
					SetGlobalConfigInt(configSnapshot.Key, configSnapshot.Value);
				}
				else
				{
					ResetGlobalConfig(configSnapshot.Key);
				}
			}
		}
		m_TransferConfigSnapshots = null;
	}

	private ConfigSnapshot CaptureConfig(ESteamNetworkingConfigValue key)
	{
		int[] array = new int[1];
		GCHandle gCHandle = GCHandle.Alloc(array, GCHandleType.Pinned);
		try
		{
			ulong cbResult = 4uL;
			ESteamNetworkingConfigDataType pOutDataType;
			ESteamNetworkingGetConfigValueResult configValue = SteamNetworkingUtils.GetConfigValue(key, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global, IntPtr.Zero, out pOutDataType, gCHandle.AddrOfPinnedObject(), ref cbResult);
			bool flag = configValue > (ESteamNetworkingGetConfigValueResult)0 && pOutDataType == ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32;
			return new ConfigSnapshot(key, flag, flag && configValue == ESteamNetworkingGetConfigValueResult.k_ESteamNetworkingGetConfigValue_OK, flag ? array[0] : 0);
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning($"[SteamSaveTransport] Failed to capture config {key}: {ex.Message}");
			return new ConfigSnapshot(key, captured: false, hasExplicitValue: false, 0);
		}
		finally
		{
			gCHandle.Free();
		}
	}

	private void ResetGlobalConfig(ESteamNetworkingConfigValue key)
	{
		try
		{
			SteamNetworkingUtils.SetConfigValue(key, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global, IntPtr.Zero, ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32, IntPtr.Zero);
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning($"[SteamSaveTransport] Failed to reset config {key}: {ex.Message}");
		}
	}

	private bool SetGlobalConfigInt(ESteamNetworkingConfigValue key, int value)
	{
		GCHandle gCHandle = GCHandle.Alloc(new int[1] { value }, GCHandleType.Pinned);
		try
		{
			bool num = SteamNetworkingUtils.SetConfigValue(key, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global, IntPtr.Zero, ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32, gCHandle.AddrOfPinnedObject());
			if (!num)
			{
				PFLog.Net.Warning($"[SteamSaveTransport] Config {key}={value} was rejected");
			}
			return num;
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning($"[SteamSaveTransport] Config {key} failed: {ex.Message}");
			return false;
		}
		finally
		{
			gCHandle.Free();
		}
	}

	private void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t request)
	{
		try
		{
			ulong steamID = request.m_identityRemote.GetSteamID64();
			if (!m_ChannelLifetime.IsExpected(steamID))
			{
				PFLog.Net.Warning($"[SteamSaveTransport] Ignored unexpected session from {steamID}");
				return;
			}
			SteamNetworkingMessages.AcceptSessionWithUser(ref request.m_identityRemote);
			PFLog.Net.Log($"[SteamSaveTransport] Accepted session from {steamID}");
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning("[SteamSaveTransport] Session request failed: " + ex.Message);
		}
	}

	private void OnSessionFailed(SteamNetworkingMessagesSessionFailed_t failure)
	{
		ulong steamID = failure.m_info.m_identityRemote.GetSteamID64();
		PFLog.Net.Warning($"[SteamSaveTransport] Session failed with {steamID}; state={failure.m_info.m_eState}");
		SessionFailed?.Invoke(steamID);
	}
}
