using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.Mechanics.Entities;
using Kingmaker.UnitLogic.Mechanics.Damage;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.Random;
using Kingmaker.View;
using Kingmaker.View.Mechanics.Entities;
using Kingmaker.Visual.Animation.Kingmaker;
using Kingmaker.Visual.Particles;
using Newtonsoft.Json;
using Owlcat.Runtime.Core.Logging;
using Owlcat.Runtime.Core.Utility;
using RootMotion.FinalIK;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Visual.CharactersRigidbody;

public class RigidbodyCreatureController : MonoBehaviour, IUpdatable
{
	public class ImpulseData
	{
		public Vector3 Direction;

		public float MagnitudeModifier;

		public TimeSpan Time;

		public DamageType DamageType;
	}

	public enum RagdollState
	{
		Off,
		Falling,
		Lying,
		Standing
	}

	private enum GameObjectActiveParam
	{
		Activate,
		Deactivate,
		LeaveAsIs
	}

	private enum RigidbodySleepParam
	{
		Sleep,
		WakeUp
	}

	private enum ColliderEnabledParam
	{
		Enable,
		Disable
	}

	[Serializable]
	public struct BoneImpulseMultiplier
	{
		public Rigidbody bone;

		public float multiplier;
	}

	public class BoneData : IHashable
	{
		[JsonProperty]
		public string Name = "";

		[JsonProperty(IsReference = false)]
		public Vector3 Positions;

		[JsonProperty(IsReference = false)]
		public Quaternion Rotations;

		public virtual Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			result.Append(Name);
			result.Append(ref Positions);
			result.Append(ref Rotations);
			return result;
		}
	}

	private const float DEFAULT_SETTLE_WINDOW_LENGTH_SECONDS = 0.4f;

	private const float DEFAULT_SETTLED_MAX_BONE_SHIFT = 0.1f;

	private const int SETTLED_WINDOWS_TO_STOP = 2;

	private const float DEFAULT_KICK_UP_VALUE = 0.1f;

	private static readonly LogChannel Logger = LogChannelFactory.GetOrCreate("RigidbodyCreatureController");

	[HideInInspector]
	public bool RagdollOnlyOnDeath = true;

	public GameObject RootBone;

	public List<BoneImpulseMultiplier> BoneImpulseMultipliers = new List<BoneImpulseMultiplier>();

	public bool RandomNegativeValueOnMultiplier;

	public float BaseImpulseValue = 10f;

	public float AdditionalImpulseMin;

	public float AdditionalImpulseMax;

	public float MultiplyVectorYAxis = 1f;

	public float InProneMultiplier = 1f;

	public float ImpulseValueMultiplierToParents;

	public float ImpulseValueMultiplierToChildren;

	public bool ApplyImpulseToAllBones;

	[Tooltip("Character objects with rigidbody component")]
	public List<Rigidbody> RigidBones = new List<Rigidbody>();

	[Tooltip("Time after ragdoll simulation will stop")]
	public float RagdollTime = 3f;

	[Tooltip("Should Ragdoll stop once its bones barely move over a time window. Defined by Min values below")]
	public bool ShouldStopSlowRagdoll = true;

	[Tooltip("Ragdoll stops when no bones have moved farther than this value over the window. 0 = default (0.1)")]
	public float MinAllPosition;

	[Tooltip("Length of the time window checking bones movement in seconds. 0 = default (0.4s)")]
	public float MinSecondsToStop;

	[HideInInspector]
	[Tooltip("Main bones which should be returned to source positions on creature stand up")]
	public List<Transform> BonesToReturn = new List<Transform>();

	public AbstractUnitEntityView EntityView;

	private Vector3 m_CurRootPosition;

	private Vector3[] m_WindowStartBonePositions;

	private int m_SettledWindowsInRow;

	private readonly List<BoneData> m_BonesData = new List<BoneData>();

	public List<BoneData> RagdollCurrentPositions = new List<BoneData>();

	private ImpulseData m_LastImpulse;

	public bool PostEventWithSurface = true;

	public List<RagdollPostEventWithSurface> EventTargets = new List<RagdollPostEventWithSurface>();

	private RagdollState m_State;

	private Vector3 m_DeathPoint;

	private bool m_WasGameTimeZero;

	private TimeSpan m_LastRealTime;

	private TimeSpan m_InRealTimeAccumulated;

	public float minRagdollValue = 1f;

	public float maxRagdollValue = 80f;

	private GameObject m_ActiveRagdoll;

	private List<GameObject> m_ActiveRagdollChildrens = new List<GameObject>();

	public List<GameObject> skeletonBones;

	[Tooltip("Weapon objects with rigidbody component")]
	public List<Rigidbody> WeaponRigidBones = new List<Rigidbody>();

	public List<BoneImpulseMultiplier> WeaponImpulseMultiplier = new List<BoneImpulseMultiplier>();

	public UnitEntityView UnitEntityViewRCC;

	public RagdollState State
	{
		get
		{
			return m_State;
		}
		private set
		{
			if (m_State != value)
			{
				m_State = value;
				base.enabled = value == RagdollState.Falling;
				Animator component = GetComponent<Animator>();
				if (component != null)
				{
					component.enabled = value == RagdollState.Off;
				}
				UnitAnimationManager component2 = GetComponent<UnitAnimationManager>();
				if (component2 != null)
				{
					component2.Disabled = !component.enabled;
				}
				SetFinalIkEnabled(value == RagdollState.Off);
				if (value == RagdollState.Falling || value == RagdollState.Lying)
				{
					PrepareRenderersForRagdoll();
				}
			}
		}
	}

	public TimeSpan StartTime { get; private set; }

	public TimeSpan SettleWindowStartTime { get; private set; }

	public bool IsControllingRigidbody
	{
		get
		{
			if (State != RagdollState.Falling)
			{
				return State == RagdollState.Standing;
			}
			return true;
		}
	}

	public bool RagdollWorking => State == RagdollState.Falling;

	public bool IsActive => State != RagdollState.Off;

	public bool IsRagdollPositionsRestored { get; private set; }

	private float SettleWindowLengthSeconds
	{
		get
		{
			if (!(MinSecondsToStop > 0f))
			{
				return 0.4f;
			}
			return MinSecondsToStop;
		}
	}

	private float SettledMaxBoneShift
	{
		get
		{
			if (!(MinAllPosition > 0f))
			{
				return 0.1f;
			}
			return MinAllPosition;
		}
	}

	private void SetFinalIkEnabled(bool value)
	{
		IK[] componentsInChildren = GetComponentsInChildren<IK>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = value;
		}
		Grounder[] componentsInChildren2 = GetComponentsInChildren<Grounder>(includeInactive: true);
		for (int j = 0; j < componentsInChildren2.Length; j++)
		{
			componentsInChildren2[j].enabled = value;
		}
	}

	public void SaveBonesPosition(List<BoneData> targetData)
	{
		targetData.Clear();
		foreach (Rigidbody rigidBone in RigidBones)
		{
			if (!(rigidBone == null))
			{
				BoneData item = new BoneData
				{
					Name = rigidBone.name,
					Positions = rigidBone.transform.position,
					Rotations = rigidBone.transform.rotation
				};
				targetData.Add(item);
			}
		}
	}

	private void SwitchKinematic(bool enable)
	{
		foreach (Rigidbody rigidBone in RigidBones)
		{
			if (!rigidBone.isKinematic)
			{
				rigidBone.linearVelocity = Vector3.zero;
			}
			rigidBone.ResetCenterOfMass();
			rigidBone.detectCollisions = !enable;
			rigidBone.isKinematic = enable;
			rigidBone.collisionDetectionMode = ((!enable) ? CollisionDetectionMode.Continuous : CollisionDetectionMode.ContinuousSpeculative);
		}
	}

	private void RestoreSolverIterations()
	{
		foreach (Rigidbody rigidBone in RigidBones)
		{
			rigidBone.solverIterations = Physics.defaultSolverIterations;
			rigidBone.solverVelocityIterations = Physics.defaultSolverVelocityIterations;
		}
	}

	private void SetupRigidbodies(GameObjectActiveParam gameObjectParam, RigidbodySleepParam rigidbodyParam, ColliderEnabledParam colliderParam)
	{
		bool active = gameObjectParam == GameObjectActiveParam.Activate;
		bool flag = rigidbodyParam == RigidbodySleepParam.Sleep;
		bool flag2 = colliderParam == ColliderEnabledParam.Enable;
		foreach (Rigidbody rigidBone in RigidBones)
		{
			if (gameObjectParam != GameObjectActiveParam.LeaveAsIs)
			{
				rigidBone.gameObject.SetActive(active);
			}
			if (flag)
			{
				rigidBone.Sleep();
			}
			else
			{
				rigidBone.WakeUp();
			}
			Collider component = rigidBone.GetComponent<Collider>();
			if (component != null)
			{
				component.enabled = flag2;
			}
		}
	}

	public void InitRigidbodyCreatureController()
	{
		EntityView = GetComponentInParent<AbstractUnitEntityView>();
		UnitEntityViewRCC = GetComponentInParent<UnitEntityView>();
		if (EntityView == null)
		{
			Logger.Error(this, "No EntityView found {0}", this);
			return;
		}
		if (EntityView.RigidbodyController == null)
		{
			EntityView.RigidbodyController = this;
		}
		base.enabled = false;
		State = RagdollState.Off;
		if (RootBone == null)
		{
			Logger.Error(this, "No root bone in RagdollCharacter {0}", this);
			return;
		}
		if (RigidBones.Count <= 0)
		{
			Logger.Error(this, "No rigid bones in RagdollCharacter {0}", this);
			return;
		}
		EntityView.GetComponent<SnapMapBase>().Init();
		RigidBones.RemoveAll((Rigidbody b) => b == null);
		foreach (Rigidbody rigidBone in RigidBones)
		{
			if (rigidBone.gameObject.layer != 9 && rigidBone.gameObject.layer != 29)
			{
				Logger.Error(this, "Rigidbone {0} without Unit layer. Headwalking will occur. {1}", rigidBone.name, this);
				rigidBone.gameObject.layer = 9;
			}
			rigidBone.ResetInertiaTensor();
			rigidBone.solverIterations = 0;
			rigidBone.maxDepenetrationVelocity = 1f;
			rigidBone.solverVelocityIterations = 0;
			rigidBone.maxAngularVelocity = 0f;
			rigidBone.detectCollisions = false;
			rigidBone.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
			rigidBone.isKinematic = true;
		}
		SetupRigidbodies(GameObjectActiveParam.LeaveAsIs, RigidbodySleepParam.Sleep, ColliderEnabledParam.Disable);
	}

	public void CancelRagdoll()
	{
		StopRagdoll();
		State = RagdollState.Off;
	}

	public void ReturnToAnimationState()
	{
		StopRagdoll();
		State = RagdollState.Standing;
	}

	public void StopRagdoll()
	{
		if (State == RagdollState.Falling)
		{
			SwitchKinematic(enable: true);
			SetupRigidbodies(GameObjectActiveParam.Deactivate, RigidbodySleepParam.Sleep, ColliderEnabledParam.Disable);
			SaveBonesPosition(RagdollCurrentPositions);
			base.gameObject.GetComponent<HumanoidRagdollManager>()?.Enabled(flag: false);
		}
		UnitAnimationManager component = GetComponent<UnitAnimationManager>();
		if (component != null && component.IsProne)
		{
			UnitAnimationActionHandle unitAnimationActionHandle = GetComponent<UnitAnimationManager>()?.ExclusiveHandle;
			unitAnimationActionHandle?.Action.OnUpdate(unitAnimationActionHandle, 0.1f);
		}
		State = RagdollState.Lying;
	}

	public void StartRagdoll()
	{
		if (RootBone == null || RigidBones.Count <= 0 || State == RagdollState.Falling)
		{
			return;
		}
		InitBakedCharactersBonesPosition();
		if (UnitEntityViewRCC != null)
		{
			GameObject weaponModel = UnitEntityViewRCC.HandsEquipment.GetWeaponModel(offHand: false);
			GameObject weaponModel2 = UnitEntityViewRCC.HandsEquipment.GetWeaponModel(offHand: true);
			List<GameObject> list = new List<GameObject>();
			if (weaponModel != null)
			{
				list.Add(weaponModel);
			}
			if (weaponModel2 != null)
			{
				list.Add(weaponModel2);
			}
			foreach (GameObject item2 in list)
			{
				Rigidbody component = item2.gameObject.GetComponent<Rigidbody>();
				if (component != null)
				{
					WeaponRigidBones.Add(component);
					RigidBones.Add(component);
					BoneImpulseMultiplier item = default(BoneImpulseMultiplier);
					item.bone = component;
					item.multiplier = 120f;
					WeaponImpulseMultiplier.Add(item);
					component.transform.SetParent(null, worldPositionStays: true);
				}
			}
		}
		else
		{
			PFLog.TechArt.Warning("Check unit, maybe lightweight");
		}
		State = RagdollState.Falling;
		m_DeathPoint = base.transform.position;
		SaveBonesPosition(m_BonesData);
		RestoreSolverIterations();
		SwitchKinematic(enable: false);
		SetupRigidbodies(GameObjectActiveParam.Activate, RigidbodySleepParam.WakeUp, ColliderEnabledParam.Enable);
		StartTime = Game.Instance.TimeController.GameTime;
		StartSettleWindow(StartTime);
		m_SettledWindowsInRow = 0;
		m_WasGameTimeZero = false;
		m_InRealTimeAccumulated = TimeSpan.Zero;
		base.gameObject.GetComponent<HumanoidRagdollManager>()?.Enabled(flag: true);
		if (m_LastImpulse != null && Game.Instance.TimeController.GameTime - m_LastImpulse.Time < 0.2f.Seconds())
		{
			ApplyImpulseDirectly(m_LastImpulse.Direction, m_LastImpulse.MagnitudeModifier);
		}
	}

	public void ApplyImpulse(Vector3 direction, float additionalMagnitude)
	{
		if (State == RagdollState.Falling)
		{
			ApplyImpulseDirectly(direction, additionalMagnitude);
			return;
		}
		m_LastImpulse = m_LastImpulse ?? new ImpulseData();
		m_LastImpulse.Direction = direction;
		m_LastImpulse.MagnitudeModifier = additionalMagnitude;
		m_LastImpulse.Time = Game.Instance.TimeController.GameTime;
	}

	private void ApplyImpulseDirectly(Vector3 direction, float additionalMagnitude)
	{
		if (BoneImpulseMultipliers == null || BoneImpulseMultipliers.Count == 0)
		{
			return;
		}
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		int num4 = 1;
		if (RandomNegativeValueOnMultiplier && PFStatefulRandom.Visuals.Rigidbody.value > 0.5f)
		{
			num4 = -1;
		}
		if (ApplyImpulseToAllBones)
		{
			foreach (BoneImpulseMultiplier boneImpulseMultiplier in BoneImpulseMultipliers)
			{
				Rigidbody bone = boneImpulseMultiplier.bone;
				num = ((0f != boneImpulseMultiplier.multiplier) ? boneImpulseMultiplier.multiplier : 1f);
				AbstractUnitEntity entityData = EntityView.EntityData;
				num3 = ((entityData != null && entityData.State.IsProne) ? InProneMultiplier : 1f);
				num2 = (BaseImpulseValue + PFStatefulRandom.Visuals.Rigidbody.Range(AdditionalImpulseMin, AdditionalImpulseMax)) * (float)num4 * (1f + additionalMagnitude) * num * num3;
				num2 = Mathf.Clamp(num2, minRagdollValue, maxRagdollValue);
				Vector3 impulseDirection = num2 * direction;
				float impulseValueMultiplierToParents = ImpulseValueMultiplierToParents;
				float impulseValueMultiplierToChildren = ImpulseValueMultiplierToChildren;
				float multiplyVectorYAxis = MultiplyVectorYAxis;
				ApplyImpulseToRagdoll(bone, impulseDirection, default(Vector3), zeroVerticalVector: false, default(Vector3), impulseValueMultiplierToParents, impulseValueMultiplierToChildren, multiplyVectorYAxis);
			}
		}
		else
		{
			int num5 = PFStatefulRandom.Visuals.Rigidbody.Range(0, BoneImpulseMultipliers.Count);
			Rigidbody bone2 = BoneImpulseMultipliers[num5].bone;
			num = ((num5 < BoneImpulseMultipliers.Count) ? BoneImpulseMultipliers[num5].multiplier : 1f);
			AbstractUnitEntity entityData2 = EntityView.EntityData;
			num3 = ((entityData2 != null && entityData2.State.IsProne) ? InProneMultiplier : 1f);
			num2 = (BaseImpulseValue + PFStatefulRandom.Visuals.Rigidbody.Range(AdditionalImpulseMin, AdditionalImpulseMax)) * (float)num4 * (1f + additionalMagnitude) * num * num3;
			num2 = Mathf.Clamp(num2, minRagdollValue, maxRagdollValue);
			Vector3 impulseDirection2 = num2 * direction;
			float multiplyVectorYAxis = ImpulseValueMultiplierToParents;
			float impulseValueMultiplierToChildren = ImpulseValueMultiplierToChildren;
			float impulseValueMultiplierToParents = MultiplyVectorYAxis;
			ApplyImpulseToRagdoll(bone2, impulseDirection2, default(Vector3), zeroVerticalVector: false, default(Vector3), multiplyVectorYAxis, impulseValueMultiplierToChildren, impulseValueMultiplierToParents);
		}
		foreach (BoneImpulseMultiplier item in WeaponImpulseMultiplier)
		{
			Rigidbody bone3 = item.bone;
			num = ((0f != item.multiplier) ? item.multiplier : 1f);
			AbstractUnitEntity entityData3 = EntityView.EntityData;
			num3 = ((entityData3 != null && entityData3.State.IsProne) ? InProneMultiplier : 1f);
			num2 = (BaseImpulseValue + PFStatefulRandom.Visuals.Rigidbody.Range(AdditionalImpulseMin, AdditionalImpulseMax)) * (float)num4 * (1f + additionalMagnitude) * num * num3;
			num2 = Mathf.Clamp(num2, minRagdollValue, maxRagdollValue * 1.25f);
			Vector3 impulseDirection3 = num2 * direction;
			float impulseValueMultiplierToParents = ImpulseValueMultiplierToParents;
			float impulseValueMultiplierToChildren = ImpulseValueMultiplierToChildren;
			float multiplyVectorYAxis = MultiplyVectorYAxis;
			ApplyImpulseToRagdoll(bone3, impulseDirection3, default(Vector3), zeroVerticalVector: false, default(Vector3), impulseValueMultiplierToParents, impulseValueMultiplierToChildren, multiplyVectorYAxis);
		}
	}

	public static void ApplyImpulseToRagdoll([NotNull] Rigidbody impulseTarget, Vector3 impulseDirection, Vector3 additionalDirection = default(Vector3), bool zeroVerticalVector = false, Vector3 torque = default(Vector3), float impulseValueMultiplierToParents = 0f, float impulseValueMultiplierToChildren = 0f, float multiplyVectorYAxis = 1f)
	{
		if (zeroVerticalVector)
		{
			impulseDirection = new Vector3(impulseDirection.x, 0f, impulseDirection.z);
		}
		else if (Mathf.Approximately(impulseDirection.y + additionalDirection.y, 0f))
		{
			impulseDirection.y = 0.1f;
		}
		impulseDirection = new Vector3(impulseDirection.x, impulseDirection.y * multiplyVectorYAxis, impulseDirection.z);
		impulseDirection += additionalDirection * impulseDirection.magnitude;
		impulseTarget.AddForce(impulseDirection, ForceMode.Impulse);
		if (torque != Vector3.zero)
		{
			impulseTarget.AddTorque(torque.x, torque.y, torque.z);
		}
		Rigidbody rigidbody = impulseTarget;
		float num = impulseValueMultiplierToParents;
		if (impulseValueMultiplierToParents > Mathf.Epsilon)
		{
			while (rigidbody != null)
			{
				rigidbody = rigidbody.transform.parent.GetComponent<Rigidbody>();
				if (rigidbody != null)
				{
					rigidbody.AddForce(impulseDirection * num, ForceMode.Impulse);
					num *= impulseValueMultiplierToParents;
				}
			}
		}
		if (impulseValueMultiplierToChildren > Mathf.Epsilon)
		{
			rigidbody = impulseTarget;
			Vector3 childImpulseVec = impulseDirection * impulseValueMultiplierToChildren;
			ImpulseChildren(rigidbody, childImpulseVec, impulseValueMultiplierToChildren);
		}
	}

	private static void ImpulseChildren(Rigidbody curBone, Vector3 childImpulseVec, float childImpulseValueMultiplier)
	{
		int childCount = curBone.transform.childCount;
		for (int i = 0; i < childCount; i++)
		{
			Rigidbody component = curBone.transform.GetChild(i).GetComponent<Rigidbody>();
			if (!(component == null))
			{
				component.AddForce(childImpulseVec, ForceMode.Impulse);
				ImpulseChildren(component, childImpulseVec * childImpulseValueMultiplier, childImpulseValueMultiplier);
			}
		}
	}

	public void RestoreRagdollPositions(RagdollState savedState, TimeSpan savedStartTime, TimeSpan savedStartTimeToStop)
	{
		if (RagdollCurrentPositions.Count <= 0)
		{
			return;
		}
		foreach (BoneData ragdollCurrentPosition in RagdollCurrentPositions)
		{
			foreach (Rigidbody rigidBone in RigidBones)
			{
				if (ragdollCurrentPosition.Name == rigidBone.name)
				{
					Transform obj = rigidBone.transform;
					Quaternion rotation = (rigidBone.rotation = ragdollCurrentPosition.Rotations);
					obj.rotation = rotation;
					Transform obj2 = rigidBone.transform;
					Vector3 position = (rigidBone.position = ragdollCurrentPosition.Positions);
					obj2.position = position;
					break;
				}
			}
		}
		HumanoidRagdollManager humanoidRagdollManager = GetComponent<HumanoidRagdollManager>().Or(null);
		humanoidRagdollManager?.CopyPoseFromRagdoll();
		State = savedState;
		if (State == RagdollState.Falling)
		{
			StartTime = savedStartTime;
			SettleWindowStartTime = savedStartTimeToStop;
			m_WindowStartBonePositions = null;
			m_SettledWindowsInRow = 0;
			humanoidRagdollManager?.Enabled(flag: true);
			SwitchKinematic(enable: false);
			SetupRigidbodies(GameObjectActiveParam.Activate, RigidbodySleepParam.WakeUp, ColliderEnabledParam.Enable);
		}
		else
		{
			SwitchKinematic(enable: true);
			SetupRigidbodies(GameObjectActiveParam.Deactivate, RigidbodySleepParam.Sleep, ColliderEnabledParam.Disable);
		}
		IsRagdollPositionsRestored = true;
	}

	private bool ReturnBonesToAnimatePosition()
	{
		if (BonesToReturn.Count <= 0)
		{
			return true;
		}
		SwitchKinematic(enable: true);
		bool flag = false;
		bool flag2 = false;
		foreach (Transform item in BonesToReturn)
		{
			BoneData bone = GetBone(item.transform);
			if (bone == null)
			{
				Logger.Error(this, "Bone data is null. Ragdoll stopped. {0}", this);
				return false;
			}
			if (item.transform.rotation != bone.Rotations)
			{
				Transform obj = item.transform;
				Quaternion rotation = (item.rotation = Quaternion.RotateTowards(item.transform.rotation, bone.Rotations, 80f * Game.Instance.TimeController.GameDeltaTime));
				obj.rotation = rotation;
				flag = false;
			}
			else
			{
				flag = true;
			}
		}
		foreach (Transform item2 in BonesToReturn)
		{
			BoneData bone2 = GetBone(item2.transform);
			if (bone2 == null)
			{
				Logger.Error(this, "Bone data is null. Ragdoll stopped. {0}", this);
				return false;
			}
			if (item2.transform.position != bone2.Positions)
			{
				Transform obj2 = item2.transform;
				Vector3 position = (item2.position = Vector3.MoveTowards(item2.transform.position, bone2.Positions, 2f * Game.Instance.TimeController.GameDeltaTime));
				obj2.position = position;
				flag2 = false;
			}
			else
			{
				flag2 = true;
			}
		}
		return flag && flag2;
	}

	private BoneData GetBone(Transform targetBone)
	{
		BoneData result = null;
		foreach (BoneData bonesDatum in m_BonesData)
		{
			if (targetBone.name == bonesDatum.Name)
			{
				result = bonesDatum;
			}
		}
		return result;
	}

	private void OnEnable()
	{
		Game.Instance.UpdateRigidbodyCreatureController.Add(this);
	}

	private void OnDisable()
	{
		Game.Instance.UpdateRigidbodyCreatureController.Remove(this);
	}

	void IUpdatable.Tick(float delta)
	{
		if (EntityView == null)
		{
			Logger.Error(this, "{0} EntityView link is empty. Abort!", this);
			return;
		}
		TimeSpan timeSpan = CurrentRagdollTimer();
		if (State == RagdollState.Standing && ReturnBonesToAnimatePosition())
		{
			State = RagdollState.Off;
		}
		if (State == RagdollState.Falling)
		{
			if (timeSpan > StartTime + RagdollTime.Seconds())
			{
				SpawnLootAndStopRagdoll();
			}
			else if (ShouldStopSlowRagdoll)
			{
				if (m_WindowStartBonePositions == null || m_WindowStartBonePositions.Length != RigidBones.Count)
				{
					StartSettleWindow(timeSpan);
					m_SettledWindowsInRow = 0;
				}
				else if (timeSpan >= SettleWindowStartTime + SettleWindowLengthSeconds.Seconds())
				{
					float maxBoneShiftInWindow = GetMaxBoneShiftInWindow();
					m_SettledWindowsInRow = ((maxBoneShiftInWindow <= SettledMaxBoneShift) ? (m_SettledWindowsInRow + 1) : 0);
					if (m_SettledWindowsInRow >= 2)
					{
						SpawnLootAndStopRagdoll();
					}
					else
					{
						StartSettleWindow(timeSpan);
					}
				}
			}
		}
		AbstractUnitEntity entityData = EntityView.EntityData;
		if (entityData != null && !entityData.State.IsAnimating)
		{
			StopRagdoll();
		}
	}

	private void SpawnLootAndStopRagdoll()
	{
		MaybeSpawnLootAtDeathPoint();
		StopRagdoll();
	}

	private TimeSpan CurrentRagdollTimer()
	{
		TimeController timeController = Game.Instance.TimeController;
		if (timeController.IsGameDeltaTimeZero)
		{
			if (m_WasGameTimeZero)
			{
				m_InRealTimeAccumulated += timeController.RealTime - m_LastRealTime;
			}
			m_WasGameTimeZero = true;
		}
		else
		{
			m_WasGameTimeZero = false;
		}
		m_LastRealTime = timeController.RealTime;
		return timeController.GameTime + m_InRealTimeAccumulated;
	}

	private void MaybeSpawnLootAtDeathPoint()
	{
		if (EntityView == null || EntityView.EntityData == null || !EntityView.EntityData.IsDeadAndHasLoot || m_DeathPoint == Vector3.zero)
		{
			return;
		}
		float num = float.MaxValue;
		foreach (Rigidbody rigidBone in RigidBones)
		{
			float sqrMagnitude = (rigidBone.transform.position - m_DeathPoint).sqrMagnitude;
			if (num > sqrMagnitude)
			{
				num = sqrMagnitude;
			}
		}
		if (num > BlueprintRoot.Instance.HitSystemRoot.RagdollDistanceForLootBag * BlueprintRoot.Instance.HitSystemRoot.RagdollDistanceForLootBag)
		{
			EntityView.EntityData.GetOptional<PartInventory>()?.DropLootToGround(dismember: false, m_DeathPoint, dropAttached: true);
		}
	}

	private void StartSettleWindow(TimeSpan ragdollTime)
	{
		if (m_WindowStartBonePositions == null || m_WindowStartBonePositions.Length != RigidBones.Count)
		{
			m_WindowStartBonePositions = new Vector3[RigidBones.Count];
		}
		for (int i = 0; i < RigidBones.Count; i++)
		{
			Rigidbody rigidbody = RigidBones[i];
			if (rigidbody != null)
			{
				m_WindowStartBonePositions[i] = rigidbody.position;
			}
		}
		SettleWindowStartTime = ragdollTime;
	}

	private float GetMaxBoneShiftInWindow()
	{
		float num = 0f;
		for (int i = 0; i < RigidBones.Count; i++)
		{
			Rigidbody rigidbody = RigidBones[i];
			if (!(rigidbody == null) && !WeaponRigidBones.Contains(rigidbody))
			{
				num = Mathf.Max(num, (rigidbody.position - m_WindowStartBonePositions[i]).sqrMagnitude);
			}
		}
		return Mathf.Sqrt(num);
	}

	public void InitBakedCharactersBonesPosition()
	{
		if (skeletonBones.Count == 0)
		{
			skeletonBones = GetAllChildrenInGO(base.gameObject);
		}
		if (m_ActiveRagdoll != null)
		{
			foreach (GameObject item in m_ActiveRagdollChildrens)
			{
				item.SetActive(value: true);
				GameObject gameObject = skeletonBones.FirstOrDefault((GameObject x) => x.name == item.name);
				if (gameObject != null)
				{
					Transform transform = gameObject.transform;
					item.transform.position = transform.position;
					item.transform.rotation = transform.rotation;
				}
			}
			return;
		}
		if (RigidBones.Count != 1000)
		{
			return;
		}
		foreach (Rigidbody rigidBone in RigidBones)
		{
			m_ActiveRagdollChildrens.Add(rigidBone.gameObject);
		}
		SkinnedMeshRenderer componentInChildren = EntityView.GetComponentInChildren<SkinnedMeshRenderer>();
		foreach (GameObject item in m_ActiveRagdollChildrens)
		{
			Transform transform2 = componentInChildren.bones.FirstOrDefault((Transform x) => x.name == item.name);
			item.SetActive(value: true);
			if (transform2 != null)
			{
				Transform transform3 = transform2.transform;
				item.transform.position = transform3.position;
				item.transform.rotation = transform3.rotation;
			}
		}
	}

	public void SetActiveRagdollGO(GameObject ragdoll_right_handed_go, List<GameObject> skeletonBones1)
	{
		m_ActiveRagdoll = ragdoll_right_handed_go;
		foreach (Rigidbody rigidBone in m_ActiveRagdoll.GetComponent<RigidbodyCreatureController>().RigidBones)
		{
			m_ActiveRagdollChildrens.Add(rigidBone.gameObject);
		}
		skeletonBones = skeletonBones1;
	}

	public void FindSkeleton()
	{
		skeletonBones = GetAllChildrenInGO(base.gameObject);
	}

	private List<GameObject> GetAllChildrenInGO(GameObject gameObject)
	{
		Transform transform = gameObject.transform;
		Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
		List<GameObject> list = new List<GameObject>();
		Transform[] array = componentsInChildren;
		foreach (Transform transform2 in array)
		{
			if (transform != transform2)
			{
				list.Add(transform2.gameObject);
			}
		}
		return list;
	}

	private void PrepareRenderersForRagdoll()
	{
		if (!Application.isPlaying || RootBone == null || EntityView == null)
		{
			return;
		}
		SkinnedMeshRenderer componentInChildren = EntityView.GetComponentInChildren<SkinnedMeshRenderer>();
		if (!(componentInChildren == null))
		{
			Mesh sharedMesh = componentInChildren.sharedMesh;
			if (!(sharedMesh == null))
			{
				componentInChildren.rootBone = RootBone.transform;
				Vector3 extents = sharedMesh.bounds.extents;
				float num = Mathf.Max(Mathf.Max(extents.x, extents.y), extents.z);
				float num2 = 2f * num;
				componentInChildren.localBounds = new Bounds(default(Vector3), new Vector3(num2, num2, num2));
			}
		}
	}
}
