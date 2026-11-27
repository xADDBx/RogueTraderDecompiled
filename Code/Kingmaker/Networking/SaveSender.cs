using System;
using System.Collections.Generic;
using System.Threading;
using ExitGames.Client.Photon;

namespace Kingmaker.Networking;

public class SaveSender : DataSender
{
	private const int DefaultMaxPacketSize = 98304;

	private const int DefaultStreamsCount = 4;

	internal static int MaxPacketSize = 98304;

	internal static int StreamsCount = 4;

	private readonly ArraySegment<byte> m_SaveBytes;

	private int m_FallbackEnabled;

	internal bool FallbackEnabled => Volatile.Read(ref m_FallbackEnabled) != 0;

	public SaveSender(List<PhotonActorNumber> targetActors, ArraySegment<byte> saveBytes, int uniqueNumber, PhotonManager sender, CancellationToken interruptSendingCancellationToken, CancellationToken fullStopSendingCancellationToken, IProgress<DataTransferProgressInfo> progress)
		: base(targetActors, uniqueNumber, sender, 24, interruptSendingCancellationToken, fullStopSendingCancellationToken, progress, MaxPacketSize, StreamsCount)
	{
		m_SaveBytes = saveBytes;
	}

	protected override ByteArraySlice GetMetaPackage()
	{
		DataTransporterSaveMetaData value = default(DataTransporterSaveMetaData);
		value.SenderUniqueNumber = m_UniqueNumber;
		ArraySegment<byte> saveBytes = m_SaveBytes;
		value.Length = saveBytes.Count;
		return NetMessageSerializer.SerializeToSlice(value);
	}

	protected override ArraySegment<byte> GetMainPartBytes()
	{
		return m_SaveBytes;
	}

	public override void OnAck(PhotonActorNumber player, ReadOnlySpan<byte> bytes)
	{
		if (!AckPacketHelper.TryGetSaveOffset(player, m_UniqueNumber, bytes, out var currentOffset, out var fallbackRequired))
		{
			m_StreamsController.Failed(new DataReceiveException($"Invalid save ack offset from {player}"));
			return;
		}
		if (fallbackRequired)
		{
			EnableFallback($"requested by {player}");
		}
		m_StreamsController.OnAck(player, currentOffset);
	}

	protected override int GetMaxPacketSize()
	{
		if (!m_Sender.IsSaveTransferAckPumpHealthy)
		{
			EnableFallback("local ACK pump is unavailable");
		}
		if (!FallbackEnabled)
		{
			return base.GetMaxPacketSize();
		}
		return SaveMetaData.MaxPacketSize;
	}

	private void EnableFallback(string reason)
	{
		if (Interlocked.Exchange(ref m_FallbackEnabled, 1) == 0)
		{
			m_StreamsController.SetStreamsCount(StreamsController.DefaultStreamsCount);
			PFLog.Net.Log("[SaveSender] Falling back to vanilla Photon transfer: " + $"chunk={(double)SaveMetaData.MaxPacketSize / 1024.0:0.00}KB " + $"streams={StreamsController.DefaultStreamsCount}, reason={reason}.");
		}
	}
}
