using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Kingmaker.Networking;

internal sealed class SaveTransferCoordinator : IDisposable
{
	private readonly ISaveTransferStrategy[] m_Strategies;

	private CancellationTokenSource m_SessionCancellationTokenSource = new CancellationTokenSource();

	private SaveTransferProgressTracker m_ActiveProgress;

	private SaveTransferReceiveSession m_ReceiveSession;

	internal bool IsBusy
	{
		get
		{
			if (m_ActiveProgress == null)
			{
				return m_Strategies.Any((ISaveTransferStrategy strategy) => strategy.IsBusy);
			}
			return true;
		}
	}

	internal SaveTransferCoordinator(PhotonManager photonManager, DataTransporter dataTransporter)
		: this(SaveTransferStrategyFactory.Create(photonManager, dataTransporter))
	{
	}

	internal SaveTransferCoordinator(ISaveTransferStrategy[] strategies)
	{
		if (strategies == null || strategies.Length == 0)
		{
			throw new ArgumentException("At least one save transfer strategy is required", "strategies");
		}
		m_Strategies = strategies;
	}

	internal async Task<SaveTransferResult> Send(List<PhotonActorNumber> targetActors, ArraySegment<byte> saveBytes, CancellationToken cancellationToken, IProgress<DataTransferProgressInfo> progress)
	{
		if (targetActors == null || targetActors.Count == 0)
		{
			throw new ArgumentException("At least one save transfer target is required", "targetActors");
		}
		if (saveBytes.Array == null || saveBytes.Count <= 0)
		{
			throw new ArgumentOutOfRangeException("saveBytes", saveBytes.Count, "Save payload must not be empty");
		}
		if (m_ActiveProgress != null)
		{
			throw new InvalidOperationException("A save transfer is already active");
		}
		using CancellationTokenSource linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, m_SessionCancellationTokenSource.Token);
		SaveTransferProgressTracker transferProgress = (m_ActiveProgress = new SaveTransferProgressTracker(targetActors, saveBytes.Count, progress));
		List<PhotonActorNumber> list = new List<PhotonActorNumber>(targetActors);
		List<string> usage = new List<string>(m_Strategies.Length);
		bool usedPhoton = false;
		bool photonFallbackEnabled = false;
		try
		{
			ISaveTransferStrategy[] strategies = m_Strategies;
			foreach (ISaveTransferStrategy strategy in strategies)
			{
				if (list.Count == 0)
				{
					break;
				}
				linkedCancellation.Token.ThrowIfCancellationRequested();
				SaveTransferStrategyResult saveTransferStrategyResult = await strategy.Send(list, saveBytes, transferProgress, linkedCancellation.Token);
				transferProgress.Complete(saveTransferStrategyResult.CompletedTargets);
				transferProgress.Remove(saveTransferStrategyResult.RemovedTargets);
				transferProgress.Reset(saveTransferStrategyResult.PendingTargets);
				if (saveTransferStrategyResult.CompletedTargets.Count > 0)
				{
					usage.Add($"{strategy.Transport}:{saveTransferStrategyResult.CompletedTargets.Count}");
					usedPhoton |= strategy.Transport == SaveTransferTransport.Photon;
				}
				if (strategy.Transport == SaveTransferTransport.Photon)
				{
					photonFallbackEnabled |= saveTransferStrategyResult.FallbackEnabled;
				}
				list = saveTransferStrategyResult.PendingTargets;
			}
			if (list.Count > 0)
			{
				throw new InvalidOperationException($"No save transfer strategy completed {list.Count} peer(s)");
			}
			return new SaveTransferResult((usage.Count == 0) ? "none" : string.Join("+", usage), usedPhoton, photonFallbackEnabled);
		}
		finally
		{
			if (m_ActiveProgress == transferProgress)
			{
				m_ActiveProgress = null;
			}
		}
	}

	internal void BeginReceive(SaveTransferReceiveSession session)
	{
		if (session == null)
		{
			throw new ArgumentNullException("session");
		}
		if (m_ReceiveSession != null)
		{
			throw new InvalidOperationException("A save receive session is already active");
		}
		int i = 0;
		try
		{
			for (m_ReceiveSession = session; i < m_Strategies.Length; i++)
			{
				m_Strategies[i].BeginReceive(session);
			}
		}
		catch
		{
			for (int num = i - 1; num >= 0; num--)
			{
				m_Strategies[num].EndReceive(session);
			}
			m_ReceiveSession = null;
			throw;
		}
	}

	internal void EndReceive(SaveTransferReceiveSession session)
	{
		if (m_ReceiveSession != session)
		{
			return;
		}
		for (int num = m_Strategies.Length - 1; num >= 0; num--)
		{
			try
			{
				m_Strategies[num].EndReceive(session);
			}
			catch (Exception ex)
			{
				PFLog.Net.Exception(ex);
			}
		}
		m_ReceiveSession = null;
	}

	internal void OnMessage(byte code, PhotonActorNumber player, ReadOnlySpan<byte> bytes)
	{
		ISaveTransferStrategy[] strategies = m_Strategies;
		for (int i = 0; i < strategies.Length; i++)
		{
			if (strategies[i].TryHandleMessage(code, player, bytes))
			{
				return;
			}
		}
		PFLog.Net.Error($"[SaveTransferCoordinator] Unhandled message code={code} from {player}");
	}

	internal void Update()
	{
		ISaveTransferStrategy[] strategies = m_Strategies;
		for (int i = 0; i < strategies.Length; i++)
		{
			strategies[i].Update();
		}
	}

	internal void OnJoinedLobby()
	{
		if (m_ReceiveSession != null)
		{
			EndReceive(m_ReceiveSession);
		}
		m_SessionCancellationTokenSource.Cancel();
		m_SessionCancellationTokenSource.Dispose();
		m_SessionCancellationTokenSource = new CancellationTokenSource();
		ISaveTransferStrategy[] strategies = m_Strategies;
		for (int i = 0; i < strategies.Length; i++)
		{
			strategies[i].OnJoinedLobby();
		}
	}

	internal void OnPlayerLeftRoom(PhotonActorNumber player)
	{
		m_ActiveProgress?.Remove(player);
		ISaveTransferStrategy[] strategies = m_Strategies;
		for (int i = 0; i < strategies.Length; i++)
		{
			strategies[i].OnPlayerLeftRoom(player);
		}
	}

	internal void OnLeave()
	{
		if (m_ReceiveSession != null)
		{
			EndReceive(m_ReceiveSession);
		}
		m_SessionCancellationTokenSource.Cancel();
		ISaveTransferStrategy[] strategies = m_Strategies;
		for (int i = 0; i < strategies.Length; i++)
		{
			strategies[i].OnLeave();
		}
	}

	public void Dispose()
	{
		if (m_ReceiveSession != null)
		{
			EndReceive(m_ReceiveSession);
		}
		m_SessionCancellationTokenSource.Cancel();
		m_SessionCancellationTokenSource.Dispose();
		ISaveTransferStrategy[] strategies = m_Strategies;
		for (int i = 0; i < strategies.Length; i++)
		{
			strategies[i].Dispose();
		}
	}
}
