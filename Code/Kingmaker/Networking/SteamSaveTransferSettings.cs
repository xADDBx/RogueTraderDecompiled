using System.Threading;

namespace Kingmaker.Networking;

internal static class SteamSaveTransferSettings
{
	private static int s_Enabled = 1;

	private static int s_ParallelSending = 1;

	internal static bool Enabled => Volatile.Read(ref s_Enabled) != 0;

	internal static bool ParallelSending => Volatile.Read(ref s_ParallelSending) != 0;

	internal static void SetEnabled(bool enabled)
	{
		Volatile.Write(ref s_Enabled, enabled ? 1 : 0);
	}

	internal static void SetParallelSending(bool enabled)
	{
		Volatile.Write(ref s_ParallelSending, enabled ? 1 : 0);
	}
}
