using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Mechanics;
using Newtonsoft.Json;
using Pathfinding;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public class UnitPartForceMove : BaseUnitPart, IHashable
{
	public class Chunk : IHashable
	{
		[JsonProperty]
		public float MaxTime;

		[JsonProperty]
		public float PassedTime;

		[JsonProperty]
		public bool ProvokeAttackOfOpportunity;

		[JsonProperty]
		public bool IgnoreNavmesh;

		[JsonProperty]
		public int CollisionDamageRank;

		[JsonProperty]
		public EntityRef<MechanicEntity> CollisionEntityRef;

		[JsonProperty(IsReference = false)]
		public Vector3 TargetPosition;

		[JsonProperty]
		public int DistanceCells;

		[JsonProperty]
		public MechanicEntity Pusher;

		[JsonProperty]
		public bool LastTick;

		[JsonProperty]
		public bool SuppressAnimation;

		public bool IsFinished
		{
			get
			{
				if (IsFinishedMove)
				{
					return LastTick;
				}
				return false;
			}
		}

		public bool IsFinishedMove => PassedTime >= MaxTime;

		public float RemainingTime => Mathf.Max(0f, MaxTime - PassedTime);

		public virtual Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			result.Append(ref MaxTime);
			result.Append(ref PassedTime);
			result.Append(ref ProvokeAttackOfOpportunity);
			result.Append(ref IgnoreNavmesh);
			result.Append(ref CollisionDamageRank);
			EntityRef<MechanicEntity> obj = CollisionEntityRef;
			Hash128 val = StructHasher<EntityRef<MechanicEntity>>.GetHash128(ref obj);
			result.Append(ref val);
			result.Append(ref TargetPosition);
			result.Append(ref DistanceCells);
			Hash128 val2 = ClassHasher<MechanicEntity>.GetHash128(Pusher);
			result.Append(ref val2);
			result.Append(ref LastTick);
			result.Append(ref SuppressAnimation);
			return result;
		}
	}

	private const float NoClipPushSpeed = 5f;

	[JsonProperty]
	private readonly Queue<Chunk> m_Chunks = new Queue<Chunk>();

	public Chunk Active
	{
		get
		{
			Chunk result;
			while (m_Chunks.TryPeek(out result))
			{
				if (!result.IsFinished)
				{
					return result;
				}
				m_Chunks.Dequeue();
			}
			return null;
		}
	}

	public static float SlideSeconds(float distanceMeters)
	{
		return distanceMeters / 5f;
	}

	public static bool CanPush(MechanicEntity unit)
	{
		if (!unit.Features.DisablePush)
		{
			return unit.MaybeAnimationManager != null;
		}
		return false;
	}

	public Chunk Push(GraphNode targetNode, bool provokeAttackOfOpportunity, int cellsRemaining = 0, MechanicEntity pusher = null, MechanicEntity collisionEntity = null, bool suppressAnimation = false)
	{
		if (!CanPush(base.Owner))
		{
			return null;
		}
		Vector3 vector = targetNode.Vector3Position - base.Owner.Position;
		int num = Mathf.RoundToInt(vector.magnitude / GraphParamsMechanicsCache.GridCellSize);
		float time = GetTime(num, vector.magnitude, suppressAnimation);
		if (time == 0f)
		{
			PFLog.Default.Error("Push time is zero");
			return null;
		}
		base.Owner.View.MovementAgent.Blocker.Unblock();
		base.Owner.View.MovementAgent.Blocker.Block(targetNode);
		Chunk chunk = new Chunk
		{
			MaxTime = time,
			ProvokeAttackOfOpportunity = provokeAttackOfOpportunity,
			CollisionDamageRank = cellsRemaining,
			CollisionEntityRef = collisionEntity,
			TargetPosition = targetNode.Vector3Position,
			DistanceCells = num,
			Pusher = pusher,
			SuppressAnimation = suppressAnimation
		};
		m_Chunks.Enqueue(chunk);
		return chunk;
	}

	public void CollideInPlace(int cellsRemaining, MechanicEntity pusher, MechanicEntity collisionEntity = null)
	{
		if (CanPush(base.Owner))
		{
			if (Active == null)
			{
				base.Owner.View.MovementAgent.Blocker.BlockAtCurrentPosition();
			}
			m_Chunks.Enqueue(new Chunk
			{
				CollisionDamageRank = cellsRemaining,
				CollisionEntityRef = collisionEntity,
				TargetPosition = base.Owner.Position,
				Pusher = pusher,
				SuppressAnimation = true
			});
		}
	}

	public bool PushAlongPath(List<CustomGridNodeBase> waypoints, int cellsRemaining, MechanicEntity pusher)
	{
		if (waypoints.Count == 0 || !CanPush(base.Owner))
		{
			return false;
		}
		float num = 0f;
		Vector3 a = base.Owner.Position;
		foreach (CustomGridNodeBase waypoint in waypoints)
		{
			num += Vector3.Distance(a, waypoint.Vector3Position);
			a = waypoint.Vector3Position;
		}
		int num2 = Mathf.Max(1, Mathf.RoundToInt(num / GraphParamsMechanicsCache.GridCellSize));
		float[] forceMoveTime = base.Owner.View.AnimationManager.ForceMoveTime;
		if (forceMoveTime != null)
		{
			num2 = Mathf.Min(num2, forceMoveTime.Length - 1);
		}
		float time = GetTime(num2, num, suppressAnimation: false);
		if (time == 0f)
		{
			PFLog.Default.Error("Push time is zero");
			return false;
		}
		base.Owner.View.MovementAgent.Blocker.Unblock();
		base.Owner.View.MovementAgent.Blocker.Block(waypoints[waypoints.Count - 1]);
		a = base.Owner.Position;
		for (int i = 0; i < waypoints.Count; i++)
		{
			Vector3 vector3Position = waypoints[i].Vector3Position;
			m_Chunks.Enqueue(new Chunk
			{
				MaxTime = time * Vector3.Distance(a, vector3Position) / num,
				CollisionDamageRank = ((i == waypoints.Count - 1) ? cellsRemaining : 0),
				TargetPosition = vector3Position,
				DistanceCells = num2,
				Pusher = pusher
			});
			a = vector3Position;
		}
		return true;
	}

	private float GetTime(int cells, float distance, bool suppressAnimation)
	{
		if (!suppressAnimation)
		{
			float[] forceMoveTime = base.Owner.View.AnimationManager.ForceMoveTime;
			if (forceMoveTime != null)
			{
				return forceMoveTime[cells];
			}
		}
		return SlideSeconds(distance);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		Queue<Chunk> chunks = m_Chunks;
		if (chunks != null)
		{
			foreach (Chunk item in chunks)
			{
				Hash128 val2 = ClassHasher<Chunk>.GetHash128(item);
				result.Append(ref val2);
			}
		}
		return result;
	}
}
