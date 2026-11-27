using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Kingmaker.Networking.Player;

namespace Kingmaker.Networking;

internal sealed class SteamSaveTransfer : ISaveTransferStrategy, IDisposable
{
	private enum NackReason : byte
	{
		None,
		Busy,
		InvalidFrame,
		InvalidSize,
		Checksum,
		GameRejected,
		TransportFailed,
		TransportUnavailable,
		AlreadyCompleted
	}

	private readonly struct TransferKey : IEquatable<TransferKey>
	{
		internal readonly PhotonActorNumber Actor;

		internal readonly ulong TransferId;

		internal TransferKey(PhotonActorNumber actor, ulong transferId)
		{
			Actor = actor;
			TransferId = transferId;
		}

		public bool Equals(TransferKey other)
		{
			if (Actor == other.Actor)
			{
				return TransferId == other.TransferId;
			}
			return false;
		}

		public override bool Equals(object? obj)
		{
			if (obj is TransferKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			int num = Actor.GetHashCode() * 397;
			ulong transferId = TransferId;
			return num ^ transferId.GetHashCode();
		}
	}

	private sealed class PeerTransfer
	{
		internal readonly PhotonActorNumber Actor;

		internal readonly ulong TransferId;

		internal readonly ulong SteamId;

		internal PeerTransfer(PhotonActorNumber actor, ulong transferId, ulong steamId)
		{
			Actor = actor;
			TransferId = transferId;
			SteamId = steamId;
		}
	}

	private sealed class ReceiveState
	{
		internal readonly PhotonActorNumber HostActor;

		internal readonly ulong HostSteamId;

		internal readonly ulong TransferId;

		internal readonly int ExpectedTotal;

		internal readonly IProgress<DataTransferProgressInfo>? Progress;

		internal readonly SaveTransferReceiveSession Session;

		internal readonly IDisposable TransportTuning;

		internal byte[]? Buffer;

		internal byte[]? ExpectedHash;

		internal int Received;

		internal DateTime LastActivityUtc;

		internal bool Finalizing;

		internal ReceiveState(PhotonActorNumber hostActor, ulong hostSteamId, ulong transferId, int expectedTotal, IProgress<DataTransferProgressInfo>? progress, SaveTransferReceiveSession session, IDisposable transportTuning)
		{
			HostActor = hostActor;
			HostSteamId = hostSteamId;
			TransferId = transferId;
			ExpectedTotal = expectedTotal;
			Progress = progress;
			Session = session;
			TransportTuning = transportTuning;
			LastActivityUtc = DateTime.UtcNow;
		}
	}

	private enum PeerSendResult
	{
		Completed,
		Fallback,
		Removed
	}

	private readonly struct PeerSendOutcome
	{
		internal readonly PhotonActorNumber Actor;

		internal readonly PeerSendResult Result;

		internal PeerSendOutcome(PhotonActorNumber actor, PeerSendResult result)
		{
			Actor = actor;
			Result = result;
		}
	}

	private sealed class SteamSavePeerLeftException : Exception
	{
		internal SteamSavePeerLeftException(PhotonActorNumber actor)
			: base($"Actor {actor} left the room")
		{
		}
	}

	private sealed class SteamTransferAlreadyCompletedException : Exception
	{
		internal SteamTransferAlreadyCompletedException(PhotonActorNumber actor)
			: base($"Actor {actor} completed the Steam transfer before cancellation")
		{
		}
	}

	private sealed class SteamFallbackUnsafeException : Exception
	{
		internal SteamFallbackUnsafeException(PhotonActorNumber actor, Exception transferException, Exception cancelException)
			: base($"Steam transfer to actor {actor} failed and cancellation was not acknowledged; " + "Photon fallback was not started", new AggregateException(transferException, cancelException))
		{
		}
	}

	private const uint Magic = 1414744151u;

	private const byte ProtocolVersion = 1;

	private const byte MessageQuery = 1;

	private const byte MessagePong = 2;

	private const byte MessageComplete = 3;

	private const byte MessageNack = 4;

	private const byte MessageCancel = 5;

	private const byte MessageCancelAck = 7;

	private const byte MessageHeaderAck = 8;

	private const byte FrameHeader = 1;

	private const byte FrameData = 2;

	private const int ControlFrameSize = 23;

	private const int HeaderFrameSize = 50;

	private const int DataFramePrefixSize = 18;

	private const int HashSize = 32;

	private const int ChunkSize = 262144;

	private const int MaxSaveBytes = 536870912;

	private const int QueryTimeoutMilliseconds = 3000;

	private const int HeaderAckTimeoutMilliseconds = 5000;

	private const int ReceiveIdleTimeoutMilliseconds = 90000;

	private const int CompletionPollMilliseconds = 2000;

	private const int CompletionQueryRepeatMilliseconds = 10000;

	private const int MinimumCompletionTimeoutMilliseconds = 90000;

	private const int MaximumCompletionTimeoutMilliseconds = 600000;

	private const int CompletionTimeoutGraceMilliseconds = 30000;

	private const int CompletionTimeoutRateBytesPerSecond = 262144;

	private const int BackpressureDelayMilliseconds = 4;

	private const int BackpressureTimeoutMilliseconds = 60000;

	private const int CancelTimeoutMilliseconds = 3000;

	private readonly PhotonManager m_PhotonManager;

	private readonly SteamSaveTransport m_Transport = new SteamSaveTransport();

	private readonly Dictionary<TransferKey, TaskCompletionSource<ulong>> m_PongWaiters = new Dictionary<TransferKey, TaskCompletionSource<ulong>>();

	private readonly Dictionary<TransferKey, TaskCompletionSource<bool>> m_HeaderAckWaiters = new Dictionary<TransferKey, TaskCompletionSource<bool>>();

	private readonly Dictionary<TransferKey, TaskCompletionSource<bool>> m_CompleteWaiters = new Dictionary<TransferKey, TaskCompletionSource<bool>>();

	private readonly Dictionary<TransferKey, TaskCompletionSource<bool>> m_CancelWaiters = new Dictionary<TransferKey, TaskCompletionSource<bool>>();

	private readonly Dictionary<TransferKey, ulong> m_OutgoingSteamIds = new Dictionary<TransferKey, ulong>();

	private readonly Dictionary<int, ulong> m_AcceptedReceiveIds = new Dictionary<int, ulong>();

	private readonly Dictionary<int, ulong> m_PeerSteamIds = new Dictionary<int, ulong>();

	private ReceiveState? m_Receive;

	private SaveTransferReceiveSession? m_ReceiveSession;

	private long m_NextTransferId = DateTime.UtcNow.Ticks;

	public SaveTransferTransport Transport => SaveTransferTransport.Steam;

	public bool IsBusy
	{
		get
		{
			if (m_Receive == null && m_CompleteWaiters.Count <= 0 && m_HeaderAckWaiters.Count <= 0 && m_PongWaiters.Count <= 0)
			{
				return m_CancelWaiters.Count > 0;
			}
			return true;
		}
	}

	internal SteamSaveTransfer(PhotonManager photonManager)
	{
		m_PhotonManager = photonManager;
		m_Transport.MessageReceived = OnSteamMessage;
		m_Transport.SessionFailed = OnSteamSessionFailed;
	}

	private void WarmUp()
	{
		if (SteamSaveTransferSettings.Enabled)
		{
			m_Transport.EnsureInitialized();
		}
	}

	public async Task<SaveTransferStrategyResult> Send(List<PhotonActorNumber> targetActors, ArraySegment<byte> saveBytes, SaveTransferProgressTracker progress, CancellationToken cancellationToken)
	{
		List<PhotonActorNumber> targetActors = targetActors;
		SaveTransferProgressTracker progress = progress;
		if (!SteamSaveTransferSettings.Enabled)
		{
			PFLog.Net.Log("[SteamSaveTransfer] Disabled by cheat; using Photon");
			return new SaveTransferStrategyResult(new List<PhotonActorNumber>(), new List<PhotonActorNumber>(targetActors), new List<PhotonActorNumber>());
		}
		if (targetActors.Count == 0 || saveBytes.Array == null || saveBytes.Count <= 0 || saveBytes.Count > 536870912)
		{
			return new SaveTransferStrategyResult(new List<PhotonActorNumber>(), new List<PhotonActorNumber>(targetActors), new List<PhotonActorNumber>());
		}
		if (!SteamSaveTransferPolicy.ShouldUseSteam(saveBytes.Count))
		{
			PFLog.Net.Log("[SteamSaveTransfer] Packed save is below " + $"{1024}KiB; using Photon. " + $"size={(double)saveBytes.Count / 1024.0:0.00}KiB");
			return new SaveTransferStrategyResult(new List<PhotonActorNumber>(), new List<PhotonActorNumber>(targetActors), new List<PhotonActorNumber>());
		}
		if (!m_Transport.EnsureInitialized())
		{
			return new SaveTransferStrategyResult(new List<PhotonActorNumber>(), new List<PhotonActorNumber>(targetActors), new List<PhotonActorNumber>());
		}
		bool parallelSending = SteamSaveTransferSettings.ParallelSending;
		Stopwatch stopwatch = Stopwatch.StartNew();
		PFLog.Net.Log($"[SteamSaveTransfer] Offering Steam path to {targetActors.Count} peer(s), " + "mode=" + (parallelSending ? "parallel" : "sequential") + " " + $"size={(double)saveBytes.Count / 1024.0 / 1024.0:0.00}MiB");
		byte[] digest;
		try
		{
			digest = await Task.Run(() => ComputeHash(saveBytes), cancellationToken);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex2)
		{
			PFLog.Net.Warning("[SteamSaveTransfer] SHA-256 setup failed; using Photon: " + ex2.Message);
			return new SaveTransferStrategyResult(new List<PhotonActorNumber>(), new List<PhotonActorNumber>(targetActors), new List<PhotonActorNumber>());
		}
		using (m_Transport.AcquireTransferTuning())
		{
			PeerSendOutcome[] obj = await SteamSaveTransferBatchScheduler.Run(targetActors.Count, parallelSending, delegate(int i, CancellationToken targetCancellationToken)
			{
				PhotonActorNumber photonActorNumber = targetActors[i];
				IProgress<DataTransferProgressInfo> progress2 = (parallelSending ? progress.ForPlayer(photonActorNumber) : progress.ForSequentialTargets(targetActors, i, targetActors.Count));
				return SendToActor(photonActorNumber, saveBytes, digest, progress2, targetCancellationToken);
			}, cancellationToken);
			List<PhotonActorNumber> list = new List<PhotonActorNumber>();
			List<PhotonActorNumber> list2 = new List<PhotonActorNumber>();
			List<PhotonActorNumber> list3 = new List<PhotonActorNumber>();
			PeerSendOutcome[] array = obj;
			for (int j = 0; j < array.Length; j++)
			{
				PeerSendOutcome peerSendOutcome = array[j];
				switch (peerSendOutcome.Result)
				{
				case PeerSendResult.Completed:
					list.Add(peerSendOutcome.Actor);
					break;
				case PeerSendResult.Fallback:
					list2.Add(peerSendOutcome.Actor);
					break;
				case PeerSendResult.Removed:
					list3.Add(peerSendOutcome.Actor);
					break;
				}
			}
			stopwatch.Stop();
			double totalSeconds = stopwatch.Elapsed.TotalSeconds;
			double num = ((totalSeconds <= 0.0) ? 0.0 : ((double)saveBytes.Count / 1024.0 / 1024.0 / totalSeconds));
			PFLog.Net.Log("[SteamSaveTransfer] Batch complete mode=" + (parallelSending ? "parallel" : "sequential") + " " + $"targets={targetActors.Count} steam={list.Count} photonFallback={list2.Count} " + $"removed={list3.Count} size={(double)saveBytes.Count / 1024.0 / 1024.0:0.00}MiB " + $"time={totalSeconds:0.000}s speed={num:0.000}MiB/s");
			return new SaveTransferStrategyResult(list, list2, list3);
		}
	}

	private void OnControl(PhotonActorNumber actor, ReadOnlySpan<byte> data)
	{
		if (data.Length != 23 || ReadUInt32(data, 0) != 1414744151)
		{
			PFLog.Net.Warning($"[SteamSaveTransfer] Invalid control frame from {actor}; length={data.Length}");
			return;
		}
		if (data[4] != 1)
		{
			PFLog.Net.Warning($"[SteamSaveTransfer] Unsupported protocol version {data[4]} from {actor}");
			return;
		}
		byte b = data[5];
		ulong num = ReadUInt64(data, 6);
		ulong num2 = ReadUInt64(data, 14);
		NackReason nackReason = (NackReason)data[22];
		TransferKey key = new TransferKey(actor, num);
		switch (b)
		{
		case 1:
			HandleQuery(actor, num, num2);
			break;
		case 2:
		{
			if (m_PongWaiters.TryGetValue(key, out TaskCompletionSource<ulong> value6))
			{
				if (num2 == 0L)
				{
					value6.TrySetException(new InvalidOperationException("Peer returned an invalid Steam ID"));
				}
				else
				{
					value6.TrySetResult(num2);
				}
			}
			break;
		}
		case 3:
		{
			if (m_CompleteWaiters.TryGetValue(key, out TaskCompletionSource<bool> value7))
			{
				value7.TrySetResult(result: true);
			}
			break;
		}
		case 8:
		{
			if (m_HeaderAckWaiters.TryGetValue(key, out TaskCompletionSource<bool> value8))
			{
				value8.TrySetResult(result: true);
			}
			break;
		}
		case 4:
		{
			InvalidOperationException exception = new InvalidOperationException($"Peer rejected Steam transfer: {nackReason}");
			if (m_PongWaiters.TryGetValue(key, out TaskCompletionSource<ulong> value2))
			{
				value2.TrySetException(exception);
			}
			if (m_HeaderAckWaiters.TryGetValue(key, out TaskCompletionSource<bool> value3))
			{
				value3.TrySetException(exception);
			}
			if (m_CompleteWaiters.TryGetValue(key, out TaskCompletionSource<bool> value4))
			{
				value4.TrySetException(exception);
			}
			break;
		}
		case 5:
		{
			ulong value5;
			bool flag = m_AcceptedReceiveIds.TryGetValue(actor.ActorNumber, out value5) && value5 == num;
			ReceiveState receive = m_Receive;
			if (receive != null && receive.HostActor == actor && receive.TransferId == num)
			{
				ResetReceiveProgressForFallback();
				CloseReceive(receive);
				PFLog.Net.Log($"[SteamSaveTransfer] Receive cancelled by actor {actor}");
			}
			SendControl(actor, 7, num, m_Transport.LocalUserId, flag ? NackReason.AlreadyCompleted : NackReason.None);
			break;
		}
		case 7:
		{
			if (m_CancelWaiters.TryGetValue(key, out TaskCompletionSource<bool> value))
			{
				value.TrySetResult(nackReason == NackReason.AlreadyCompleted);
			}
			break;
		}
		default:
			PFLog.Net.Warning($"[SteamSaveTransfer] Unknown control message {b} from {actor}");
			break;
		}
	}

	public bool TryHandleMessage(byte code, PhotonActorNumber player, ReadOnlySpan<byte> bytes)
	{
		if (code != 42)
		{
			return false;
		}
		try
		{
			OnControl(player, bytes);
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning("[SteamSaveTransfer] Control handling failed: " + ex.Message);
		}
		return true;
	}

	public void Update()
	{
		m_Transport.Update();
		ReceiveState receive = m_Receive;
		if (receive != null && !receive.Finalizing && DateTime.UtcNow - receive.LastActivityUtc >= TimeSpan.FromMilliseconds(90000.0))
		{
			RejectReceive(receive, NackReason.TransportFailed, "receive idle timeout");
		}
	}

	private void CancelReceive(PhotonActorNumber sourceActor)
	{
		ReceiveState receive = m_Receive;
		if (receive != null && receive.HostActor == sourceActor)
		{
			RejectReceive(receive, NackReason.GameRejected, "save download ended before Steam completion");
		}
	}

	public void BeginReceive(SaveTransferReceiveSession session)
	{
		if (m_ReceiveSession != null)
		{
			throw new InvalidOperationException("Steam save receiver is already registered");
		}
		m_ReceiveSession = session;
	}

	public void EndReceive(SaveTransferReceiveSession session)
	{
		if (m_ReceiveSession == session)
		{
			CancelReceive(session.SourceActor);
			m_ReceiveSession = null;
		}
	}

	public void OnPlayerLeftRoom(PhotonActorNumber actor)
	{
		SteamSavePeerLeftException exception = new SteamSavePeerLeftException(actor);
		FailWaitersForActor(actor, exception);
		m_AcceptedReceiveIds.Remove(actor.ActorNumber);
		if (m_PeerSteamIds.Remove(actor.ActorNumber, out var value))
		{
			m_Transport.CloseSession(value);
		}
		ReceiveState receive = m_Receive;
		if (receive != null && receive.HostActor == actor)
		{
			CloseReceive(receive);
		}
	}

	private void ResetSession(string reason)
	{
		OperationCanceledException exception = new OperationCanceledException("Steam save transfer reset: " + reason);
		foreach (TaskCompletionSource<ulong> value in m_PongWaiters.Values)
		{
			value.TrySetException(exception);
		}
		foreach (TaskCompletionSource<bool> value2 in m_HeaderAckWaiters.Values)
		{
			value2.TrySetException(exception);
		}
		foreach (TaskCompletionSource<bool> value3 in m_CompleteWaiters.Values)
		{
			value3.TrySetException(exception);
		}
		foreach (TaskCompletionSource<bool> value4 in m_CancelWaiters.Values)
		{
			value4.TrySetException(exception);
		}
		HashSet<ulong> hashSet = new HashSet<ulong>(m_OutgoingSteamIds.Values);
		m_PongWaiters.Clear();
		m_HeaderAckWaiters.Clear();
		m_CompleteWaiters.Clear();
		m_CancelWaiters.Clear();
		m_OutgoingSteamIds.Clear();
		m_AcceptedReceiveIds.Clear();
		m_PeerSteamIds.Clear();
		foreach (ulong item in hashSet)
		{
			m_Transport.DisallowSessionFrom(item);
			m_Transport.CloseSession(item);
		}
		ReceiveState receive = m_Receive;
		if (receive != null)
		{
			CloseReceive(receive);
		}
		m_Transport.CloseAllSessions();
		PFLog.Net.Log("[SteamSaveTransfer] Session reset: " + reason);
	}

	public void OnJoinedLobby()
	{
		ResetSession("joined lobby");
		WarmUp();
	}

	public void OnLeave()
	{
		ResetSession("left room");
	}

	public void Dispose()
	{
		OperationCanceledException exception = new OperationCanceledException("Steam save transfer disposed");
		foreach (TaskCompletionSource<ulong> value in m_PongWaiters.Values)
		{
			value.TrySetException(exception);
		}
		foreach (TaskCompletionSource<bool> value2 in m_HeaderAckWaiters.Values)
		{
			value2.TrySetException(exception);
		}
		foreach (TaskCompletionSource<bool> value3 in m_CompleteWaiters.Values)
		{
			value3.TrySetException(exception);
		}
		foreach (TaskCompletionSource<bool> value4 in m_CancelWaiters.Values)
		{
			value4.TrySetException(exception);
		}
		m_PongWaiters.Clear();
		m_HeaderAckWaiters.Clear();
		m_CompleteWaiters.Clear();
		m_CancelWaiters.Clear();
		m_OutgoingSteamIds.Clear();
		m_AcceptedReceiveIds.Clear();
		m_PeerSteamIds.Clear();
		ReceiveState receive = m_Receive;
		if (receive != null)
		{
			CloseReceive(receive);
		}
		m_ReceiveSession = null;
		m_Transport.Dispose();
	}

	private async Task<PeerSendOutcome> SendToActor(PhotonActorNumber actor, ArraySegment<byte> saveBytes, byte[] digest, IProgress<DataTransferProgressInfo> progress, CancellationToken cancellationToken)
	{
		IProgress<DataTransferProgressInfo> progress = progress;
		if (!IsActorInRoom(actor))
		{
			return new PeerSendOutcome(actor, PeerSendResult.Removed);
		}
		PeerTransfer peer = null;
		int reportedBytes = 0;
		try
		{
			peer = await ResolvePeer(actor, cancellationToken);
			await SendToPeer(peer, saveBytes, digest, delegate(int current)
			{
				int progressChange = current - reportedBytes;
				reportedBytes = current;
				progress.Report(new DataTransferProgressInfo(progressChange, current, saveBytes.Count));
			}, cancellationToken);
			PFLog.Net.Log($"[SteamSaveTransfer] Actor {actor} accepted verified Steam bytes");
			return new PeerSendOutcome(actor, PeerSendResult.Completed);
		}
		catch (SteamSavePeerLeftException)
		{
			PFLog.Net.Log($"[SteamSaveTransfer] Actor {actor} left; removed from transfer targets");
			return new PeerSendOutcome(actor, PeerSendResult.Removed);
		}
		catch (SteamTransferAlreadyCompletedException)
		{
			return new PeerSendOutcome(actor, PeerSendResult.Completed);
		}
		catch (OperationCanceledException)
		{
			if (peer != null)
			{
				await CancelPeerAsync(peer, NackReason.TransportFailed);
			}
			throw;
		}
		catch (SteamFallbackUnsafeException)
		{
			throw;
		}
		catch (Exception exception)
		{
			if (!IsActorInRoom(actor))
			{
				return new PeerSendOutcome(actor, PeerSendResult.Removed);
			}
			if (peer != null)
			{
				try
				{
					if (await CancelPeerAsync(peer, NackReason.TransportFailed))
					{
						return new PeerSendOutcome(actor, PeerSendResult.Completed);
					}
				}
				catch (Exception cancelException)
				{
					throw new SteamFallbackUnsafeException(actor, exception, cancelException);
				}
			}
			PFLog.Net.Warning($"[SteamSaveTransfer] Actor {actor} will use Photon: {exception.Message}");
			return new PeerSendOutcome(actor, PeerSendResult.Fallback);
		}
	}

	private async Task<PeerTransfer> ResolvePeer(PhotonActorNumber actor, CancellationToken cancellationToken)
	{
		ulong transferId = (ulong)Interlocked.Increment(ref m_NextTransferId);
		TransferKey key = new TransferKey(actor, transferId);
		TaskCompletionSource<ulong> taskCompletionSource = new TaskCompletionSource<ulong>(TaskCreationOptions.RunContinuationsAsynchronously);
		m_PongWaiters.Add(key, taskCompletionSource);
		bool querySent = false;
		try
		{
			PeerTransfer result = default(PeerTransfer);
			try
			{
				if (!SendControl(actor, 1, transferId, m_Transport.LocalUserId, NackReason.None))
				{
					throw new SendMessageFailException("Steam transfer query send failed");
				}
				querySent = true;
				ulong num = await WithTimeout(taskCompletionSource.Task, 3000, cancellationToken);
				m_PeerSteamIds[actor.ActorNumber] = num;
				result = new PeerTransfer(actor, transferId, num);
				return result;
			}
			catch (Exception ex)
			{
				Exception exception = ex;
				if (exception is SteamSavePeerLeftException || !IsActorInRoom(actor))
				{
					throw new SteamSavePeerLeftException(actor);
				}
				if (querySent)
				{
					bool flag;
					try
					{
						flag = await ConfirmCancelAsync(actor, transferId, NackReason.TransportFailed);
					}
					catch (Exception cancelException)
					{
						throw new SteamFallbackUnsafeException(actor, exception, cancelException);
					}
					if (flag)
					{
						throw new SteamTransferAlreadyCompletedException(actor);
					}
				}
				ExceptionDispatchInfo.Capture((ex as Exception) ?? throw ex).Throw();
			}
			return result;
		}
		finally
		{
			m_PongWaiters.Remove(key);
		}
	}

	private async Task SendToPeer(PeerTransfer peer, ArraySegment<byte> bytes, byte[] digest, Action<int> reportProgress, CancellationToken cancellationToken)
	{
		TransferKey key = new TransferKey(peer.Actor, peer.TransferId);
		TaskCompletionSource<bool> headerAck = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		TaskCompletionSource<bool> complete = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		bool completed = false;
		m_HeaderAckWaiters.Add(key, headerAck);
		m_CompleteWaiters.Add(key, complete);
		m_OutgoingSteamIds.Add(key, peer.SteamId);
		m_Transport.AllowSessionFrom(peer.SteamId);
		try
		{
			byte[] array = new byte[50];
			WriteUInt32(array, 0, 1414744151u);
			array[4] = 1;
			array[5] = 1;
			WriteUInt64(array, 6, peer.TransferId);
			WriteInt32(array, 14, bytes.Count);
			Buffer.BlockCopy(digest, 0, array, 18, digest.Length);
			await SendFrameWithBackpressureAsync(peer.SteamId, array, array.Length, "header", cancellationToken);
			try
			{
				await WithTimeout(headerAck.Task, 5000, cancellationToken);
			}
			catch (TimeoutException innerException)
			{
				throw new TimeoutException("Steam header acknowledgement timeout", innerException);
			}
			int offset = 0;
			int sent = 0;
			int chunkNumber = 0;
			while (offset < bytes.Count)
			{
				cancellationToken.ThrowIfCancellationRequested();
				int payloadLength = Math.Min(262144, bytes.Count - offset);
				int num = 18 + payloadLength;
				byte[] frame = ArrayPool<byte>.Shared.Rent(num);
				try
				{
					WriteUInt32(frame, 0, 1414744151u);
					frame[4] = 1;
					frame[5] = 2;
					WriteUInt64(frame, 6, peer.TransferId);
					WriteInt32(frame, 14, offset);
					Buffer.BlockCopy(bytes.Array, bytes.Offset + offset, frame, 18, payloadLength);
					await SendFrameWithBackpressureAsync(peer.SteamId, frame, num, "data", cancellationToken);
				}
				finally
				{
					ArrayPool<byte>.Shared.Return(frame);
				}
				offset += payloadLength;
				sent += payloadLength;
				reportProgress(sent);
				int num2 = chunkNumber + 1;
				chunkNumber = num2;
				if ((num2 & 7) == 0)
				{
					await Task.Yield();
				}
			}
			int completionTimeout = GetCompletionTimeoutMilliseconds(bytes.Count);
			int waitedMilliseconds = 0;
			do
			{
				if (await Task.WhenAny(complete.Task, Task.Delay(2000, cancellationToken)) == complete.Task)
				{
					await complete.Task;
					completed = true;
					return;
				}
				cancellationToken.ThrowIfCancellationRequested();
				waitedMilliseconds += 2000;
				if (waitedMilliseconds < completionTimeout && waitedMilliseconds % 10000 == 0)
				{
					SendControl(peer.Actor, 1, peer.TransferId, m_Transport.LocalUserId, NackReason.None);
				}
			}
			while (waitedMilliseconds < completionTimeout);
			throw new TimeoutException("Steam peer completion timeout");
		}
		finally
		{
			m_HeaderAckWaiters.Remove(key);
			m_CompleteWaiters.Remove(key);
			m_OutgoingSteamIds.Remove(key);
			m_Transport.DisallowSessionFrom(peer.SteamId);
			if (completed)
			{
				m_Transport.ScheduleIdleClose(peer.SteamId);
			}
			else
			{
				m_Transport.CloseSession(peer.SteamId);
			}
		}
	}

	private void HandleQuery(PhotonActorNumber actor, ulong transferId, ulong hostSteamId)
	{
		if (m_AcceptedReceiveIds.TryGetValue(actor.ActorNumber, out var value) && value == transferId)
		{
			SendCompletionRepeated(actor, transferId);
			PFLog.Net.Log($"[SteamSaveTransfer] Replayed completion for transfer {transferId} to actor {actor}");
			return;
		}
		ReceiveState receive = m_Receive;
		if (receive != null)
		{
			if (receive.HostActor == actor && receive.TransferId == transferId)
			{
				receive.LastActivityUtc = DateTime.UtcNow;
				SendControl(actor, 2, transferId, m_Transport.LocalUserId, NackReason.None);
			}
			else
			{
				SendControl(actor, 4, transferId, m_Transport.LocalUserId, NackReason.Busy);
			}
			return;
		}
		if (!SteamSaveTransferSettings.Enabled || hostSteamId == 0L || !m_Transport.EnsureInitialized())
		{
			SendControl(actor, 4, transferId, 0uL, NackReason.TransportUnavailable);
			return;
		}
		m_PeerSteamIds[actor.ActorNumber] = hostSteamId;
		SaveTransferReceiveSession receiveSession = m_ReceiveSession;
		if (receiveSession == null || receiveSession.SourceActor != actor || !receiveSession.TryGetExpectedLength(out var length))
		{
			SendControl(actor, 4, transferId, m_Transport.LocalUserId, NackReason.GameRejected);
			return;
		}
		IDisposable transportTuning = m_Transport.AcquireTransferTuning();
		m_Receive = new ReceiveState(actor, hostSteamId, transferId, length, receiveSession.Progress, receiveSession, transportTuning);
		m_Transport.AllowSessionFrom(hostSteamId);
		if (!SendControl(actor, 2, transferId, m_Transport.LocalUserId, NackReason.None))
		{
			CloseReceive(m_Receive);
		}
		else
		{
			PFLog.Net.Log($"[SteamSaveTransfer] Armed save receive actor={actor} " + $"transfer={transferId} size={length / 1024}KB");
		}
	}

	private void OnSteamMessage(ulong senderSteamId, byte[] message, int messageLength)
	{
		try
		{
			ReceiveState receive = m_Receive;
			if (receive != null && senderSteamId == receive.HostSteamId && messageLength >= 18 && ReadUInt32(message, 0) == 1414744151 && message[4] == 1 && ReadUInt64(message, 6) == receive.TransferId)
			{
				switch (message[5])
				{
				case 1:
					receive.LastActivityUtc = DateTime.UtcNow;
					ReceiveHeader(receive, message, messageLength);
					break;
				case 2:
					receive.LastActivityUtc = DateTime.UtcNow;
					ReceiveData(receive, message, messageLength);
					break;
				default:
					RejectReceive(receive, NackReason.InvalidFrame, "unknown Steam frame type");
					break;
				}
			}
		}
		catch (Exception ex)
		{
			ReceiveState receive2 = m_Receive;
			if (receive2 != null)
			{
				RejectReceive(receive2, NackReason.InvalidFrame, "receiver exception: " + ex.Message);
			}
		}
	}

	private void ReceiveHeader(ReceiveState receive, byte[] message, int messageLength)
	{
		if (messageLength != 50 || receive.Buffer != null || receive.Finalizing)
		{
			RejectReceive(receive, NackReason.InvalidFrame, "invalid or duplicate header");
			return;
		}
		int num = ReadInt32(message, 14);
		if (num <= 0 || num > 536870912 || num != receive.ExpectedTotal)
		{
			RejectReceive(receive, NackReason.InvalidSize, $"declared size {num}, expected {receive.ExpectedTotal}");
			return;
		}
		receive.Buffer = new byte[num];
		receive.ExpectedHash = new byte[32];
		Buffer.BlockCopy(message, 18, receive.ExpectedHash, 0, receive.ExpectedHash.Length);
		receive.Received = 0;
		if (!SendControl(receive.HostActor, 8, receive.TransferId, m_Transport.LocalUserId, NackReason.None))
		{
			RejectReceive(receive, NackReason.TransportFailed, "failed to acknowledge Steam header");
		}
	}

	private void ReceiveData(ReceiveState receive, byte[] message, int messageLength)
	{
		if (receive.Buffer == null || receive.Finalizing || messageLength <= 18)
		{
			RejectReceive(receive, NackReason.InvalidFrame, "data arrived before header");
			return;
		}
		int num = ReadInt32(message, 14);
		int num2 = messageLength - 18;
		if (num != receive.Received || num2 > 262144 || num2 > receive.ExpectedTotal - receive.Received)
		{
			RejectReceive(receive, NackReason.InvalidFrame, $"offset {num}, expected {receive.Received}, payload {num2}");
			return;
		}
		Buffer.BlockCopy(message, 18, receive.Buffer, num, num2);
		receive.Received += num2;
		ReportProgressNoThrow(receive.Progress, num2, receive.Received, receive.ExpectedTotal);
		if (receive.Received == receive.ExpectedTotal)
		{
			CompleteReceive(receive);
		}
	}

	private async void CompleteReceive(ReceiveState receive)
	{
		ReceiveState receive = receive;
		if (receive.Finalizing || receive.Buffer == null || receive.ExpectedHash == null)
		{
			return;
		}
		receive.Finalizing = true;
		try
		{
			byte[] left = await Task.Run(() => ComputeHash(receive.Buffer));
			if (m_Receive == receive)
			{
				if (!FixedTimeEquals(left, receive.ExpectedHash))
				{
					RejectReceive(receive, NackReason.Checksum, "SHA-256 mismatch");
					return;
				}
				if (!receive.Session.TryComplete(receive.Buffer))
				{
					RejectReceive(receive, NackReason.GameRejected, "SaveNetManager rejected verified bytes");
					return;
				}
				m_AcceptedReceiveIds[receive.HostActor.ActorNumber] = receive.TransferId;
				SendCompletionRepeated(receive.HostActor, receive.TransferId);
				PFLog.Net.Log("[SteamSaveTransfer] Verified save download; " + $"size={receive.ExpectedTotal / 1024}KB");
				CloseReceive(receive, scheduleIdleClose: true);
			}
		}
		catch (Exception ex)
		{
			if (m_Receive == receive)
			{
				RejectReceive(receive, NackReason.GameRejected, "completion exception: " + ex.Message);
			}
		}
	}

	private void RejectReceive(ReceiveState receive, NackReason reason, string detail)
	{
		if (m_Receive == receive)
		{
			ResetReceiveProgressForFallback();
			SendControl(receive.HostActor, 4, receive.TransferId, m_Transport.LocalUserId, reason);
			PFLog.Net.Warning($"[SteamSaveTransfer] Rejected save transfer {receive.TransferId}: " + detail + "; using Photon");
			CloseReceive(receive);
		}
	}

	private void ResetReceiveProgressForFallback()
	{
		try
		{
			m_Receive?.Session?.ResetProgress();
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning("[SteamSaveTransfer] Failed to reset progress for Photon fallback: " + ex.Message);
		}
	}

	private void CloseReceive(ReceiveState? receive, bool scheduleIdleClose = false)
	{
		if (receive != null)
		{
			if (m_Receive == receive)
			{
				m_Receive = null;
			}
			m_Transport.DisallowSessionFrom(receive.HostSteamId);
			if (scheduleIdleClose)
			{
				m_Transport.ScheduleIdleClose(receive.HostSteamId);
			}
			else
			{
				m_Transport.CloseSession(receive.HostSteamId);
			}
			receive.TransportTuning.Dispose();
		}
	}

	private async Task<bool> CancelPeerAsync(PeerTransfer peer, NackReason reason)
	{
		try
		{
			return await ConfirmCancelAsync(peer.Actor, peer.TransferId, reason);
		}
		finally
		{
			m_Transport.DisallowSessionFrom(peer.SteamId);
			m_Transport.CloseSession(peer.SteamId);
		}
	}

	private async Task<bool> ConfirmCancelAsync(PhotonActorNumber actor, ulong transferId, NackReason reason)
	{
		TransferKey key = new TransferKey(actor, transferId);
		TaskCompletionSource<bool> taskCompletionSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		m_CancelWaiters.Add(key, taskCompletionSource);
		try
		{
			if (!SendControl(actor, 5, transferId, m_Transport.LocalUserId, reason))
			{
				throw new SendMessageFailException("Steam transfer cancellation send failed");
			}
			return await WithTimeout(taskCompletionSource.Task, 3000, CancellationToken.None);
		}
		finally
		{
			m_CancelWaiters.Remove(key);
		}
	}

	private void OnSteamSessionFailed(ulong steamId)
	{
		InvalidOperationException exception = new InvalidOperationException("Steam networking session failed");
		List<TransferKey> list = new List<TransferKey>();
		foreach (KeyValuePair<TransferKey, ulong> outgoingSteamId in m_OutgoingSteamIds)
		{
			if (outgoingSteamId.Value == steamId)
			{
				list.Add(outgoingSteamId.Key);
			}
		}
		foreach (TransferKey item in list)
		{
			if (m_HeaderAckWaiters.TryGetValue(item, out TaskCompletionSource<bool> value))
			{
				value.TrySetException(exception);
			}
			if (m_CompleteWaiters.TryGetValue(item, out TaskCompletionSource<bool> value2))
			{
				value2.TrySetException(exception);
			}
		}
		ReceiveState receive = m_Receive;
		if (receive != null && receive.HostSteamId == steamId)
		{
			RejectReceive(receive, NackReason.TransportFailed, "Steam networking session failed");
		}
	}

	private void FailWaitersForActor(PhotonActorNumber actor, Exception exception)
	{
		foreach (KeyValuePair<TransferKey, TaskCompletionSource<ulong>> pongWaiter in m_PongWaiters)
		{
			if (pongWaiter.Key.Actor == actor)
			{
				pongWaiter.Value.TrySetException(exception);
			}
		}
		foreach (KeyValuePair<TransferKey, TaskCompletionSource<bool>> headerAckWaiter in m_HeaderAckWaiters)
		{
			if (headerAckWaiter.Key.Actor == actor)
			{
				headerAckWaiter.Value.TrySetException(exception);
			}
		}
		foreach (KeyValuePair<TransferKey, TaskCompletionSource<bool>> completeWaiter in m_CompleteWaiters)
		{
			if (completeWaiter.Key.Actor == actor)
			{
				completeWaiter.Value.TrySetException(exception);
			}
		}
		foreach (KeyValuePair<TransferKey, TaskCompletionSource<bool>> cancelWaiter in m_CancelWaiters)
		{
			if (cancelWaiter.Key.Actor == actor)
			{
				cancelWaiter.Value.TrySetException(exception);
			}
		}
	}

	private bool SendControl(PhotonActorNumber actor, byte type, ulong transferId, ulong steamId, NackReason reason)
	{
		byte[] array = new byte[23];
		WriteUInt32(array, 0, 1414744151u);
		array[4] = 1;
		array[5] = type;
		WriteUInt64(array, 6, transferId);
		WriteUInt64(array, 14, steamId);
		array[22] = (byte)reason;
		return SendControlFrame(actor, type, array);
	}

	private bool SendControlFrame(PhotonActorNumber actor, byte type, byte[] frame)
	{
		try
		{
			return m_PhotonManager.SendMessageTo(actor, 42, frame, 0, frame.Length);
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning($"[SteamSaveTransfer] Control send failed; actor={actor} type={type}: {ex.Message}");
			return false;
		}
	}

	private void SendCompletionRepeated(PhotonActorNumber actor, ulong transferId)
	{
		for (int i = 0; i < 3; i++)
		{
			SendControl(actor, 3, transferId, m_Transport.LocalUserId, NackReason.None);
		}
	}

	private async Task SendFrameWithBackpressureAsync(ulong steamId, byte[] frame, int length, string frameKind, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		int backpressureStarted = Environment.TickCount;
		SteamSendResult steamSendResult;
		while ((steamSendResult = m_Transport.Send(steamId, frame, length)) == SteamSendResult.Backpressure)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (Environment.TickCount - backpressureStarted >= 60000)
			{
				throw new TimeoutException("Steam " + frameKind + " send backpressure did not clear");
			}
			await Task.Delay(4, cancellationToken);
		}
		if (steamSendResult != 0)
		{
			throw new InvalidOperationException($"Steam {frameKind} send failed: {steamSendResult}");
		}
	}

	private static void ReportProgressNoThrow(IProgress<DataTransferProgressInfo>? progress, int delta, int current, int total)
	{
		try
		{
			progress?.Report(new DataTransferProgressInfo(delta, current, total));
		}
		catch (Exception ex)
		{
			PFLog.Net.Warning("[SteamSaveTransfer] Progress callback failed: " + ex.Message);
		}
	}

	private static byte[] ComputeHash(ArraySegment<byte> bytes)
	{
		using SHA256 sHA = SHA256.Create();
		return sHA.ComputeHash(bytes.Array, bytes.Offset, bytes.Count);
	}

	private static byte[] ComputeHash(byte[] bytes)
	{
		using SHA256 sHA = SHA256.Create();
		return sHA.ComputeHash(bytes);
	}

	private static bool FixedTimeEquals(byte[] left, byte[] right)
	{
		if (left.Length != right.Length)
		{
			return false;
		}
		int num = 0;
		for (int i = 0; i < left.Length; i++)
		{
			num |= left[i] ^ right[i];
		}
		return num == 0;
	}

	private static int GetCompletionTimeoutMilliseconds(int saveBytes)
	{
		long val = (long)saveBytes * 1000L / 262144 + 30000;
		return (int)Math.Min(600000L, Math.Max(90000L, val));
	}

	private bool IsActorInRoom(PhotonActorNumber actor)
	{
		foreach (PlayerInfo allPlayer in m_PhotonManager.AllPlayers)
		{
			if (allPlayer.Player == actor)
			{
				return true;
			}
		}
		return false;
	}

	private static void WriteInt32(byte[] buffer, int offset, int value)
	{
		WriteUInt32(buffer, offset, (uint)value);
	}

	private static void WriteUInt32(byte[] buffer, int offset, uint value)
	{
		buffer[offset] = (byte)value;
		buffer[offset + 1] = (byte)(value >> 8);
		buffer[offset + 2] = (byte)(value >> 16);
		buffer[offset + 3] = (byte)(value >> 24);
	}

	private static void WriteUInt64(byte[] buffer, int offset, ulong value)
	{
		for (int i = 0; i < 8; i++)
		{
			buffer[offset + i] = (byte)(value >> i * 8);
		}
	}

	private static int ReadInt32(byte[] buffer, int offset)
	{
		return (int)ReadUInt32(buffer, offset);
	}

	private static uint ReadUInt32(byte[] buffer, int offset)
	{
		return (uint)(buffer[offset] | (buffer[offset + 1] << 8) | (buffer[offset + 2] << 16) | (buffer[offset + 3] << 24));
	}

	private static uint ReadUInt32(ReadOnlySpan<byte> buffer, int offset)
	{
		return (uint)(buffer[offset] | (buffer[offset + 1] << 8) | (buffer[offset + 2] << 16) | (buffer[offset + 3] << 24));
	}

	private static ulong ReadUInt64(ReadOnlySpan<byte> buffer, int offset)
	{
		ulong num = 0uL;
		for (int i = 0; i < 8; i++)
		{
			num |= (ulong)buffer[offset + i] << i * 8;
		}
		return num;
	}

	private static ulong ReadUInt64(byte[] buffer, int offset)
	{
		ulong num = 0uL;
		for (int i = 0; i < 8; i++)
		{
			num |= (ulong)buffer[offset + i] << i * 8;
		}
		return num;
	}

	private static async Task<T> WithTimeout<T>(Task<T> task, int milliseconds, CancellationToken cancellationToken)
	{
		using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		if (await Task.WhenAny(task, Task.Delay(milliseconds, timeout.Token)) != task)
		{
			cancellationToken.ThrowIfCancellationRequested();
			throw new TimeoutException($"Steam transfer step timed out after {milliseconds}ms");
		}
		timeout.Cancel();
		return await task;
	}
}
