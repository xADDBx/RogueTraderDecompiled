using System.Collections.Generic;
using System.Linq;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Controllers.Net;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Networking;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Kingmaker.Controllers.Optimization;

public class EntitiesInCameraFrustumController : IControllerDisable, IController, IControllerTick
{
	[BurstCompile]
	private struct TestInFrustrumJob : IJobParallelFor
	{
		[ReadOnly]
		public NativeArray<Plane> Planes;

		[ReadOnly]
		public NativeArray<Bounds> BoundsArray;

		[ReadOnly]
		public NativeArray<Bounds> SimBoundsArray;

		[WriteOnly]
		public NativeArray<bool> Results;

		[WriteOnly]
		public NativeArray<bool> Results_Closer;

		[WriteOnly]
		public NativeArray<bool> Results_Sim;

		public TestInFrustrumJob(Plane[] planes, NativeArray<Bounds> bounds, NativeArray<Bounds> simBounds)
		{
			Planes = new NativeArray<Plane>(planes, Allocator.TempJob);
			BoundsArray = bounds;
			SimBoundsArray = simBounds;
			Results = new NativeArray<bool>(bounds.Length, Allocator.TempJob);
			Results_Closer = new NativeArray<bool>(bounds.Length, Allocator.TempJob);
			Results_Sim = new NativeArray<bool>(bounds.Length, Allocator.TempJob);
		}

		public void Cleanup()
		{
			if (Planes.IsCreated)
			{
				Planes.Dispose();
			}
			if (Results.IsCreated)
			{
				Results.Dispose();
			}
			if (Results_Closer.IsCreated)
			{
				Results_Closer.Dispose();
			}
			if (Results_Sim.IsCreated)
			{
				Results_Sim.Dispose();
			}
		}

		public void Execute(int index)
		{
			Results[index] = TestPlanesAABB(BoundsArray, index);
			Results_Closer[index] = TestPlanesAABB(BoundsArray, index, 0.5f);
			Results_Sim[index] = TestPlanesAABB(SimBoundsArray, index);
		}

		private bool TestPlanesAABB(NativeArray<Bounds> boundsArray, int index, float mul = 1f)
		{
			Bounds bounds = boundsArray[index];
			bounds = new Bounds(bounds.center, bounds.size * mul);
			Vector3 vector = default(Vector3);
			for (int i = 0; i < Planes.Length; i++)
			{
				Vector3 normal = Planes[i].normal;
				float distance = Planes[i].distance;
				if (normal.x < 0f)
				{
					vector.x = bounds.min.x;
				}
				else
				{
					vector.x = bounds.max.x;
				}
				if (normal.y < 0f)
				{
					vector.y = bounds.min.y;
				}
				else
				{
					vector.y = bounds.max.y;
				}
				if (normal.z < 0f)
				{
					vector.z = bounds.min.z;
				}
				else
				{
					vector.z = bounds.max.z;
				}
				if (normal.x * vector.x + normal.y * vector.y + normal.z * vector.z + distance < 0f)
				{
					return false;
				}
			}
			return true;
		}
	}

	private static readonly Plane[] m_Planes = new Plane[6];

	private static NativeArray<Bounds> m_BoundsArray;

	private static NativeArray<Bounds> m_SimBoundsArray;

	private static List<MechanicEntity> m_Entities = new List<MechanicEntity>(1024);

	public void OnDisable()
	{
		foreach (Entity item in Game.Instance.State.Entities.All)
		{
			item.IsInCameraFrustum = true;
			item.IsInCameraFrustumCloser = true;
			item.IsInCameraFrustumDeterministic = true;
		}
		if (m_BoundsArray.IsCreated)
		{
			m_BoundsArray.Dispose();
		}
		if (m_SimBoundsArray.IsCreated)
		{
			m_SimBoundsArray.Dispose();
		}
	}

	public TickType GetTickType()
	{
		return TickType.Simulation;
	}

	public void Tick()
	{
		foreach (Entity item in Game.Instance.State.Entities.All)
		{
			item.IsInCameraFrustum = false;
			item.IsInCameraFrustumCloser = false;
			item.IsInCameraFrustumDeterministic = false;
		}
		foreach (PlayerCommands<SynchronizedData> player in Game.Instance.SynchronizedDataController.SynchronizedData.Players)
		{
			foreach (SynchronizedData command in player.Commands)
			{
				ProcessCamera(command.cameraType, command.camera);
			}
		}
	}

	private static void ProcessCamera(byte cameraType, CameraData cameraData)
	{
		if (cameraType == 0 && cameraData == null)
		{
			return;
		}
		switch (cameraType)
		{
		case 1:
			break;
		default:
			PFLog.Net.Error($"Unexpected CameraType value '{cameraType}'");
			break;
		case 3:
		case 4:
		{
			_ = 3;
			_ = cameraData.position;
			GeometryUtility.CalculateFrustumPlanes(cameraData.matrix, m_Planes);
			int num = Game.Instance.State.MechanicEntities.Count();
			m_Entities.Clear();
			if (!m_BoundsArray.IsCreated || m_BoundsArray.Length < num)
			{
				if (m_BoundsArray.IsCreated)
				{
					m_BoundsArray.Dispose();
				}
				if (m_SimBoundsArray.IsCreated)
				{
					m_SimBoundsArray.Dispose();
				}
				m_BoundsArray = new NativeArray<Bounds>(num, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
				m_SimBoundsArray = new NativeArray<Bounds>(num, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
			}
			foreach (MechanicEntity mechanicEntity in Game.Instance.State.MechanicEntities)
			{
				if ((!mechanicEntity.IsInCameraFrustum || !mechanicEntity.IsInCameraFrustumCloser || !mechanicEntity.IsInCameraFrustumDeterministic) && GetBoundsWithoutPosition(mechanicEntity, out var viewBounds, out var simBounds))
				{
					Vector3 center = (viewBounds.center = mechanicEntity.Position);
					simBounds.center = center;
					m_Entities.Add(mechanicEntity);
					m_BoundsArray[m_Entities.Count - 1] = viewBounds;
					m_SimBoundsArray[m_Entities.Count - 1] = simBounds;
				}
			}
			TestInFrustrumJob jobData = new TestInFrustrumJob(m_Planes, m_BoundsArray, m_SimBoundsArray);
			IJobParallelForExtensions.Schedule(jobData, m_Entities.Count, 64).Complete();
			for (int i = 0; i < m_Entities.Count; i++)
			{
				m_Entities[i].IsInCameraFrustum |= jobData.Results[i];
				m_Entities[i].IsInCameraFrustumCloser |= jobData.Results_Closer[i];
				m_Entities[i].IsInCameraFrustumDeterministic |= jobData.Results_Sim[i];
			}
			jobData.Cleanup();
			break;
		}
		}
	}

	private static bool GetBoundsWithoutPosition(MechanicEntity entity, out Bounds viewBounds, out Bounds simBounds)
	{
		if (entity is AbstractUnitEntity { View: var view })
		{
			if (view == null)
			{
				viewBounds = default(Bounds);
				simBounds = default(Bounds);
				return false;
			}
			viewBounds = view.RenderersBounds;
			simBounds = new Bounds(Vector3.zero, view.BoundsSize);
			return true;
		}
		if (entity is DestructibleEntity { View: var view2 })
		{
			if (view2 == null)
			{
				viewBounds = default(Bounds);
				simBounds = default(Bounds);
				return false;
			}
			viewBounds = view2.RenderersBounds;
			simBounds = view2.ColliderBounds;
			return true;
		}
		Bounds? bounds = entity.GetOptional<EntityBoundsPart>()?.SphereBoundsCollider?.bounds;
		if (bounds.HasValue)
		{
			viewBounds = bounds.Value;
			viewBounds.size += viewBounds.size + Vector3.one * viewBounds.size.x;
			simBounds = viewBounds;
			return true;
		}
		viewBounds = default(Bounds);
		simBounds = default(Bounds);
		return false;
	}
}
