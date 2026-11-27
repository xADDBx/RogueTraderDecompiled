using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.Pathfinding;

public sealed class NodeBlockReservation
{
	private static readonly IntRect SingleCellRect = new IntRect(0, 0, 0, 0);

	private readonly WarhammerSingleNodeBlocker _blocker;

	private readonly BlockType _blockType;

	private readonly IntRect _sizeRect;

	private readonly Vector3 _direction;

	private readonly List<CustomGridNodeBase> _reservationBlockedNodes = new List<CustomGridNodeBase>();

	[NotNull]
	public CustomGridNodeBase Node { get; private set; }

	public bool IsReleased { get; private set; }

	public NodeBlockReservation([NotNull] BaseUnitEntity unit, [NotNull] CustomGridNodeBase node, [NotNull] WarhammerSingleNodeBlocker blocker)
	{
		Node = node;
		_blocker = blocker;
		_sizeRect = unit.SizeRect;
		_direction = unit.Forward;
		_blockType = (unit.Faction.IsPlayerEnemy ? BlockType.Enemy : BlockType.Friend);
		Block();
	}

	public void Rebind([NotNull] CustomGridNodeBase node)
	{
		if (!IsReleased && Node != node)
		{
			Unblock();
			Node = node;
			Block();
		}
	}

	public void Release()
	{
		if (!IsReleased)
		{
			Unblock();
			IsReleased = true;
		}
	}

	private void Block()
	{
		NodeList blockedNodes = _blocker.BlockedNodes;
		foreach (CustomGridNodeBase node in GridAreaHelper.GetNodes(Node, _sizeRect, _direction))
		{
			if (!blockedNodes.Contains(node))
			{
				WarhammerBlockManager.Instance.InternalBlock(node, _blocker, SingleCellRect, _direction, _blockType);
				_reservationBlockedNodes.Add(node);
			}
		}
	}

	private void Unblock()
	{
		WarhammerBlockManager instance = WarhammerBlockManager.Instance;
		if (instance != null)
		{
			foreach (CustomGridNodeBase reservationBlockedNode in _reservationBlockedNodes)
			{
				instance.InternalUnblock(reservationBlockedNode, _blocker, SingleCellRect, _direction);
			}
		}
		_reservationBlockedNodes.Clear();
	}

	public override string ToString()
	{
		return string.Format("NodeReservation({0}, {1}{2})", _blocker.OwnerUnit, Node.CoordinatesInGrid, IsReleased ? ", released" : "");
	}
}
