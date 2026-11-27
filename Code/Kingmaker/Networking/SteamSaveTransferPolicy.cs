namespace Kingmaker.Networking;

internal static class SteamSaveTransferPolicy
{
	internal const int MinimumPayloadBytes = 1048576;

	internal static bool ShouldUseSteam(int payloadBytes)
	{
		return payloadBytes >= 1048576;
	}
}
