using System;
using System.Buffers.Binary;

namespace Kingmaker.Networking;

public static class AckPacketHelper
{
	private const int AckPacketSize = 8;

	private const int SaveAckPacketSize = 9;

	private const byte SaveFallbackRequiredFlag = 1;

	private const byte KnownSaveFlags = 1;

	private static readonly byte[] SendBytesBuffer = new byte[8];

	private static readonly byte[] SaveSendBytesBuffer = new byte[9];

	public static (byte[] SendBytesBuffer, int Length) Make(int senderUniqueNumber, int currentLength)
	{
		BinaryPrimitives.WriteInt32BigEndian(SendBytesBuffer.AsSpan(0, 4), senderUniqueNumber);
		BinaryPrimitives.WriteInt32BigEndian(SendBytesBuffer.AsSpan(4, 4), currentLength);
		return (SendBytesBuffer: SendBytesBuffer, Length: 8);
	}

	public static (byte[] SendBytesBuffer, int Length) MakeSave(int senderUniqueNumber, int currentLength, bool fallbackRequired)
	{
		BinaryPrimitives.WriteInt32BigEndian(SaveSendBytesBuffer.AsSpan(0, 4), senderUniqueNumber);
		BinaryPrimitives.WriteInt32BigEndian(SaveSendBytesBuffer.AsSpan(4, 4), currentLength);
		SaveSendBytesBuffer[8] = (byte)(fallbackRequired ? 1 : 0);
		return (SendBytesBuffer: SaveSendBytesBuffer, Length: 9);
	}

	public static bool TryGetOffset(PhotonActorNumber player, int uniqueNumber, ReadOnlySpan<byte> bytes, out int currentOffset)
	{
		if (bytes.Length == 8)
		{
			return TryGetOffsetValues(player, uniqueNumber, bytes, out currentOffset);
		}
		PFLog.Net.Error($"[TryGetOffset] unexpected packet size! {bytes.Length}/{8}, {player}, N={uniqueNumber}");
		currentOffset = -1;
		return false;
	}

	public static bool TryGetSaveOffset(PhotonActorNumber player, int uniqueNumber, ReadOnlySpan<byte> bytes, out int currentOffset, out bool fallbackRequired)
	{
		fallbackRequired = false;
		if (bytes.Length == 8)
		{
			fallbackRequired = true;
			return TryGetOffset(player, uniqueNumber, bytes, out currentOffset);
		}
		currentOffset = -1;
		if (bytes.Length != 9)
		{
			PFLog.Net.Error($"[TryGetSaveOffset] unexpected packet size! {bytes.Length}/{9}, " + $"{player}, N={uniqueNumber}");
			return false;
		}
		if (!TryGetOffsetValues(player, uniqueNumber, bytes, out currentOffset))
		{
			return false;
		}
		byte b = bytes[8];
		if ((b & 0xFFFFFFFEu) != 0)
		{
			PFLog.Net.Error($"[TryGetSaveOffset] unexpected flags! flags={b}, {player}, N={uniqueNumber}");
			return false;
		}
		fallbackRequired = (b & 1) != 0;
		return true;
	}

	private static bool TryGetOffsetValues(PhotonActorNumber player, int uniqueNumber, ReadOnlySpan<byte> bytes, out int currentOffset)
	{
		int num = BinaryPrimitives.ReadInt32BigEndian(bytes);
		if (num != uniqueNumber)
		{
			PFLog.Net.Error($"[TryGetOffset] unexpected unique number! received={num}, N={uniqueNumber}");
			currentOffset = -1;
			return false;
		}
		currentOffset = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(4));
		if (currentOffset < 0)
		{
			PFLog.Net.Error($"[TryGetOffset] unexpected offset! Player #{player} offset={currentOffset}, N={uniqueNumber}");
			return false;
		}
		return true;
	}
}
