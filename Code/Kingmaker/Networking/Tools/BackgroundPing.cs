using System;
using System.Diagnostics;
using System.Threading;
using Photon.Realtime;

namespace Kingmaker.Networking.Tools;

public class BackgroundPing : IDisposable
{
	private sealed class SaveTransferAckLease : IDisposable
	{
		public static readonly IDisposable Empty = new SaveTransferAckLease(null);

		private BackgroundPing m_Owner;

		public SaveTransferAckLease(BackgroundPing owner)
		{
			m_Owner = owner;
		}

		public void Dispose()
		{
			Interlocked.Exchange(ref m_Owner, null)?.StopSaveTransferAckPump();
		}
	}

	private const int SaveTransferAckIntervalMilliseconds = 8;

	private static readonly TimeSpan PingInterval = TimeSpan.FromMilliseconds(3000.0);

	private static readonly TimeSpan SaveTransferAckInterval = TimeSpan.FromMilliseconds(8.0);

	private readonly object m_TimerLock = new object();

	private readonly Timer m_Timer;

	private readonly LoadBalancingClient m_LoadBalancingClient;

	private readonly Stopwatch m_Stopwatch;

	private int m_SaveTransferAckLeases;

	private int m_AckCallbackActive;

	private int m_SaveTransferAckPumpFailed;

	private bool m_Disposed;

	internal static bool IsSaveTransferAckPumpEnabled { get; set; }

	public bool IsSaveTransferAckPumpHealthy
	{
		get
		{
			lock (m_TimerLock)
			{
				return !m_Disposed && m_SaveTransferAckLeases > 0 && Volatile.Read(ref m_SaveTransferAckPumpFailed) == 0;
			}
		}
	}

	public BackgroundPing(LoadBalancingClient loadBalancingClient)
	{
		m_LoadBalancingClient = loadBalancingClient;
		m_Timer = new Timer(OnTime, null, PingInterval, PingInterval);
		m_Stopwatch = new Stopwatch();
	}

	public void ResetTime()
	{
		Exception ex = null;
		lock (m_TimerLock)
		{
			if (m_Disposed || (m_SaveTransferAckLeases > 0 && Volatile.Read(ref m_SaveTransferAckPumpFailed) == 0))
			{
				return;
			}
			try
			{
				m_Timer.Change(PingInterval, PingInterval);
			}
			catch (Exception ex2)
			{
				ex = ex2;
			}
		}
		if (ex != null)
		{
			TransitionSaveTransferAckPumpToFallback(ex);
		}
	}

	public IDisposable StartSaveTransferAckPump(bool forceEnabled = false)
	{
		if (!forceEnabled && !IsSaveTransferAckPumpEnabled)
		{
			return SaveTransferAckLease.Empty;
		}
		Exception ex = null;
		lock (m_TimerLock)
		{
			if (m_Disposed)
			{
				return SaveTransferAckLease.Empty;
			}
			m_SaveTransferAckLeases++;
			if (m_SaveTransferAckLeases == 1 && Volatile.Read(ref m_SaveTransferAckPumpFailed) == 0)
			{
				try
				{
					m_Timer.Change(SaveTransferAckInterval, SaveTransferAckInterval);
				}
				catch (Exception ex2)
				{
					ex = ex2;
				}
			}
		}
		if (ex != null)
		{
			TransitionSaveTransferAckPumpToFallback(ex);
		}
		return new SaveTransferAckLease(this);
	}

	private void OnTime(object state)
	{
		if (Interlocked.Exchange(ref m_AckCallbackActive, 1) != 0)
		{
			return;
		}
		try
		{
			bool flag;
			lock (m_TimerLock)
			{
				if (m_Disposed)
				{
					return;
				}
				flag = m_SaveTransferAckLeases > 0 && Volatile.Read(ref m_SaveTransferAckPumpFailed) == 0;
			}
			if (flag)
			{
				m_LoadBalancingClient.LoadBalancingPeer.SendAcksOnly();
				return;
			}
			m_Stopwatch.Restart();
			m_LoadBalancingClient.LoadBalancingPeer.SendAcksOnly();
			m_Stopwatch.Stop();
			PFLog.Net.Log($"[BackgroundPing.OnTime] elapsed {m_Stopwatch.ElapsedMilliseconds} ms");
		}
		catch (Exception exception)
		{
			TransitionSaveTransferAckPumpToFallback(exception);
		}
		finally
		{
			Volatile.Write(ref m_AckCallbackActive, 0);
		}
	}

	public void Dispose()
	{
		Exception ex = null;
		lock (m_TimerLock)
		{
			if (m_Disposed)
			{
				return;
			}
			m_Disposed = true;
			m_SaveTransferAckLeases = 0;
			try
			{
				m_Timer.Dispose();
			}
			catch (Exception ex2)
			{
				ex = ex2;
			}
		}
		if (ex != null)
		{
			LogExceptionNoThrow(ex);
		}
	}

	private void StopSaveTransferAckPump()
	{
		Exception ex = null;
		lock (m_TimerLock)
		{
			if (m_Disposed || m_SaveTransferAckLeases == 0)
			{
				return;
			}
			m_SaveTransferAckLeases--;
			if (m_SaveTransferAckLeases == 0)
			{
				try
				{
					m_Timer.Change(PingInterval, PingInterval);
				}
				catch (Exception ex2)
				{
					ex = ex2;
				}
			}
		}
		if (ex != null)
		{
			TransitionSaveTransferAckPumpToFallback(ex);
		}
	}

	private void TransitionSaveTransferAckPumpToFallback(Exception exception)
	{
		if (Interlocked.Exchange(ref m_SaveTransferAckPumpFailed, 1) != 0)
		{
			return;
		}
		lock (m_TimerLock)
		{
			if (!m_Disposed)
			{
				try
				{
					m_Timer.Change(PingInterval, PingInterval);
				}
				catch
				{
				}
			}
		}
		LogExceptionNoThrow(exception);
		LogNoThrow("[BackgroundPing] Save transfer ACK pump failed; falling back to vanilla Photon transfer settings.");
	}

	private static void LogExceptionNoThrow(Exception exception)
	{
		try
		{
			PFLog.Net.Exception(exception);
		}
		catch
		{
		}
	}

	private static void LogNoThrow(string message)
	{
		try
		{
			PFLog.Net.Log(message);
		}
		catch
		{
		}
	}
}
