using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using Kingmaker.View;
using Owlcat.Runtime.Core.Utility.Locator;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.Pathfinding;

public class RealTimePathfindingService : IService
{
	private static ServiceProxy<RealTimePathfindingService> InstanceProxy;

	private readonly PathfindingService _pathfindingService = PathfindingService.Instance;

	public ServiceLifetimeType Lifetime => ServiceLifetimeType.GameSession;

	public static RealTimePathfindingService Instance
	{
		get
		{
			if (InstanceProxy?.Instance == null)
			{
				Services.RegisterServiceInstance(new RealTimePathfindingService());
				InstanceProxy = Services.GetProxy<RealTimePathfindingService>();
			}
			return InstanceProxy.Instance;
		}
	}

	public ForcedPath FindPathRT_Blocking(UnitMovementAgentBase agent, Vector3 destination, float approachRadius)
	{
		ABPath aBPath = ConstructPath(agent, destination, approachRadius);
		aBPath.Claim(this);
		_pathfindingService.FindPath_Blocking(aBPath, agent.RealTimeOptions);
		if (aBPath.error)
		{
			aBPath.Release(this);
			return ForcedPath.ErrorPath;
		}
		ForcedPath result = ForcedPath.Construct(aBPath);
		aBPath.Release(this);
		return result;
	}

	public ABPath FindPathRT(UnitMovementAgentBase agent, Vector3 destination, float approachRadius, [NotNull] Action<ForcedPath> callback)
	{
		return FindPathRT_Delayed(agent, destination, approachRadius, 1, callback);
	}

	public ABPath FindPathRT_Delayed(UnitMovementAgentBase agent, Vector3 destination, float approachRadius, int delaySteps, [NotNull] Action<ForcedPath> callback)
	{
		ABPath aBPath = ConstructPath(agent, destination, approachRadius);
		aBPath.Claim(_pathfindingService);
		_pathfindingService.FindPathWithType(aBPath, new PathfindingService.PostProcessData(approachRadius), agent.RealTimeOptions, null);
		_pathfindingService.AddDelayedPath((path: aBPath, callback: delegate(Path p)
		{
			ForcedPath obj = ForcedPath.Construct(p);
			try
			{
				callback(obj);
			}
			catch (Exception ex)
			{
				PFLog.Pathfinding.Exception(ex);
			}
		}, delayToStep: Game.Instance.RealTimeController.CurrentSystemStepIndex + delaySteps));
		return aBPath;
	}

	public Task<ForcedPath> FindPathRTAsync(UnitMovementAgentBase agent, Vector3 destination, float approachRadius)
	{
		TaskCompletionSource<ForcedPath> completionSource = new TaskCompletionSource<ForcedPath>();
		FindPathRT(agent, destination, approachRadius, delegate(ForcedPath path)
		{
			completionSource.SetResult(path);
		});
		return completionSource.Task;
	}

	private static ABPath ConstructPath(UnitMovementAgentBase agent, Vector3 destination, float approachRadius)
	{
		if (approachRadius > 0.35f)
		{
			WarhammerXPath warhammerXPath = WarhammerXPath.Construct(agent.Position, destination);
			warhammerXPath.nnConstraint.constrainArea = true;
			warhammerXPath.endingCondition = new LosPathCondition(warhammerXPath, approachRadius - 0.2f, checkLos: false);
			warhammerXPath.LinkTraversalProvider = agent.NodeLinkTraverser;
			return warhammerXPath;
		}
		WarhammerABPath warhammerABPath = WarhammerABPath.Construct(agent.Position, destination);
		warhammerABPath.nnConstraint.constrainArea = true;
		warhammerABPath.LinkTraversalProvider = agent.NodeLinkTraverser;
		return warhammerABPath;
	}
}
