using System.Collections.Generic;
using Kingmaker.AI.AreaScanning;
using Kingmaker.Pathfinding;

namespace Kingmaker.AI.DebugUtilities;

public interface ITileScoringSource
{
	IEnumerable<CustomGridNodeBase> ScoredTiles(TileScorer scorer);

	string DescribeTile(TileScorer scorer, DecisionContext context, CustomGridNodeBase node);
}
