namespace Kingmaker.Networking;

internal readonly struct SaveTransferResult
{
	internal readonly string TransportSummary;

	internal readonly bool UsedPhoton;

	internal readonly bool PhotonFallbackEnabled;

	internal SaveTransferResult(string transportSummary, bool usedPhoton, bool photonFallbackEnabled)
	{
		TransportSummary = transportSummary;
		UsedPhoton = usedPhoton;
		PhotonFallbackEnabled = photonFallbackEnabled;
	}
}
