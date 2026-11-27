using System.Collections.Generic;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

public interface IProcessionalMapNodeModel
{
	string Name { get; }

	Vector3 Position { get; }

	IReadOnlyList<IProcessionalMapInteractionModel> Interactions { get; }

	bool IsInteractionAvailable(IProcessionalMapInteractionModel interaction);

	bool IsInteractionInteractable(IProcessionalMapInteractionModel interaction);
}
