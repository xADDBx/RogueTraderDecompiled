namespace Kingmaker.Networking;

internal enum SteamSendResult
{
	Ok,
	Backpressure,
	Failed,
	TransportUnavailable
}
