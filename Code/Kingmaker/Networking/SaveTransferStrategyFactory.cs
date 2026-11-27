namespace Kingmaker.Networking;

internal static class SaveTransferStrategyFactory
{
	internal static ISaveTransferStrategy[] Create(PhotonManager photonManager, DataTransporter dataTransporter)
	{
		return new ISaveTransferStrategy[2]
		{
			new SteamSaveTransfer(photonManager),
			new PhotonSaveTransferStrategy(dataTransporter)
		};
	}
}
