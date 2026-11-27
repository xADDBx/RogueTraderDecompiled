using Pathfinding;

namespace Kingmaker.Pathfinding;

public interface IWarhammerTraversalProvider : ITraversalProvider
{
	bool CanTraverseCutConnections();

	bool CanTraverseEndNode(GraphNode node, int direction);

	bool CanTraverseAlongDirection(Path path, GraphNode node, int direction);

	bool TryGetTraversableNodeAlongDirection(GraphNode node, int direction, BlockMode blockMode, out CustomGridNodeBase nodeTo);

	bool CanTraverseShipStep(Path path, GraphNode node, int direction, int stepCount, out bool isCutByObstacle);

	bool CanTraverseAlongDirectionCuttingCorners(Path path, GraphNode node, int direction, int stepCount);
}
