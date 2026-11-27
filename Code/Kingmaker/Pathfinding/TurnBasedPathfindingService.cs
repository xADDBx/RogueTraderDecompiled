using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Kingmaker.AI;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Mechanics.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.Utility;
using Kingmaker.Utility.CodeTimer;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility.Locator;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.Pathfinding;

public class TurnBasedPathfindingService : IService, IDisposable, IUnitMoveHandler, ISubscriber<IAbstractUnitEntity>, ISubscriber, IUnitSpawnHandler
{
	private struct WarhammerPathChargeCacheEntry
	{
		public EntityRef Entity;

		public WarhammerPathCharge Path;

		public Vector3 Origin;

		public Vector3 Destination;

		public bool IgnoreBlockers;

		public EntityRef TargetEntity;
	}

	private const int CHARGE_PATH_CACHE_SIZE = 5;

	private static ServiceProxy<TurnBasedPathfindingService> InstanceProxy;

	private readonly PathfindingService _pathfindingService = PathfindingService.Instance;

	private readonly WarhammerPathPlayerCache _warhammerPathPlayerCache = new WarhammerPathPlayerCache();

	private readonly Queue<WarhammerPathChargeCacheEntry> _chargePathCacheSimulation = new Queue<WarhammerPathChargeCacheEntry>();

	private readonly Queue<WarhammerPathChargeCacheEntry> _chargePathCachePreview = new Queue<WarhammerPathChargeCacheEntry>();

	public ServiceLifetimeType Lifetime => ServiceLifetimeType.GameSession;

	public static TurnBasedPathfindingService Instance
	{
		get
		{
			if (InstanceProxy?.Instance == null)
			{
				Services.RegisterServiceInstance(new TurnBasedPathfindingService());
				InstanceProxy = Services.GetProxy<TurnBasedPathfindingService>();
			}
			return InstanceProxy.Instance;
		}
	}

	private Queue<WarhammerPathChargeCacheEntry> ChargePathCache
	{
		get
		{
			if (!Game.Instance.RealTimeController.IsSimulationTick)
			{
				return _chargePathCachePreview;
			}
			return _chargePathCacheSimulation;
		}
	}

	private TurnBasedPathfindingService()
	{
		EventBus.Subscribe(this);
	}

	public void Dispose()
	{
		EventBus.Unsubscribe(this);
	}

	public void HandleUnitMovement(AbstractUnitEntity unit)
	{
		ClearChargePathCache();
	}

	public void HandleUnitSpawned()
	{
		ClearChargePathCache();
	}

	private void ClearChargePathCache()
	{
		while (_chargePathCacheSimulation.Count > 0)
		{
			PathPool.Pool(_chargePathCacheSimulation.Dequeue().Path);
		}
		while (_chargePathCachePreview.Count > 0)
		{
			PathPool.Pool(_chargePathCachePreview.Dequeue().Path);
		}
	}

	public WarhammerPathPlayer FindPathTB_Blocking(UnitMovementAgentBase agent, Vector3 destination, bool limitRangeByActionPoints = true, bool ignoreThreateningAreaCost = false)
	{
		WarhammerPathPlayer warhammerPath = _pathfindingService.ConstructWhPlayerPath(agent, agent.Unit.Data.Position, limitRangeByActionPoints ? ((int)(agent.Unit.Data.GetCombatStateOptional()?.ActionPointsBlue ?? (-1f))) : (-1), destination, null, ignoreThreateningAreaCost);
		return FindPathTB_Blocking(warhammerPath, agent);
	}

	public WarhammerPathPlayer FindPathTB_Blocking(UnitMovementAgentBase agent, MechanicEntity targetEntity, bool limitRangeByActionPoints = true)
	{
		WarhammerPathPlayer warhammerPath = _pathfindingService.ConstructWhPlayerPath(agent, agent.Unit.Data.Position, limitRangeByActionPoints ? ((int)(agent.Unit.Data.GetCombatStateOptional()?.ActionPointsBlue ?? (-1f))) : (-1), null, targetEntity, ignoreThreateningAreaCost: false);
		return FindPathTB_Blocking(warhammerPath, agent);
	}

	public WarhammerPathPlayer FindPathTB_Blocking(UnitMovementAgentBase agent, Vector3 origin, Vector3 destination, bool limitRangeByActionPoints = true, bool ignoreThreateningAreaCost = false, bool ignoreBlockers = false)
	{
		WarhammerPathPlayer warhammerPath = _pathfindingService.ConstructWhPlayerPath(agent, origin, limitRangeByActionPoints ? ((int)(agent.Unit.Data.GetCombatStateOptional()?.ActionPointsBlue ?? (-1f))) : (-1), destination, null, ignoreThreateningAreaCost, ignoreBlockers);
		return FindPathTB_Blocking(warhammerPath, agent);
	}

	public WarhammerPathPlayer FindPathTB_Blocking(UnitMovementAgentBase agent, Vector3 origin, Vector3 destination, float maxLength, bool ignoreThreateningAreaCost = false, bool ignoreBlockers = false)
	{
		WarhammerPathPlayer warhammerPath = _pathfindingService.ConstructWhPlayerPath(agent, origin, maxLength, destination, null, ignoreThreateningAreaCost, ignoreBlockers);
		return FindPathTB_Blocking(warhammerPath, agent);
	}

	private WarhammerPathPlayer FindPathTB_Blocking(WarhammerPathPlayer warhammerPath, UnitMovementAgentBase agent)
	{
		using (ProfileScope.New("FindPathTB"))
		{
			_pathfindingService.FindPath_Blocking(warhammerPath, agent.TurnBasedOptions);
			return warhammerPath;
		}
	}

	public WarhammerPathPlayer FindPathTB_Blocking_Cached(UnitMovementAgentBase agent, Vector3 origin, Vector3 destination, float maxLength, bool ignoreThreateningAreaCost = false, bool ignoreBlockers = false)
	{
		return _warhammerPathPlayerCache.FindPathTB_Blocking(agent, origin, destination, maxLength, ignoreThreateningAreaCost, ignoreBlockers);
	}

	public WarhammerPathCharge FindPathChargeTB_Blocking(UnitMovementAgentBase agent, Vector3 origin, Vector3 destination, bool ignoreBlockers, [CanBeNull] MechanicEntity targetEntity)
	{
		return FindFullCachedPath(agent, origin, destination, ignoreBlockers, targetEntity) ?? FindPartialCachedPath(agent, origin, destination, ignoreBlockers) ?? ComputeAndCachePath(agent, origin, destination, ignoreBlockers, targetEntity);
	}

	private WarhammerPathCharge FindFullCachedPath(UnitMovementAgentBase agent, Vector3 origin, Vector3 destination, bool ignoreBlockers, [CanBeNull] MechanicEntity targetEntity)
	{
		foreach (WarhammerPathChargeCacheEntry item in ChargePathCache)
		{
			if (item.Entity.Id == agent.Unit?.UniqueId && item.Origin == origin && item.Destination == destination && item.IgnoreBlockers == ignoreBlockers)
			{
				EntityRef targetEntity2 = item.TargetEntity;
				if ((targetEntity2.IsEmpty && targetEntity == null) || item.TargetEntity.Id == targetEntity?.UniqueId)
				{
					return item.Path;
				}
			}
		}
		return null;
	}

	private WarhammerPathCharge FindPartialCachedPath(UnitMovementAgentBase agent, Vector3 origin, Vector3 destination, bool ignoreBlockers)
	{
		foreach (WarhammerPathChargeCacheEntry item in ChargePathCache)
		{
			if (item.Entity.Id == agent.Unit?.UniqueId && item.Origin == origin && item.IgnoreBlockers == ignoreBlockers)
			{
				int num = item.Path.path.FindIndex((GraphNode n) => n.Vector3Position == destination);
				if (num >= 0)
				{
					return (WarhammerPathCharge)item.Path.CutPathAtIndex(num);
				}
			}
		}
		return null;
	}

	private WarhammerPathCharge ComputeAndCachePath(UnitMovementAgentBase agent, Vector3 origin, Vector3 destination, bool ignoreBlockers, [CanBeNull] MechanicEntity targetEntity)
	{
		using (ProfileScope.New("FindPathChargeTB"))
		{
			WarhammerPathCharge warhammerPathCharge = ConstructWhChargePath(agent, origin, destination, ignoreBlockers, targetEntity);
			_pathfindingService.FindPath_Blocking(warhammerPathCharge, agent.TurnBasedOptions);
			Queue<WarhammerPathChargeCacheEntry> chargePathCache = ChargePathCache;
			if (chargePathCache.Count >= 5)
			{
				PathPool.Pool(chargePathCache.Dequeue().Path);
			}
			chargePathCache.Enqueue(new WarhammerPathChargeCacheEntry
			{
				Entity = agent.Unit.Data.Ref,
				Path = warhammerPathCharge,
				Origin = origin,
				Destination = destination,
				IgnoreBlockers = ignoreBlockers,
				TargetEntity = (((EntityRef?)targetEntity?.Ref) ?? default(EntityRef))
			});
			return warhammerPathCharge;
		}
	}

	public PathDisposable<WarhammerPathPlayer> FindPathTB_Delayed(UnitMovementAgentBase agent, Vector3 destination, bool limitRangeByActionPoints, int delaySteps, object owner)
	{
		WarhammerPathPlayer warhammerPath = _pathfindingService.ConstructWhPlayerPath(agent, agent.Unit.Data.Position, limitRangeByActionPoints ? ((int)(agent.Unit.Data.GetCombatStateOptional()?.ActionPointsBlue ?? (-1f))) : (-1), destination, null, ignoreThreateningAreaCost: false);
		return FindPathTB_Delayed(warhammerPath, agent, delaySteps, owner);
	}

	public PathDisposable<WarhammerPathPlayer> FindPathTB_Delayed(UnitMovementAgentBase agent, MechanicEntity targetEntity, bool limitRangeByActionPoints, int delaySteps, object owner)
	{
		WarhammerPathPlayer warhammerPath = _pathfindingService.ConstructWhPlayerPath(agent, agent.Unit.Data.Position, limitRangeByActionPoints ? ((int)(agent.Unit.Data.GetCombatStateOptional()?.ActionPointsBlue ?? (-1f))) : (-1), null, targetEntity, ignoreThreateningAreaCost: false);
		return FindPathTB_Delayed(warhammerPath, agent, delaySteps, owner);
	}

	public PathDisposable<WarhammerPathPlayer> FindPathTB_Delayed(UnitMovementAgentBase agent, TargetWrapper target, bool limitRangeByActionPoints, int delaySteps, object owner, bool ignoreThreateningAreaCost = false)
	{
		WarhammerPathPlayer warhammerPath = _pathfindingService.ConstructWhPlayerPath(agent, agent.Unit.Data.Position, limitRangeByActionPoints ? ((int)(agent.Unit.Data.GetCombatStateOptional()?.ActionPointsBlue ?? (-1f))) : (-1), target.Point, target.Entity, ignoreThreateningAreaCost);
		return FindPathTB_Delayed(warhammerPath, agent, delaySteps, owner);
	}

	private PathDisposable<WarhammerPathPlayer> FindPathTB_Delayed(WarhammerPathPlayer warhammerPath, UnitMovementAgentBase agent, int delaySteps, object owner)
	{
		_pathfindingService.FindPathWithType(warhammerPath, null, agent.TurnBasedOptions, null);
		_pathfindingService.AddDelayedPath((path: warhammerPath, callback: null, delayToStep: Game.Instance.RealTimeController.CurrentSystemStepIndex + delaySteps));
		return PathDisposable<WarhammerPathPlayer>.Get(warhammerPath, owner);
	}

	public void FindPathTB_Delayed(UnitMovementAgentBase agent, Vector3 destination, bool limitRangeByActionPoints, Action<WarhammerPathPlayer> callback, bool ignoreThreateningAreaCost = false)
	{
		WarhammerPathPlayer warhammerPath = _pathfindingService.ConstructWhPlayerPath(agent, agent.Unit.Data.Position, limitRangeByActionPoints ? ((int)(agent.Unit.Data.GetCombatStateOptional()?.ActionPointsBlue ?? (-1f))) : (-1), destination, null, ignoreThreateningAreaCost);
		FindPathTB_Delayed(warhammerPath, agent, callback);
	}

	public void FindPathTB_Delayed(UnitMovementAgentBase agent, MechanicEntity targetEntity, bool limitRangeByActionPoints, Action<WarhammerPathPlayer> callback, bool ignoreThreateningAreaCost = false)
	{
		WarhammerPathPlayer warhammerPath = _pathfindingService.ConstructWhPlayerPath(agent, agent.Unit.Data.Position, limitRangeByActionPoints ? ((int)(agent.Unit.Data.GetCombatStateOptional()?.ActionPointsBlue ?? (-1f))) : (-1), null, targetEntity, ignoreThreateningAreaCost);
		FindPathTB_Delayed(warhammerPath, agent, callback);
	}

	private void FindPathTB_Delayed(WarhammerPathPlayer warhammerPath, UnitMovementAgentBase agent, Action<WarhammerPathPlayer> callback)
	{
		warhammerPath.Claim(_pathfindingService);
		Action<Path> item = delegate(Path p)
		{
			WarhammerPathPlayer obj = ((p != null && !p.error && p is WarhammerPathPlayer warhammerPathPlayer) ? warhammerPathPlayer : null);
			try
			{
				callback?.Invoke(obj);
			}
			catch (Exception ex)
			{
				PFLog.Pathfinding.Exception(ex);
			}
		};
		_pathfindingService.FindPathWithType(warhammerPath, null, agent.TurnBasedOptions, null);
		_pathfindingService.AddDelayedPath((path: warhammerPath, callback: item, delayToStep: Game.Instance.RealTimeController.CurrentSystemStepIndex + 1));
	}

	public Task<PathDisposable<WarhammerPathPlayer>> FindPathTB_Task(UnitMovementAgentBase agent, Vector3 destination, int maxTiles, object pathOwner)
	{
		WarhammerPathPlayer warhammerPathPlayer = null;
		try
		{
			warhammerPathPlayer = _pathfindingService.ConstructWhPlayerPath(agent, agent.Unit.Data.Position, maxTiles, destination, null, ignoreThreateningAreaCost: false);
			TaskCompletionSource<PathDisposable<WarhammerPathPlayer>> tcs = new TaskCompletionSource<PathDisposable<WarhammerPathPlayer>>();
			_pathfindingService.FindPathWithType(warhammerPathPlayer, null, agent.TurnBasedOptions, delegate(WarhammerPathPlayer path)
			{
				tcs.SetResult(PathDisposable<WarhammerPathPlayer>.Get(path, pathOwner));
			});
			return tcs.Task;
		}
		catch (Exception ex)
		{
			warhammerPathPlayer?.Claim(_pathfindingService);
			warhammerPathPlayer?.Release(_pathfindingService);
			PFLog.Default.Exception(ex, "Exception during FindPathTbAsync");
			return null;
		}
	}

	public Dictionary<GraphNode, WarhammerPathPlayerCell> FindAllReachableTiles_Blocking(UnitMovementAgentBase agent, Vector3 start, float maxLength, bool ignoreThreateningAreaCost = false)
	{
		WarhammerPathPlayer warhammerPathPlayer = _pathfindingService.ConstructWhPlayerPath(agent, start, maxLength, null, null, ignoreThreateningAreaCost);
		using (ProfileScope.New("AllFindPathTB"))
		{
			using (PathDisposable<WarhammerPathPlayer>.Get(warhammerPathPlayer, this))
			{
				_pathfindingService.FindPath_Blocking(warhammerPathPlayer, agent.TurnBasedOptions);
				return warhammerPathPlayer.GetAllNodesAndReset();
			}
		}
	}

	public void FindAllReachableTiles_Delayed(UnitMovementAgentBase agent, Vector3 start, float maxLength, Action<Dictionary<GraphNode, WarhammerPathPlayerCell>> callback, bool ignoreThreateningAreaCost = false)
	{
		WarhammerPathPlayer warhammerPathPlayer = _pathfindingService.ConstructWhPlayerPath(agent, start, maxLength, null, null, ignoreThreateningAreaCost);
		warhammerPathPlayer.Claim(_pathfindingService);
		Action<Path> item = delegate(Path p)
		{
			Dictionary<GraphNode, WarhammerPathPlayerCell> obj = ((p != null && !p.error && p is WarhammerPathPlayer warhammerPathPlayer2) ? warhammerPathPlayer2.GetAllNodesAndReset() : null);
			try
			{
				callback?.Invoke(obj);
			}
			catch (Exception ex)
			{
				PFLog.Pathfinding.Exception(ex);
			}
		};
		_pathfindingService.FindPathWithType(warhammerPathPlayer, null, agent.TurnBasedOptions, null);
		_pathfindingService.AddDelayedPath((path: warhammerPathPlayer, callback: item, delayToStep: Game.Instance.RealTimeController.CurrentSystemStepIndex + 1));
	}

	public Task<Dictionary<GraphNode, WarhammerPathAiCell>> FindAllReachableTiles_Delayed_Task(UnitMovementAgentBase agent, Vector3 start, int maxTiles, Dictionary<GraphNode, AiBrainHelper.ThreatsInfo> threateningAreaCells)
	{
		TaskCompletionSource<Dictionary<GraphNode, WarhammerPathAiCell>> tcs = new TaskCompletionSource<Dictionary<GraphNode, WarhammerPathAiCell>>();
		if (!UnitMovementAgentBase.AllAgents.Contains(agent))
		{
			PFLog.Default.Error($"Cant find reachable tiles for disabled UnitMovementAgentBase: {agent}");
			tcs.SetResult(null);
			return tcs.Task;
		}
		WarhammerPathAiMetricCostProvider traversalCostProvider = new WarhammerPathAiMetricCostProvider(agent.Unit.Data, maxTiles, threateningAreaCells);
		WarhammerPathAiMetric initialLength = new WarhammerPathAiMetric(agent.Unit.Data.GetCombatStateOptional()?.LastDiagonalCount ?? 0, 0f, 0f, 0, 0, 0);
		WarhammerPathAi warhammerPathAi = ConstructWarhammerPathAi(agent, start, initialLength, traversalCostProvider);
		warhammerPathAi.Claim(_pathfindingService);
		Action<Path> item = delegate(Path p)
		{
			Dictionary<GraphNode, WarhammerPathAiCell> result = ((p != null && !p.error && p is WarhammerPathAi warhammerPathAi2) ? warhammerPathAi2.GetAllNodesAndReset() : null);
			tcs.SetResult(result);
		};
		_pathfindingService.FindPathWithType(warhammerPathAi, null, agent.TurnBasedOptions, null);
		_pathfindingService.AddDelayedPath((path: warhammerPathAi, callback: item, delayToStep: Game.Instance.RealTimeController.CurrentSystemStepIndex + 1));
		return tcs.Task;
	}

	private static WarhammerPathCharge ConstructWhChargePath(UnitMovementAgentBase agent, Vector3 start, Vector3 destination, bool ignoreBlockers, [CanBeNull] MechanicEntity targetEntity)
	{
		BaseUnitEntity unit = (agent.Unit.Data as BaseUnitEntity) ?? throw new Exception("Only an entity based on BaseUnitEntity can use ConstructWhChargePath.");
		CustomGridNodeBase nearestNodeXZUnwalkable = start.GetNearestNodeXZUnwalkable();
		CustomGridNodeBase nearestNodeXZUnwalkable2 = destination.GetNearestNodeXZUnwalkable();
		WarhammerPathChargeMetricCostProvider traversalCostProvider = new WarhammerPathChargeMetricCostProvider(unit, nearestNodeXZUnwalkable, nearestNodeXZUnwalkable2, targetEntity);
		WarhammerPathCharge obj = WarhammerPathCharge.Construct(initialLength: new WarhammerPathChargeMetric(0f, 0), start: start, blockMode: ignoreBlockers ? BlockMode.Ignore : agent.Unit.BlockMode, traversalCostProvider: traversalCostProvider);
		obj.nnConstraint = new ConstraintWithRespectToTraversalProvider(agent.Blocker);
		obj.traversalProvider = agent.TraversalProvider;
		obj.persistentPath = true;
		return obj;
	}

	private static WarhammerPathAi ConstructWarhammerPathAi(UnitMovementAgentBase agent, Vector3 start, WarhammerPathAiMetric initialLength, ITraversalCostProvider<WarhammerPathAiMetric, WarhammerPathAiCell> traversalCostProvider)
	{
		WarhammerPathAi warhammerPathAi = WarhammerPathAi.Construct(start, agent.Unit.BlockMode, initialLength, traversalCostProvider);
		warhammerPathAi.nnConstraint = new ConstraintWithRespectToTraversalProvider(agent.Blocker);
		warhammerPathAi.traversalProvider = agent.TraversalProvider;
		warhammerPathAi.LinkTraversalProvider = agent.NodeLinkTraverser;
		return warhammerPathAi;
	}
}
