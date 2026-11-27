using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Kingmaker.Networking;

internal interface ISaveTransferStrategy : IDisposable
{
	SaveTransferTransport Transport { get; }

	bool IsBusy { get; }

	Task<SaveTransferStrategyResult> Send(List<PhotonActorNumber> targetActors, ArraySegment<byte> saveBytes, SaveTransferProgressTracker progress, CancellationToken cancellationToken);

	void BeginReceive(SaveTransferReceiveSession session);

	void EndReceive(SaveTransferReceiveSession session);

	bool TryHandleMessage(byte code, PhotonActorNumber player, ReadOnlySpan<byte> bytes);

	void Update();

	void OnJoinedLobby();

	void OnPlayerLeftRoom(PhotonActorNumber player);

	void OnLeave();
}
