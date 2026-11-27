using System.Collections.Generic;

namespace Kingmaker.Networking;

internal sealed class SaveTransferStrategyResult
{
	internal List<PhotonActorNumber> CompletedTargets { get; }

	internal List<PhotonActorNumber> PendingTargets { get; }

	internal List<PhotonActorNumber> RemovedTargets { get; }

	internal bool FallbackEnabled { get; }

	internal SaveTransferStrategyResult(List<PhotonActorNumber> completedTargets, List<PhotonActorNumber> pendingTargets, List<PhotonActorNumber> removedTargets, bool fallbackEnabled = false)
	{
		CompletedTargets = completedTargets;
		PendingTargets = pendingTargets;
		RemovedTargets = removedTargets;
		FallbackEnabled = fallbackEnabled;
	}

	internal static SaveTransferStrategyResult Completed(List<PhotonActorNumber> targets, bool fallbackEnabled = false)
	{
		return new SaveTransferStrategyResult(new List<PhotonActorNumber>(targets), new List<PhotonActorNumber>(), new List<PhotonActorNumber>(), fallbackEnabled);
	}
}
