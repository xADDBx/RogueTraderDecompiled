using System;
using System.Threading;

namespace Kingmaker.Networking;

internal sealed class SaveTransferReceiveSession
{
	private readonly Func<int> m_GetExpectedLength;

	private readonly Func<byte[], bool> m_TryComplete;

	private readonly Action m_ResetProgress;

	internal PhotonActorNumber SourceActor { get; }

	internal IProgress<DataTransferProgressInfo> Progress { get; }

	internal CancellationToken CancellationToken { get; }

	internal SaveTransferReceiveSession(PhotonActorNumber sourceActor, IProgress<DataTransferProgressInfo> progress, CancellationToken cancellationToken, Func<int> getExpectedLength, Func<byte[], bool> tryComplete, Action resetProgress)
	{
		SourceActor = sourceActor;
		Progress = progress ?? throw new ArgumentNullException("progress");
		CancellationToken = cancellationToken;
		m_GetExpectedLength = getExpectedLength ?? throw new ArgumentNullException("getExpectedLength");
		m_TryComplete = tryComplete ?? throw new ArgumentNullException("tryComplete");
		m_ResetProgress = resetProgress ?? throw new ArgumentNullException("resetProgress");
	}

	internal bool TryGetExpectedLength(out int length)
	{
		length = m_GetExpectedLength();
		return length > 0;
	}

	internal bool TryComplete(byte[] bytes)
	{
		return m_TryComplete(bytes);
	}

	internal void ResetProgress()
	{
		m_ResetProgress();
	}
}
