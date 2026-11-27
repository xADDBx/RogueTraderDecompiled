using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Squads;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View;
using Pathfinding;
using StateHasher.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Parts;

public class UnitPartRestrictedToArea : BaseUnitPart, IAreaEffectHandler, ISubscriber<IAreaEffectEntity>, ISubscriber, IAreaEffectPatternChangedHandler, IAreaLoadingStagesHandler, ITurnStartHandler, ISubscriber<IMechanicEntity>, IContinueTurnHandler, IInterruptTurnStartHandler, IInterruptTurnContinueHandler, IUnitCombatHandler<EntitySubscriber>, IUnitCombatHandler, ISubscriber<IBaseUnitEntity>, IEventTag<IUnitCombatHandler, EntitySubscriber>, IHashable
{
	public readonly struct Entry : IEquatable<Entry>
	{
		private readonly EntityFactRef m_FactRef;

		private readonly BlueprintComponentReference<RestrictUnitToAreaEffect> m_ComponentRef;

		[CanBeNull]
		public BlueprintAbilityAreaEffect AreaEffect => m_ComponentRef.Get()?.AreaEffect?.Get();

		public Entry([NotNull] UnitFact fact, [NotNull] RestrictUnitToAreaEffect component)
		{
			m_FactRef = fact;
			m_ComponentRef = component;
		}

		public bool Equals(Entry other)
		{
			if (m_FactRef.Equals(other.m_FactRef))
			{
				return m_ComponentRef.Equals(other.m_ComponentRef);
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (obj is Entry other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(m_FactRef, m_ComponentRef);
		}
	}

	private sealed class Snapshot
	{
		public readonly NodeList Nodes;

		public readonly CustomGridGraph Graph;

		public Snapshot(NodeList nodes, CustomGridGraph graph)
		{
			Nodes = nodes;
			Graph = graph;
		}
	}

	private const int ReferenceFootprintDirection = 0;

	private readonly HashSet<Entry> m_Entries = new HashSet<Entry>();

	[CanBeNull]
	private Snapshot m_Snapshot;

	public bool IsRestricting => m_Snapshot != null;

	public void Register([NotNull] UnitFact fact, [NotNull] RestrictUnitToAreaEffect component)
	{
		m_Entries.Add(new Entry(fact, component));
		RefreshSnapshot();
	}

	public void Unregister([NotNull] UnitFact fact, [NotNull] RestrictUnitToAreaEffect component)
	{
		m_Entries.Remove(new Entry(fact, component));
		if (m_Entries.Empty())
		{
			RemoveSelf();
		}
		else
		{
			RefreshSnapshot();
		}
	}

	public bool IsCellAllowed(GraphNode node, IntRect sizeRect, Vector3 forward)
	{
		return IsCellAllowed(node, sizeRect, CustomGraphHelper.GuessDirection(forward));
	}

	public bool IsCellAllowed(GraphNode node, IntRect sizeRect, int direction)
	{
		Snapshot snapshot = m_Snapshot;
		if (snapshot == null || node == null || node.Graph != snapshot.Graph)
		{
			return true;
		}
		return IsFootprintInside(snapshot, GridAreaHelper.GetNodes(node, sizeRect, direction));
	}

	public bool IsFootprintInside(NodeList footprint)
	{
		Snapshot snapshot = m_Snapshot;
		if (snapshot != null)
		{
			return IsFootprintInside(snapshot, footprint);
		}
		return true;
	}

	public bool IsFootprintInside()
	{
		Snapshot snapshot = m_Snapshot;
		if (snapshot == null)
		{
			return true;
		}
		CustomGridNode currentUnwalkableNode = base.Owner.CurrentUnwalkableNode;
		if (currentUnwalkableNode != null)
		{
			return IsFootprintInside(snapshot, GridAreaHelper.GetNodes(currentUnwalkableNode, base.Owner.SizeRect, base.Owner.Forward));
		}
		return true;
	}

	private static bool IsFootprintInside([NotNull] Snapshot snapshot, NodeList footprint)
	{
		foreach (CustomGridNodeBase item in footprint)
		{
			if (!snapshot.Nodes.Contains(item))
			{
				return false;
			}
		}
		return true;
	}

	protected override void OnAttachOrPostLoad()
	{
		RefreshSnapshot();
	}

	void IAreaEffectHandler.HandleAreaEffectSpawned()
	{
		OnZoneEvent();
	}

	void IAreaEffectHandler.HandleAreaEffectDestroyed()
	{
		OnZoneEvent();
	}

	void IAreaEffectPatternChangedHandler.HandleAreaEffectPatternChanged()
	{
		OnZoneEvent();
	}

	void IAreaLoadingStagesHandler.OnAreaScenesLoaded()
	{
	}

	void IAreaLoadingStagesHandler.OnAreaLoadingComplete()
	{
		RefreshSnapshot();
	}

	void IUnitCombatHandler.HandleUnitJoinCombat()
	{
		RefreshSnapshot();
		ReturnToZoneIfOutside();
	}

	void IUnitCombatHandler.HandleUnitLeaveCombat()
	{
		RefreshSnapshot();
	}

	void ITurnStartHandler.HandleUnitStartTurn(bool isTurnBased)
	{
		OnTurnEvent();
	}

	void IContinueTurnHandler.HandleUnitContinueTurn(bool isTurnBased)
	{
		OnTurnEvent();
	}

	void IInterruptTurnStartHandler.HandleUnitStartInterruptTurn(InterruptionData interruptionData)
	{
		OnTurnEvent();
	}

	void IInterruptTurnContinueHandler.HandleUnitContinueInterruptTurn()
	{
		OnTurnEvent();
	}

	private void OnTurnEvent()
	{
		if (IsOwnersTurn(EventInvokerExtensions.MechanicEntity))
		{
			RefreshSnapshot();
			ReturnToZoneIfOutside();
		}
	}

	private bool IsOwnersTurn([CanBeNull] MechanicEntity turnEntity)
	{
		if (turnEntity == null)
		{
			return false;
		}
		if (turnEntity == base.Owner)
		{
			return true;
		}
		if (turnEntity is UnitSquad unitSquad)
		{
			return base.Owner.GetSquadOptional()?.Squad == unitSquad;
		}
		return false;
	}

	public void ReturnToZoneIfOutside()
	{
		Snapshot snapshot = m_Snapshot;
		if (snapshot != null && !IsFootprintInside())
		{
			CustomGridNodeBase customGridNodeBase = FindNearestStandableNodeInZone(snapshot);
			if (customGridNodeBase == null)
			{
				PFLog.Default.Warning(string.Format("{0}: {1} is outside its zone and the zone has no cell it ", "UnitPartRestrictedToArea", base.Owner) + "can stand on — leaving it where it is.");
			}
			else
			{
				MoveInsideZone(customGridNodeBase);
			}
		}
	}

	[CanBeNull]
	private CustomGridNodeBase FindNearestStandableNodeInZone([NotNull] Snapshot snapshot)
	{
		CustomGridNode currentUnwalkableNode = base.Owner.CurrentUnwalkableNode;
		IntRect sizeRect = base.Owner.SizeRect;
		WarhammerSingleNodeBlocker exceptBlocker = base.Owner.MaybeMovementAgent?.Blocker;
		CustomGridNodeBase result = null;
		int num = int.MaxValue;
		foreach (CustomGridNodeBase node in snapshot.Nodes)
		{
			if (node.Walkable && IsFootprintInside(GridAreaHelper.GetNodes(node, sizeRect)) && WarhammerBlockManager.Instance.CanUnitStandOnNode(sizeRect, node, exceptBlocker))
			{
				if (currentUnwalkableNode == null)
				{
					return node;
				}
				int num2 = currentUnwalkableNode.CellDistanceTo(node);
				if (num2 < num)
				{
					result = node;
					num = num2;
				}
			}
		}
		return result;
	}

	private void MoveInsideZone([NotNull] CustomGridNodeBase node)
	{
		UnitMovementAgentBase maybeMovementAgent = base.Owner.MaybeMovementAgent;
		try
		{
			maybeMovementAgent?.Blocker?.Unblock();
			base.Owner.Movable.ForceHasMotion = true;
			base.Owner.Position = node.Vector3Position;
		}
		finally
		{
			maybeMovementAgent?.UpdateBlocker();
		}
	}

	private void OnZoneEvent()
	{
		AreaEffectEntity entity = EventInvokerExtensions.GetEntity<AreaEffectEntity>();
		if (entity != null && IsConfinedTo(entity.Blueprint))
		{
			RefreshSnapshot();
		}
	}

	private bool IsConfinedTo([CanBeNull] BlueprintAbilityAreaEffect blueprint)
	{
		if (blueprint == null)
		{
			return false;
		}
		foreach (Entry entry in m_Entries)
		{
			if (entry.AreaEffect == blueprint)
			{
				return true;
			}
		}
		return false;
	}

	private void RefreshSnapshot()
	{
		m_Snapshot = BuildSnapshot();
	}

	[CanBeNull]
	private Snapshot BuildSnapshot()
	{
		if (m_Entries.Empty() || !Game.HasInstance || !base.Owner.IsInCombat)
		{
			return null;
		}
		HashSet<Vector2Int> value;
		using (CollectionPool<HashSet<Vector2Int>, Vector2Int>.Get(out value))
		{
			CustomGridGraph customGridGraph = null;
			bool flag = false;
			foreach (Entry entry in m_Entries)
			{
				AreaEffectEntity areaEffectEntity = FindLiveZone(entry);
				if (areaEffectEntity == null)
				{
					continue;
				}
				HashSet<Vector2Int> value2;
				using (CollectionPool<HashSet<Vector2Int>, Vector2Int>.Get(out value2))
				{
					foreach (CustomGridNodeBase coveredNode in areaEffectEntity.CoveredNodes)
					{
						if (customGridGraph == null)
						{
							customGridGraph = coveredNode.Graph as CustomGridGraph;
						}
						value2.Add(coveredNode.CoordinatesInGrid);
					}
					if (value2.Count != 0)
					{
						if (flag)
						{
							value.IntersectWith(value2);
							continue;
						}
						value.UnionWith(value2);
						flag = true;
					}
				}
			}
			if (!flag || customGridGraph == null || value.Count == 0)
			{
				return null;
			}
			if (!CanZoneHoldOwner(value))
			{
				PFLog.Default.Warning(string.Format("{0}: the zone of {1} is too small to hold its ", "UnitPartRestrictedToArea", base.Owner) + $"{base.Owner.SizeRect.Width}x{base.Owner.SizeRect.Height} footprint anywhere, so the restriction is not " + "applied. Give the zone at least a ring of margin.");
				return null;
			}
			CustomGridGraph graph = customGridGraph;
			PatternGridData pattern = PatternGridData.Create(value, disposable: false);
			return new Snapshot(new NodeList(graph, in pattern), customGridGraph);
		}
	}

	private bool CanZoneHoldOwner([NotNull] HashSet<Vector2Int> allowed)
	{
		PatternGridData offsets = GridAreaHelper.GetOffsets(base.Owner.SizeRect, 0);
		if (offsets.Count <= 1)
		{
			return true;
		}
		foreach (Vector2Int item in allowed)
		{
			bool flag = true;
			foreach (Vector2Int item2 in offsets)
			{
				if (!allowed.Contains(item + item2))
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				return true;
			}
		}
		return false;
	}

	[CanBeNull]
	private static AreaEffectEntity FindLiveZone(Entry entry)
	{
		BlueprintAbilityAreaEffect areaEffect = entry.AreaEffect;
		if (areaEffect == null)
		{
			return null;
		}
		foreach (AreaEffectEntity areaEffect2 in Game.Instance.State.AreaEffects)
		{
			if (areaEffect2.Blueprint == areaEffect && !areaEffect2.IsDisposed && !areaEffect2.IsEnded && !(areaEffect2.View == null) && areaEffect2.View.Shape != null)
			{
				return areaEffect2;
			}
		}
		return null;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
