using System;
using System.Runtime.CompilerServices;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using Kingmaker.UnitLogic.Parts;
using Pathfinding;

namespace Kingmaker.Pathfinding;

public class WarhammerTraversalProvider : IWarhammerTraversalProvider, ITraversalProvider
{
	private const int DefaultDirection = 0;

	private bool m_IsPlayersEnemy;

	private readonly IntRect m_SizeRect;

	private bool m_IsSoftUnit;

	private readonly WarhammerSingleNodeBlocker m_Executor;

	private readonly MechanicEntity m_Owner;

	private readonly ILinkTraversalProvider m_LinkTraversalProvider;

	public WarhammerTraversalProvider(WarhammerSingleNodeBlocker executor, IntRect sizeRect, bool isPlayersEnemy, bool isSoftUnit = false)
	{
		m_Executor = executor ?? throw new ArgumentNullException("executor");
		m_Owner = executor.OwnerUnit;
		m_IsPlayersEnemy = isPlayersEnemy;
		m_SizeRect = sizeRect;
		m_IsSoftUnit = isSoftUnit;
		m_LinkTraversalProvider = m_Executor.OwnerUnit.MovementAgent.NodeLinkTraverser;
	}

	public bool CanTraverseCutConnections()
	{
		return m_Owner.CanPassCovers();
	}

	public bool CanTraverse(Path path, GraphNode node)
	{
		if (m_IsSoftUnit)
		{
			return true;
		}
		if (!IsAllowedByRestrictedArea(node, 0))
		{
			return false;
		}
		if (!GridAreaHelper.AllNodesConnectedToNeighbours(m_SizeRect, node, m_Owner, m_LinkTraversalProvider))
		{
			return false;
		}
		foreach (CustomGridNodeBase node2 in GridAreaHelper.GetNodes(node, m_SizeRect))
		{
			if (!CanTraverseSingleCell(path, node2, m_Executor, m_IsPlayersEnemy))
			{
				return false;
			}
		}
		return true;
	}

	private bool CanTraverse(Path path, GraphNode node, int direction)
	{
		if (m_IsSoftUnit)
		{
			return true;
		}
		if (!CanFootprintEnter(node, direction))
		{
			return false;
		}
		if (!CanTraverseFootprintCells(path, node, direction))
		{
			return false;
		}
		return IsShiftedFootprintConnected(node, direction);
	}

	private bool CanTraverse(GraphNode node, int direction, BlockMode blockMode)
	{
		if (m_IsSoftUnit)
		{
			return true;
		}
		if (!CanFootprintEnter(node, direction))
		{
			return false;
		}
		if (!CanTraverseFootprintCells(node, direction, blockMode))
		{
			return false;
		}
		return IsShiftedFootprintConnected(node, direction);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private bool CanFootprintEnter(GraphNode node, int direction)
	{
		if (!IsAllowedByRestrictedArea(node, direction))
		{
			return false;
		}
		if (m_SizeRect.Height == m_SizeRect.Width)
		{
			return GridAreaHelper.AllNodesConnectedToNeighbours(m_SizeRect, node, m_Owner, m_LinkTraversalProvider);
		}
		return true;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private bool IsShiftedFootprintConnected(GraphNode node, int direction)
	{
		if (m_SizeRect.Height != m_SizeRect.Width)
		{
			return true;
		}
		return GridAreaHelper.AllNodesConnectedToNeighbours(m_SizeRect.ShiftRectByDirection(direction), node, m_Owner, m_LinkTraversalProvider);
	}

	private static bool CanTraverseSingleCell(Path path, GraphNode node, WarhammerSingleNodeBlocker executor, bool enemy)
	{
		if (!IsTagEnabled(node, path.enabledTags))
		{
			return false;
		}
		if (path is ABPath aBPath && node == aBPath.endNode)
		{
			return !WarhammerBlockManager.Instance.NodeContainsAny(node);
		}
		if (!(path is IPathBlockModeOwner pathBlockModeOwner))
		{
			return true;
		}
		return CanTraverseUnitsInCell(node, pathBlockModeOwner.PathBlockMode, executor, enemy);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static bool IsTagEnabled(GraphNode node, int enabledTags)
	{
		if (node != null)
		{
			return ((enabledTags >> (int)node.Tag) & 1) != 0;
		}
		return false;
	}

	private static bool CanTraverseUnitsInCell(GraphNode node, BlockMode blockMode, WarhammerSingleNodeBlocker executor, bool enemy)
	{
		return blockMode switch
		{
			BlockMode.AllExceptSelector => !WarhammerBlockManager.Instance.NodeContainsAnyExcept(node, executor, !enemy), 
			BlockMode.OnlySelector => !WarhammerBlockManager.Instance.NodeContains(node, executor, enemy), 
			BlockMode.Ignore => true, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	public uint GetTraversalCost(Path path, GraphNode node)
	{
		return path.GetTagPenalty((int)node.Tag) + node.Penalty;
	}

	public bool CanTraverseEndNode(GraphNode node, int direction)
	{
		if (m_IsSoftUnit)
		{
			return true;
		}
		if (!IsAllowedByRestrictedArea(node, direction))
		{
			return false;
		}
		foreach (CustomGridNodeBase node2 in GridAreaHelper.GetNodes(node, m_SizeRect, direction))
		{
			if (WarhammerBlockManager.Instance.NodeContainsAnyExcept((GraphNode)node2, m_Executor))
			{
				return false;
			}
		}
		return true;
	}

	public bool CanTraverseAlongDirection(Path path, GraphNode node, int direction)
	{
		CustomGridNodeBase neighbourAlongDirection = GetNeighbourAlongDirection(node, direction);
		if (neighbourAlongDirection == null || !CanTraverse(path, neighbourAlongDirection, direction))
		{
			return false;
		}
		CustomGridNodeBase cutCell;
		return HasFootprintConnectionsAlongDirection(node, direction, hullFollows: false, out cutCell);
	}

	public bool TryGetTraversableNodeAlongDirection(GraphNode node, int direction, BlockMode blockMode, out CustomGridNodeBase nodeTo)
	{
		nodeTo = GetNeighbourAlongDirection(node, direction);
		if (nodeTo != null && CanTraverse(nodeTo, direction, blockMode) && HasFootprintConnectionsAlongDirection(node, direction, hullFollows: false, out var _))
		{
			return true;
		}
		nodeTo = null;
		return false;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private CustomGridNodeBase GetNeighbourAlongDirection(GraphNode node, int direction)
	{
		return ((CustomGridNodeBase)node).GetNeighbourAlongDirection(direction, !m_Owner.CanPassCovers());
	}

	public bool CanTraverseShipStep(Path path, GraphNode node, int direction, int stepCount, out bool isCutByObstacle)
	{
		isCutByObstacle = false;
		CustomGridNodeBase customGridNodeBase = (CustomGridNodeBase)node;
		CustomGridNodeBase customGridNodeBase2 = null;
		for (int i = 0; i < stepCount; i++)
		{
			if (!HasFootprintConnectionsAlongDirection(customGridNodeBase, direction, hullFollows: true, out var cutCell))
			{
				isCutByObstacle = cutCell.GetNeighbourAlongDirection(direction, checkConnectivity: false) != null;
				return false;
			}
			customGridNodeBase = customGridNodeBase.GetNeighbourAlongDirection(direction, checkConnectivity: false);
			if (customGridNodeBase == null)
			{
				return false;
			}
			if (i == 0)
			{
				customGridNodeBase2 = customGridNodeBase;
			}
		}
		if (customGridNodeBase2 != null)
		{
			return CanTraverse(path, customGridNodeBase2, direction);
		}
		return false;
	}

	public bool CanTraverseAlongDirectionCuttingCorners(Path path, GraphNode node, int direction, int stepCount)
	{
		CustomGridNodeBase customGridNodeBase = (CustomGridNodeBase)node;
		for (int i = 0; i < stepCount; i++)
		{
			customGridNodeBase = customGridNodeBase.GetNeighbourAlongDirection(direction, checkConnectivity: false);
			if (customGridNodeBase == null || !GridAreaHelper.IsFootprintWalkable(customGridNodeBase, m_SizeRect, direction))
			{
				return false;
			}
			if (i == 0 && !CanTraverseIgnoringLinks(path, customGridNodeBase, direction))
			{
				return false;
			}
		}
		return true;
	}

	private bool HasFootprintConnectionsAlongDirection(GraphNode node, int direction, bool hullFollows, out CustomGridNodeBase cutCell)
	{
		cutCell = null;
		NodeList nodes = GridAreaHelper.GetNodes(node, m_SizeRect, direction);
		foreach (CustomGridNodeBase item in nodes)
		{
			if (!GridAreaHelper.HasConnectionInDirection(item, direction, m_Owner, m_LinkTraversalProvider) && (!hullFollows || !CustomGraphHelper.IsDiagonalDirection(direction) || !StepsIntoFootprint(item, nodes, direction)))
			{
				cutCell = item;
				return false;
			}
		}
		return true;
	}

	private static bool StepsIntoFootprint(CustomGridNodeBase cell, NodeList footprint, int direction)
	{
		CustomGridNodeBase neighbourAlongDirection = cell.GetNeighbourAlongDirection(direction, checkConnectivity: false);
		if (neighbourAlongDirection != null && neighbourAlongDirection.Walkable)
		{
			return footprint.Contains(neighbourAlongDirection);
		}
		return false;
	}

	private bool CanTraverseIgnoringLinks(Path path, GraphNode node, int direction)
	{
		if (!m_IsSoftUnit)
		{
			if (IsAllowedByRestrictedArea(node, direction))
			{
				return CanTraverseFootprintCells(path, node, direction);
			}
			return false;
		}
		return true;
	}

	private bool CanTraverseFootprintCells(Path path, GraphNode node, int direction)
	{
		foreach (CustomGridNodeBase node2 in GridAreaHelper.GetNodes(node, m_SizeRect, direction))
		{
			if (!CanTraverseSingleCell(path, node2, m_Executor, m_IsPlayersEnemy))
			{
				return false;
			}
		}
		return true;
	}

	private bool CanTraverseFootprintCells(GraphNode node, int direction, BlockMode blockMode)
	{
		foreach (CustomGridNodeBase node2 in GridAreaHelper.GetNodes(node, m_SizeRect, direction))
		{
			if (!IsTagEnabled(node2, -1073741823) || !CanTraverseUnitsInCell(node2, blockMode, m_Executor, m_IsPlayersEnemy))
			{
				return false;
			}
		}
		return true;
	}

	private bool IsAllowedByRestrictedArea(GraphNode node, int direction)
	{
		AbstractUnitEntity ownerUnit = m_Executor.OwnerUnit;
		UnitPartRestrictedToArea unitPartRestrictedToArea = ((ownerUnit != null && !ownerUnit.IsDisposed) ? ownerUnit.GetOptional<UnitPartRestrictedToArea>() : null);
		if (unitPartRestrictedToArea == null || !unitPartRestrictedToArea.IsRestricting)
		{
			return true;
		}
		GraphNode anchorNode = m_Executor.AnchorNode;
		if (anchorNode == null)
		{
			return true;
		}
		NodeList nodes = GridAreaHelper.GetNodes(anchorNode, m_SizeRect);
		if (!unitPartRestrictedToArea.IsFootprintInside(nodes))
		{
			return true;
		}
		if (node == anchorNode)
		{
			return true;
		}
		return unitPartRestrictedToArea.IsCellAllowed(node, m_SizeRect, direction);
	}

	public void SetIsPlayerEnemy(bool enemy)
	{
		m_IsPlayersEnemy = enemy;
	}
}
