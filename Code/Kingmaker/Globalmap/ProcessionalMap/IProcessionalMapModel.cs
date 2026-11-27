using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

public interface IProcessionalMapModel
{
	[CanBeNull]
	IProcessionalMapNodeModel CurrentNode { get; }

	bool IsTravelling { get; }

	Vector3? ShipPosition { get; }

	IReadOnlyList<IProcessionalMapNodeModel> Neighbours { get; }

	bool CanTravelTo(IProcessionalMapNodeModel node);

	void TravelTo(IProcessionalMapNodeModel node);

	void RunInteraction(IProcessionalMapInteractionModel interaction);

	void SetConsoleFocus(IProcessionalMapNodeModel node, bool focused);
}
