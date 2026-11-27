using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ExitGames.Client.Photon;
using Photon.Realtime;
using UnityEngine;

namespace Kingmaker.Networking;

public abstract class DataSender
{
	private const byte DataSendCode = 31;

	private const byte CancelCode = 32;

	private readonly RaiseEventOptions m_EventOptions;

	private readonly CancellationToken m_InterruptSendingCancellationToken;

	private readonly CancellationToken m_FullStopSendingCancellationToken;

	private readonly IProgress<DataTransferProgressInfo> m_Progress;

	protected readonly PhotonManager m_Sender;

	private readonly byte m_SendMetaCode;

	private readonly int m_MaxPacketSize;

	private readonly bool m_LogPacketProgress;

	protected readonly StreamsController m_StreamsController;

	protected readonly int m_UniqueNumber;

	private int m_Offset;

	protected DataSender(List<PhotonActorNumber> targetActors, int uniqueNumber, PhotonManager sender, byte sendMetaCode, CancellationToken interruptSendingCancellationToken, CancellationToken fullStopSendingCancellationToken, IProgress<DataTransferProgressInfo> progress = null, int maxPacketSize = -1, int streamsCount = -1, bool logPacketProgress = true)
	{
		m_InterruptSendingCancellationToken = interruptSendingCancellationToken;
		m_FullStopSendingCancellationToken = fullStopSendingCancellationToken;
		m_Progress = progress;
		m_UniqueNumber = uniqueNumber;
		m_Sender = sender;
		m_SendMetaCode = sendMetaCode;
		m_MaxPacketSize = ((maxPacketSize == -1) ? SaveMetaData.MaxPacketSize : maxPacketSize);
		m_LogPacketProgress = logPacketProgress;
		if (m_MaxPacketSize <= 0)
		{
			throw new ArgumentOutOfRangeException("maxPacketSize", m_MaxPacketSize, "Packet size must be positive");
		}
		m_StreamsController = new StreamsController(targetActors, streamsCount, logPacketProgress);
		m_EventOptions = new RaiseEventOptions
		{
			TargetActors = targetActors.Select((PhotonActorNumber a) => a.ActorNumber).ToArray()
		};
	}

	public virtual async Task Send()
	{
		CancellationToken interruptSendingCancellationToken = m_InterruptSendingCancellationToken;
		interruptSendingCancellationToken.ThrowIfCancellationRequested();
		interruptSendingCancellationToken = m_FullStopSendingCancellationToken;
		interruptSendingCancellationToken.ThrowIfCancellationRequested();
		using (ByteArraySlice metaMessage = GetMetaPackage())
		{
			using (m_StreamsController.InitAllPlayersReadyTcs(m_FullStopSendingCancellationToken, 0, m_UniqueNumber))
			{
				if (!m_Sender.SendMessage(m_SendMetaCode, metaMessage.Buffer, metaMessage.Offset, metaMessage.Count, m_EventOptions))
				{
					throw new SendMessageFailException($"Failed send meta [{m_SendMetaCode}], N={m_UniqueNumber}");
				}
				await m_StreamsController.WaitAllStreams();
			}
		}
		ArraySegment<byte> bytes = GetMainPartBytes();
		if (bytes == null)
		{
			return;
		}
		Report(0, 0, bytes.Count);
		int offset = 0;
		int index = 0;
		while (offset < bytes.Count)
		{
			await CheckCancel();
			while (PhotonManager.Cheat.PauseDataSending)
			{
				await Task.Delay(33, m_FullStopSendingCancellationToken);
			}
			await m_StreamsController.WaitAnyStream();
			int maxPacketSize = GetMaxPacketSize();
			if (maxPacketSize <= 0)
			{
				throw new InvalidOperationException($"Packet size must be positive, actual={maxPacketSize}");
			}
			int num = Mathf.Min(bytes.Count - offset, maxPacketSize);
			ArraySegment<byte> arraySegment = bytes.Slice(offset, num);
			using (m_StreamsController.InitAllPlayersReadyTcs(m_FullStopSendingCancellationToken, m_Offset, m_UniqueNumber))
			{
				m_Offset += num;
				if (!m_Sender.SendMessage(31, arraySegment.Array, arraySegment.Offset, arraySegment.Count, m_EventOptions))
				{
					throw new SendMessageFailException($"Failed to send data (package #{index + 1}), N={m_UniqueNumber}");
				}
				Report(num, m_Offset, bytes.Count);
				offset += num;
				if (m_LogPacketProgress)
				{
					PFLog.Net.Log($"[DataSender.Send] PacketType.{(byte)31} message was send. Bytes: {offset}/{bytes.Count}, #{index + 1} N={m_UniqueNumber}");
				}
			}
			int num2 = index + 1;
			index = num2;
		}
		await m_StreamsController.WaitAllStreams();
		await WaitForReceiverCompletion();
		async Task CheckCancel()
		{
			CancellationToken interruptSendingCancellationToken2 = m_InterruptSendingCancellationToken;
			if (interruptSendingCancellationToken2.IsCancellationRequested)
			{
				await m_StreamsController.WaitAllStreams();
				PFLog.Net.Error($"[DataSender.Send] Send cancel, N={m_UniqueNumber}");
				if (!m_Sender.SendMessage(32, null, 0, 0, m_EventOptions))
				{
					throw new SendMessageFailException($"Failed send cancel [{(byte)32}], N={m_UniqueNumber}");
				}
				interruptSendingCancellationToken2 = m_InterruptSendingCancellationToken;
				interruptSendingCancellationToken2.ThrowIfCancellationRequested();
			}
		}
	}

	public virtual void OnAck(PhotonActorNumber player, ReadOnlySpan<byte> bytes)
	{
		if (!AckPacketHelper.TryGetOffset(player, m_UniqueNumber, bytes, out var currentOffset))
		{
			m_StreamsController.Failed(new DataReceiveException($"Invalid ack offset from {player}"));
		}
		else
		{
			m_StreamsController.OnAck(player, currentOffset);
		}
	}

	public virtual void OnPlayerLeftRoom(PhotonActorNumber player)
	{
		m_StreamsController.OnPlayerLeftRoom(player);
	}

	protected abstract ByteArraySlice GetMetaPackage();

	protected abstract ArraySegment<byte> GetMainPartBytes();

	protected virtual int GetMaxPacketSize()
	{
		return m_MaxPacketSize;
	}

	protected virtual Task WaitForReceiverCompletion()
	{
		return Task.CompletedTask;
	}

	private void Report(int change, int current, int full)
	{
		m_Progress?.Report(new DataTransferProgressInfo(change, current, full));
	}
}
