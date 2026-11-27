using System.Collections.Generic;

namespace Kingmaker.Globalmap.Interaction;

public interface IPointOfInterestLootOwner
{
	List<LootFromPointOfInterestHolder> LootHolder { get; }
}
