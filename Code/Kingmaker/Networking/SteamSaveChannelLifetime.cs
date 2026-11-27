using System;
using System.Collections.Generic;

namespace Kingmaker.Networking;

internal sealed class SteamSaveChannelLifetime
{
	private readonly HashSet<ulong> m_ExpectedPeers = new HashSet<ulong>();

	private readonly Dictionary<ulong, DateTime> m_IdleCloseDeadlines = new Dictionary<ulong, DateTime>();

	internal bool IsExpected(ulong steamId)
	{
		return m_ExpectedPeers.Contains(steamId);
	}

	internal void Allow(ulong steamId)
	{
		if (steamId != 0L)
		{
			m_IdleCloseDeadlines.Remove(steamId);
			m_ExpectedPeers.Add(steamId);
		}
	}

	internal void Disallow(ulong steamId)
	{
		m_ExpectedPeers.Remove(steamId);
	}

	internal void ScheduleIdleClose(ulong steamId, DateTime deadlineUtc)
	{
		if (steamId != 0L)
		{
			m_ExpectedPeers.Remove(steamId);
			m_IdleCloseDeadlines[steamId] = deadlineUtc;
		}
	}

	internal void Close(ulong steamId)
	{
		m_ExpectedPeers.Remove(steamId);
		m_IdleCloseDeadlines.Remove(steamId);
	}

	internal void DrainExpired(DateTime utcNow, List<ulong> result)
	{
		result.Clear();
		foreach (KeyValuePair<ulong, DateTime> idleCloseDeadline in m_IdleCloseDeadlines)
		{
			if (idleCloseDeadline.Value <= utcNow)
			{
				result.Add(idleCloseDeadline.Key);
			}
		}
		foreach (ulong item in result)
		{
			m_IdleCloseDeadlines.Remove(item);
		}
	}

	internal void DrainAll(List<ulong> result)
	{
		result.Clear();
		foreach (ulong expectedPeer in m_ExpectedPeers)
		{
			result.Add(expectedPeer);
		}
		foreach (ulong key in m_IdleCloseDeadlines.Keys)
		{
			if (!m_ExpectedPeers.Contains(key))
			{
				result.Add(key);
			}
		}
		m_ExpectedPeers.Clear();
		m_IdleCloseDeadlines.Clear();
	}
}
