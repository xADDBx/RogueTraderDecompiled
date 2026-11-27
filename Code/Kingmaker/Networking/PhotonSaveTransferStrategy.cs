using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Kingmaker.Networking;

internal sealed class PhotonSaveTransferStrategy : ISaveTransferStrategy, IDisposable
{
	private readonly DataTransporter m_DataTransporter;

	private SaveTransferReceiveSession m_ReceiveSession;

	public SaveTransferTransport Transport => SaveTransferTransport.Photon;

	public bool IsBusy => m_DataTransporter.IsBusy;

	internal PhotonSaveTransferStrategy(DataTransporter dataTransporter)
	{
		m_DataTransporter = dataTransporter;
	}

	public async Task<SaveTransferStrategyResult> Send(List<PhotonActorNumber> targetActors, ArraySegment<byte> saveBytes, SaveTransferProgressTracker progress, CancellationToken cancellationToken)
	{
		return SaveTransferStrategyResult.Completed(targetActors, await m_DataTransporter.SendSaveViaPhoton(targetActors, saveBytes, cancellationToken, progress.ForTargets(targetActors)));
	}

	public void BeginReceive(SaveTransferReceiveSession session)
	{
		if (m_ReceiveSession != null)
		{
			throw new InvalidOperationException("Photon save receiver is already registered");
		}
		m_DataTransporter.ReceiversFactory.Register(24, (DataTransporterReceiversFactory.Args args) => new SaveReceiver(args.SourcePlayer, args.Sender, delegate(byte[] data)
		{
			session.TryComplete(data);
		}, session.Progress, session.CancellationToken));
		m_ReceiveSession = session;
	}

	public void EndReceive(SaveTransferReceiveSession session)
	{
		if (m_ReceiveSession == session)
		{
			m_DataTransporter.ReceiversFactory.Unregister(24);
			m_ReceiveSession = null;
		}
	}

	public bool TryHandleMessage(byte code, PhotonActorNumber player, ReadOnlySpan<byte> bytes)
	{
		return false;
	}

	public void Update()
	{
	}

	public void OnJoinedLobby()
	{
	}

	public void OnPlayerLeftRoom(PhotonActorNumber player)
	{
	}

	public void OnLeave()
	{
	}

	public void Dispose()
	{
	}
}
