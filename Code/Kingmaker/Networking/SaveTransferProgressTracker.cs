using System;
using System.Collections.Generic;
using System.Linq;

namespace Kingmaker.Networking;

internal sealed class SaveTransferProgressTracker
{
	private sealed class TargetProgress : IProgress<DataTransferProgressInfo>
	{
		private readonly SaveTransferProgressTracker m_Owner;

		private readonly PhotonActorNumber[] m_Players;

		internal TargetProgress(SaveTransferProgressTracker owner, PhotonActorNumber[] players)
		{
			m_Owner = owner;
			m_Players = players;
		}

		public void Report(DataTransferProgressInfo value)
		{
			m_Owner.Set(m_Players, value.CurrentProgress, allowComplete: false);
		}
	}

	private sealed class SequentialTargetsProgress : IProgress<DataTransferProgressInfo>
	{
		private readonly SaveTransferProgressTracker m_Owner;

		private readonly PhotonActorNumber[] m_Players;

		private readonly int m_TargetIndex;

		private readonly int m_TargetsCount;

		internal SequentialTargetsProgress(SaveTransferProgressTracker owner, PhotonActorNumber[] players, int targetIndex, int targetsCount)
		{
			m_Owner = owner;
			m_Players = players;
			m_TargetIndex = targetIndex;
			m_TargetsCount = targetsCount;
		}

		public void Report(DataTransferProgressInfo value)
		{
			int current = (int)(((long)m_TargetIndex * (long)m_Owner.m_Total + value.CurrentProgress) / m_TargetsCount);
			m_Owner.Set(m_Players, current, allowComplete: false);
		}
	}

	private readonly object m_Lock = new object();

	private readonly Dictionary<PhotonActorNumber, int> m_CurrentByPlayer = new Dictionary<PhotonActorNumber, int>();

	private readonly int m_Total;

	private readonly IProgress<DataTransferProgressInfo> m_Progress;

	private int m_Reported;

	internal SaveTransferProgressTracker(IEnumerable<PhotonActorNumber> players, int total, IProgress<DataTransferProgressInfo> progress)
	{
		m_Total = total;
		m_Progress = progress;
		foreach (PhotonActorNumber player in players)
		{
			m_CurrentByPlayer[player] = 0;
		}
	}

	internal IProgress<DataTransferProgressInfo> ForPlayer(PhotonActorNumber player)
	{
		return new TargetProgress(this, new PhotonActorNumber[1] { player });
	}

	internal IProgress<DataTransferProgressInfo> ForTargets(IEnumerable<PhotonActorNumber> players)
	{
		return new TargetProgress(this, players.ToArray());
	}

	internal IProgress<DataTransferProgressInfo> ForSequentialTargets(IEnumerable<PhotonActorNumber> players, int targetIndex, int targetsCount)
	{
		return new SequentialTargetsProgress(this, players.ToArray(), targetIndex, targetsCount);
	}

	internal void Complete(IEnumerable<PhotonActorNumber> players)
	{
		Set(players, m_Total, allowComplete: true);
	}

	internal void Reset(IEnumerable<PhotonActorNumber> players)
	{
		Set(players, 0, allowComplete: true);
	}

	internal void Remove(IEnumerable<PhotonActorNumber> players)
	{
		lock (m_Lock)
		{
			foreach (PhotonActorNumber player in players)
			{
				m_CurrentByPlayer.Remove(player);
			}
			PublishAggregate();
		}
	}

	internal void Remove(PhotonActorNumber player)
	{
		lock (m_Lock)
		{
			if (m_CurrentByPlayer.Remove(player))
			{
				PublishAggregate();
			}
		}
	}

	private void Set(IEnumerable<PhotonActorNumber> players, int current, bool allowComplete)
	{
		lock (m_Lock)
		{
			int val = (allowComplete ? m_Total : Math.Max(0, m_Total - 1));
			current = Math.Max(0, Math.Min(val, current));
			foreach (PhotonActorNumber player in players)
			{
				if (m_CurrentByPlayer.ContainsKey(player))
				{
					m_CurrentByPlayer[player] = current;
				}
			}
			PublishAggregate();
		}
	}

	private void PublishAggregate()
	{
		int num = m_Total;
		foreach (int value in m_CurrentByPlayer.Values)
		{
			if (value < num)
			{
				num = value;
			}
		}
		int num2 = num - m_Reported;
		if (num2 != 0)
		{
			m_Reported = num;
			m_Progress?.Report(new DataTransferProgressInfo(num2, num, m_Total));
		}
	}
}
