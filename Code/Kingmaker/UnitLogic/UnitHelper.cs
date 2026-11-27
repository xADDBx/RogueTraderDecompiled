using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Code.Visual.Animation;
using Core.Cheats;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Root;
using Kingmaker.Cheats;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.Designers;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.EntitySystem.Stats.Base;
using Kingmaker.Enums;
using Kingmaker.GameCommands;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Networking;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.QA;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.SpaceCombat.MeteorStream;
using Kingmaker.UI.Common;
using Kingmaker.UI.PathRenderer;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Levelup.Obsolete;
using Kingmaker.UnitLogic.Levelup.Obsolete.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Damage;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Utility.BuildModeUtils;
using Kingmaker.Utility.CodeTimer;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.GuidUtility;
using Kingmaker.Utility.StatefulRandom;
using Kingmaker.Utility.UnityExtensions;
using Kingmaker.View;
using Kingmaker.View.Covers;
using Kingmaker.Visual.CharacterSystem;
using Owlcat.Runtime.Core.Logging;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic;

public static class UnitHelper
{
	public class PreviewUnit : ContextFlag<PreviewUnit>
	{
	}

	public class ChargenUnit : ContextFlag<ChargenUnit>
	{
	}

	public class RespecInProgress : ContextFlag<RespecInProgress>
	{
	}

	public class DoNotCreateItems : ContextFlag<DoNotCreateItems>
	{
	}

	public class UnitBeingDestroyed : ContextFlag<UnitBeingDestroyed>
	{
	}

	public class SuppressedUnitReplacement : ContextFlag<SuppressedUnitReplacement>
	{
	}

	public class UnitHologram : ContextFlag<UnitHologram>
	{
	}

	public struct DamageEstimate
	{
		public int Value;

		public bool BypassDR;

		public DamageData[] Chunks;
	}

	private class CloseToFarNodesEnumerator : IDisposable, IEnumerator<CustomGridNodeBase>, IEnumerator
	{
		private class NodeData : IComparable<NodeData>
		{
			public readonly CustomGridNodeBase node;

			public readonly int pathLenght;

			public readonly int diagonalCount;

			public NodeData(CustomGridNodeBase node, int pathLenght, int diagonalCount)
			{
				this.node = node;
				this.pathLenght = pathLenght;
				this.diagonalCount = diagonalCount;
			}

			public int CompareTo(NodeData other)
			{
				if (pathLenght != other.pathLenght)
				{
					return pathLenght - other.pathLenght;
				}
				return diagonalCount - other.diagonalCount;
			}
		}

		private HashSet<CustomGridNodeBase> m_Processed;

		private PriorityQueue<NodeData> m_Queue;

		private Vector3 m_Position;

		private bool m_Started;

		public CustomGridNodeBase Current => m_Queue.Peek().node;

		object IEnumerator.Current => m_Queue.Peek().node;

		public CloseToFarNodesEnumerator(Vector3 position)
		{
			m_Processed = CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get();
			m_Queue = CollectionPool<PriorityQueue<NodeData>, NodeData>.Get();
			m_Position = position;
		}

		public void Dispose()
		{
			CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Release(m_Processed);
			CollectionPool<PriorityQueue<NodeData>, NodeData>.Release(m_Queue);
		}

		public bool MoveNext()
		{
			if (!m_Started)
			{
				m_Started = true;
				CustomGridNodeBase nearestNodeXZ = m_Position.GetNearestNodeXZ();
				if (nearestNodeXZ != null)
				{
					m_Queue.Enqueue(new NodeData(nearestNodeXZ, 0, 0));
				}
			}
			else
			{
				m_Processed.Add(m_Queue.Dequeue().node);
			}
			while (m_Queue.Count > 0 && m_Processed.Contains(m_Queue.Peek().node))
			{
				m_Queue.Dequeue();
			}
			while (m_Queue.Count > 0)
			{
				NodeData nodeData = m_Queue.Peek();
				if (m_Processed.Contains(nodeData.node))
				{
					m_Queue.Dequeue();
					continue;
				}
				CustomGridNodeBase node = nodeData.node;
				for (int i = 0; i < 8; i++)
				{
					CustomGridNodeBase neighbourAlongDirection = node.GetNeighbourAlongDirection(i);
					if (neighbourAlongDirection != null)
					{
						bool flag = i > 3;
						int num = nodeData.diagonalCount + (flag ? 1 : 0);
						int pathLenght = nodeData.pathLenght + 1 + ((flag && num % 2 == 0) ? 1 : 0);
						m_Queue.Enqueue(new NodeData(neighbourAlongDirection, pathLenght, num));
					}
				}
				break;
			}
			return m_Queue.Count > 0;
		}

		public void Reset()
		{
			m_Processed.Clear();
			m_Queue.Clear();
			m_Started = false;
		}
	}

	public enum MoveCommandStatus
	{
		NewCommandCreated,
		SamePath,
		NotEnoughPathPoints,
		NoReachableTile,
		NoForcedPath,
		NoStartingCell,
		CannotMove,
		NotEnoughMovementPoints,
		DestinationUnreachable
	}

	public static BaseUnitEntity Copy(this BaseUnitEntity unit, bool createView, bool preview, bool copyItems = true, bool forceEnableBuffs = false)
	{
		LevelUpController levelUpController = Game.Instance.LevelUpController;
		Game.Instance.LevelUpController = null;
		try
		{
			using (ProfileScope.New("Copy Unit"))
			{
				return CopyInternal(unit, createView, preview, copyItems, forceEnableBuffs);
			}
		}
		catch (Exception exception)
		{
			LogChannel.Default.ExceptionWithReport(exception, null);
			return null;
		}
		finally
		{
			Game.Instance.LevelUpController = levelUpController;
		}
	}

	private static BaseUnitEntity CopyInternal(BaseUnitEntity unit, bool createView, bool preview, bool copyItems, bool forceEnableBuffs = false)
	{
		using (ContextData<DisableStatefulRandomContext>.RequestIf(preview))
		{
			BaseUnitEntity baseUnitEntity;
			using (ContextData<PreviewUnit>.RequestIf(preview))
			{
				using (ContextData<DoNotCreateItems>.Request())
				{
					using (ContextData<AddClassLevels.DoNotCreatePlan>.RequestIf(preview))
					{
						baseUnitEntity = unit.OriginalBlueprint.CreateEntity();
					}
				}
			}
			baseUnitEntity.CopyOf = unit;
			baseUnitEntity.Unsubscribe();
			baseUnitEntity.Description.SetName(unit.Description.CustomName);
			baseUnitEntity.UISettings.SetPortrait(unit.Portrait);
			baseUnitEntity.ViewSettings.SetDoll(unit.ViewSettings.Doll);
			baseUnitEntity.Inventory.EnsureOwn();
			if (preview && !forceEnableBuffs)
			{
				baseUnitEntity.Facts.EnsureFactProcessor<BuffCollection>().SetupPreview(baseUnitEntity);
			}
			baseUnitEntity.Progression.CopyFrom(unit.Progression);
			CopyFacts(unit, baseUnitEntity);
			if (copyItems)
			{
				CopyItems(unit, baseUnitEntity);
			}
			if (createView)
			{
				UnitEntityView view = baseUnitEntity.CreateView();
				baseUnitEntity.AttachView(view);
			}
			baseUnitEntity.Subscribe();
			return baseUnitEntity;
		}
	}

	private static void CopyFacts(BaseUnitEntity original, BaseUnitEntity target)
	{
		foreach (EntityFact item in original.Facts.List)
		{
			if (item.MaybeContext?.Root.AssociatedBlueprint is BlueprintItemEnchantment)
			{
				continue;
			}
			UnitFact unitFact = item as UnitFact;
			if (item.SourceItem != null)
			{
				continue;
			}
			Feature feature = unitFact as Feature;
			Feature feature2 = ((feature != null) ? target.Progression.Features.Get(feature.Blueprint) : null);
			if ((feature != null && (feature2 == null || feature2.GetRank() < feature.GetRank())) || !target.Facts.Contains(item.Blueprint))
			{
				MechanicsContext mechanicsContext = item.MaybeContext?.ParentContext;
				MechanicsContext mechanicsContext2 = mechanicsContext?.CloneFor(mechanicsContext.AssociatedBlueprint, target);
				mechanicsContext2?.UnlinkParent();
				EntityFact entityFact = feature2 ?? ((unitFact != null) ? unitFact.Blueprint.CreateFact(mechanicsContext2, target, null) : new EntityFact(item.Blueprint));
				if (entityFact is Feature feature3 && feature != null)
				{
					feature3.SetSamePathSource(feature);
					feature3.Param = feature.Param;
				}
				if (entityFact is IFactWithRanks factWithRanks && unitFact is IFactWithRanks factWithRanks2)
				{
					int count = factWithRanks2.Rank - entityFact.GetRank();
					factWithRanks.AddRank(count);
				}
				if (entityFact != feature2)
				{
					target.Facts.Add(entityFact);
				}
			}
		}
	}

	private static void CopyItems(BaseUnitEntity original, BaseUnitEntity target)
	{
		target.Body.CurrentHandEquipmentSetIndex = original.Body.CurrentHandEquipmentSetIndex;
		List<ItemSlot> list = original.Body.EquipmentSlots.ToTempList();
		List<ItemSlot> list2 = target.Body.EquipmentSlots.ToTempList();
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] is EquipmentSlot<BlueprintItemMechadendrite> equipmentSlot)
			{
				ItemEntity item = equipmentSlot.MaybeItem?.Blueprint.CreateEntity();
				if (item == null)
				{
					continue;
				}
				ItemSlot itemSlot = list2.FirstOrDefault((ItemSlot s) => s.CanInsertItem(item) && (!s.HasItem || s.CanRemoveItem()) && s.MaybeItem?.Blueprint == item.Blueprint);
				if (itemSlot != null)
				{
					if (itemSlot.HasItem)
					{
						itemSlot.RemoveItem();
					}
					itemSlot.InsertItem(item);
				}
				else
				{
					EquipmentSlot<BlueprintItemMechadendrite> equipmentSlot2 = new EquipmentSlot<BlueprintItemMechadendrite>(target);
					target?.Body.EquipmentSlots.Add(equipmentSlot2);
					target?.Body.AllSlots.Add(equipmentSlot2);
					target?.Body.Mechadendrites.Add(equipmentSlot2);
					equipmentSlot2.InsertItem(item);
				}
			}
			else
			{
				ItemSlot itemSlot2 = list[i];
				if (itemSlot2.MaybeItem != null)
				{
					list2[i].InsertItem(itemSlot2.MaybeItem.Blueprint.CreateEntity());
				}
			}
		}
	}

	public static BaseUnitEntity SummonCopy(BaseUnitEntity source, BlueprintUnit bp, SceneEntitiesState state, bool doNotCreateItems)
	{
		BaseUnitEntity baseUnitEntity;
		using (ContextData<DoNotCreateItems>.RequestIf(doNotCreateItems))
		{
			baseUnitEntity = bp.CreateEntity();
		}
		baseUnitEntity.ViewSettings.SetCustomPrefabGuid(source.ViewSettings.PrefabGuid);
		baseUnitEntity.Description.SetName(source.CharacterName);
		baseUnitEntity.Description.SetGender(source.Gender);
		baseUnitEntity.Asks.SetCustom(source.Asks.List);
		baseUnitEntity.State.Size = source.State.Size;
		baseUnitEntity.Faction.Set(BlueprintRoot.Instance.SystemMechanics.FactionCutsceneNeutral);
		baseUnitEntity.CombatGroup.Id = Uuid.Instance.CreateString();
		if (source.UISettings.PortraitBlueprint != null)
		{
			baseUnitEntity.UISettings.SetPortrait(source.UISettings.PortraitBlueprint);
		}
		else
		{
			baseUnitEntity.UISettings.SetPortrait(source.UISettings.Portrait);
		}
		baseUnitEntity.ViewSettings.SetDoll(source.ViewSettings.Doll);
		baseUnitEntity.Description.SetUseClassEquipment(source.Description.UseClassEquipment);
		baseUnitEntity.GetOrCreate<UnitPartUnlootable>();
		baseUnitEntity.Progression.CopyFrom(source.Progression);
		CopyFacts(source, baseUnitEntity);
		CopyItems(source, baseUnitEntity);
		foreach (StatType value in EnumUtils.GetValues<StatType>())
		{
			ModifiableValue statOptional = source.Stats.GetStatOptional(value);
			ModifiableValue statOptional2 = baseUnitEntity.Stats.GetStatOptional(value);
			if (statOptional != null && statOptional2 != null)
			{
				statOptional2.BaseValue = statOptional.BaseValue;
			}
		}
		if (baseUnitEntity.Faction.IsPlayer)
		{
			baseUnitEntity.Inventory.EnsureOwn();
		}
		UnitEntityView view = baseUnitEntity.CreateView();
		baseUnitEntity.AttachView(view);
		Game.Instance.EntitySpawner.SpawnEntityImmediately(baseUnitEntity, state);
		return baseUnitEntity;
	}

	public static bool IsCustomCompanion(this BaseUnitEntity _this)
	{
		return _this.OriginalBlueprint == BlueprintRoot.Instance.CustomCompanion;
	}

	public static bool IsPregenCustomCompanion(this BaseUnitEntity unitEntity)
	{
		return BlueprintRoot.Instance.CharGenRoot.IsBlueprintCompanionPregen(unitEntity.OriginalBlueprint);
	}

	public static bool IsInCompanionRoster(this MechanicEntity _this)
	{
		CompanionState companionState = _this.GetOptional<UnitPartCompanion>()?.State ?? CompanionState.None;
		if (_this != Game.Instance.Player.MainCharacter.Entity && companionState != CompanionState.InParty && companionState != CompanionState.InPartyDetached)
		{
			return companionState == CompanionState.Remote;
		}
		return true;
	}

	public static bool IsNavigatorCompanion(this BaseUnitEntity _this)
	{
		return _this.Progression.GetRank(BlueprintRoot.Instance.NavigatorOccupation) > 0;
	}

	public static BaseUnitEntity CreatePreview(this BaseUnitEntity _this, bool createView, bool forceEnableBuffs = false)
	{
		if (_this.IsPet)
		{
			return _this.Master.CreatePreview(createView, forceEnableBuffs).GetOptional<UnitPartPetOwner>()?.PetUnit;
		}
		return _this.Copy(createView, preview: true, copyItems: true, forceEnableBuffs);
	}

	[CanBeNull]
	public static WeaponSlot GetThreatHandMelee(this MechanicEntity unit)
	{
		PartUnitBody bodyOptional = unit.GetBodyOptional();
		if (bodyOptional == null)
		{
			return null;
		}
		if (unit.IsThreatHandMelee(bodyOptional.PrimaryHand))
		{
			return bodyOptional.PrimaryHand;
		}
		if (unit.IsThreatHandMelee(bodyOptional.SecondaryHand))
		{
			return bodyOptional.SecondaryHand;
		}
		foreach (WeaponSlot additionalLimb in bodyOptional.AdditionalLimbs)
		{
			if (unit.IsThreatHandMelee(additionalLimb))
			{
				return additionalLimb;
			}
		}
		return null;
	}

	[CanBeNull]
	public static WeaponSlot GetThreatHandRanged(this MechanicEntity unit)
	{
		PartUnitBody bodyOptional = unit.GetBodyOptional();
		if (bodyOptional != null && unit.IsThreatHandRanged(bodyOptional.PrimaryHand))
		{
			return bodyOptional.PrimaryHand;
		}
		return null;
	}

	[CanBeNull]
	public static WeaponSlot GetThreatHandRangedAnyHand(this MechanicEntity unit)
	{
		PartUnitBody bodyOptional = unit.GetBodyOptional();
		if (bodyOptional == null)
		{
			return null;
		}
		if (unit.IsThreatHandRanged(bodyOptional.PrimaryHand))
		{
			return bodyOptional.PrimaryHand;
		}
		if (unit.IsThreatHandRanged(bodyOptional.SecondaryHand))
		{
			return bodyOptional.SecondaryHand;
		}
		return null;
	}

	[CanBeNull]
	public static WeaponSlot GetThreatHand(this MechanicEntity unit)
	{
		using (ProfileScope.New("GetThreatHand"))
		{
			PartUnitBody bodyOptional = unit.GetBodyOptional();
			if (bodyOptional == null)
			{
				return null;
			}
			UnitPartAttackOfOpportunityModifier optional = unit.Parts.GetOptional<UnitPartAttackOfOpportunityModifier>();
			if (optional != null && optional.EnableAndPrioritizeRangedAttack)
			{
				if (unit.IsThreatHandRanged(bodyOptional.PrimaryHand) && PartAbilitySettings.GetThreatenedAreaSetting(unit, bodyOptional.PrimaryHand.Weapon.Blueprint.WeaponAbilities.Ability1.Ability) != BlueprintAbility.UsingInThreateningAreaType.CannotUse)
				{
					return bodyOptional.PrimaryHand;
				}
				if (unit.IsThreatHandRanged(bodyOptional.SecondaryHand) && PartAbilitySettings.GetThreatenedAreaSetting(unit, bodyOptional.SecondaryHand.Weapon.Blueprint.WeaponAbilities.Ability1.Ability) != BlueprintAbility.UsingInThreateningAreaType.CannotUse)
				{
					return bodyOptional.SecondaryHand;
				}
			}
			if (unit.IsThreatHandMelee(bodyOptional.PrimaryHand))
			{
				return bodyOptional.PrimaryHand;
			}
			if (unit.IsThreatHandMelee(bodyOptional.SecondaryHand))
			{
				return bodyOptional.SecondaryHand;
			}
			foreach (WeaponSlot additionalLimb in bodyOptional.AdditionalLimbs)
			{
				if (unit.IsThreatHandMelee(additionalLimb))
				{
					return additionalLimb;
				}
			}
			return null;
		}
	}

	private static bool IsThreatHandMelee(this MechanicEntity unit, WeaponSlot hand)
	{
		return hand.IsMelee;
	}

	private static bool IsThreatHandRanged(this MechanicEntity unit, WeaponSlot hand)
	{
		return hand.IsRanged;
	}

	public static bool CanAttack(this MechanicEntity unit, ItemEntityWeapon weapon)
	{
		UnitPartAttackTypeRestriction optional = unit.GetOptional<UnitPartAttackTypeRestriction>();
		if (weapon != null && optional != null)
		{
			return optional.CanAttack(weapon.Blueprint.AttackType);
		}
		return true;
	}

	public static bool CanAttackOfOpportunity(this BaseUnitEntity unit, bool canUseInRange)
	{
		WeaponSlot weaponSlot = unit.GetThreatHand();
		if (weaponSlot == null && canUseInRange)
		{
			weaponSlot = unit.GetThreatHandRangedAnyHand();
		}
		if (weaponSlot?.GetAttackOfOpportunityAbility(unit, canUseInRange) == null)
		{
			return false;
		}
		if (weaponSlot.HasShield)
		{
			return true;
		}
		UnitPartAttackTypeRestriction optional = unit.GetOptional<UnitPartAttackTypeRestriction>();
		if (optional == null)
		{
			return true;
		}
		ItemEntityWeapon maybeWeapon = weaponSlot.MaybeWeapon;
		if (maybeWeapon != null)
		{
			return optional.CanAttack(maybeWeapon.Blueprint.AttackType);
		}
		return true;
	}

	public static bool CanAttack(this BaseUnitEntity unit, Func<BaseUnitEntity, ItemEntityWeapon> weaponGetter)
	{
		UnitPartAttackTypeRestriction optional = unit.GetOptional<UnitPartAttackTypeRestriction>();
		if (optional == null)
		{
			return true;
		}
		ItemEntityWeapon itemEntityWeapon = weaponGetter?.Invoke(unit);
		if (itemEntityWeapon != null)
		{
			return optional.CanAttack(itemEntityWeapon.Blueprint.AttackType);
		}
		return true;
	}

	public static bool IsAttackOfOpportunityReach(this BaseUnitEntity attacker, GraphNode targetNode, Vector3 attackerPosition, IntRect targetSize, WeaponSlot hand)
	{
		using (ProfileScope.New("IsAttackOfOpportunityReach"))
		{
			int attackOfOpportunityThreatingRange = hand.GetAttackOfOpportunityThreatingRange(attacker);
			return WarhammerGeometryUtils.DistanceToInCells(attackerPosition, attacker.SizeRect, targetNode.Vector3Position, targetSize) <= attackOfOpportunityThreatingRange && attacker.Vision.HasLOS(targetNode, attackerPosition + LosCalculations.EyeShift) && LosCalculations.HasMeleeLos(attackerPosition, attacker.SizeRect, targetNode.Vector3Position, targetSize);
		}
	}

	public static void SetUnitEquipmentColorRampIndex(this BaseUnitEntity unit, RampColorPreset.IndexSet rampIndex)
	{
		if (unit.ViewSettings.Doll == null)
		{
			unit.ViewSettings.SetDoll(new DollData());
		}
		if (!unit.IsPet)
		{
			unit.ViewSettings.Doll.ClothesSecondaryIndex = rampIndex.SecondaryIndex;
			unit.ViewSettings.Doll.ClothesPrimaryIndex = rampIndex.PrimaryIndex;
		}
		else
		{
			PetCharacter componentInChildren = unit.View.gameObject.GetComponentInChildren<PetCharacter>();
			if (componentInChildren == null)
			{
				PFLog.Default.Warning("SetUnitEquipmentColorRampIndex: PetCharacter component not found on pet: " + unit.CharacterName);
				return;
			}
			unit.ViewSettings.Doll.PetRamp01Index = rampIndex.PrimaryIndex;
			unit.ViewSettings.Doll.PetRamp02Index = rampIndex.SecondaryIndex;
			componentInChildren.ApplyRampsByIndicesFromOwnPresets(rampIndex.PrimaryIndex, rampIndex.SecondaryIndex);
			PFLog.TechArt.Log($"SetUnitEquipmentColorRampIndex: Applied pet ramps {rampIndex.PrimaryIndex}, {rampIndex.SecondaryIndex} to pet: {unit.CharacterName}");
		}
		EventBus.RaiseEvent((IMechanicEntity)unit, (Action<IUnitVisualChangeHandler>)delegate(IUnitVisualChangeHandler h)
		{
			h.HandleUnitChangeEquipmentColor(rampIndex.PrimaryIndex, secondary: false);
		}, isCheckRuntime: true);
	}

	public static DamageEstimate EstimateDamage(ItemEntityWeapon weapon, BaseUnitEntity target)
	{
		RuleCalculateStatsWeapon weaponStats = weapon.GetWeaponStats(weapon.Wielder ?? Game.Instance.DefaultUnit);
		DamageData damageData = weaponStats.ResultDamage.Copy();
		float num = weaponStats.ResultDamage.AverageValue;
		DamageEstimate result = default(DamageEstimate);
		result.Value = Math.Max(1, (int)num);
		result.BypassDR = true;
		result.Chunks = new DamageData[1] { damageData };
		return result;
	}

	public static Vector3 GetUnitSpawnerSize(BlueprintUnit unit)
	{
		Vector3 vector = new Vector3(1.35f, 1.35f, 1.35f);
		switch (unit?.Size ?? Size.Medium)
		{
		case Size.Fine:
			return vector * 0.1f;
		case Size.Diminutive:
			return vector * 0.3f;
		case Size.Tiny:
			return vector * 0.5f;
		case Size.Small:
			return vector * 0.7f;
		case Size.Large:
			return vector * 2f;
		case Size.Huge:
			return vector * 3f;
		case Size.Gargantuan:
			return vector * 4f;
		case Size.Colossal:
			return vector * 5f;
		case Size.Frigate_1x2:
			return vector * 1.2f;
		case Size.Cruiser_2x4:
			return vector * 2f;
		case Size.GrandCruiser_3x6:
			return vector * 3f;
		default:
			throw new ArgumentOutOfRangeException();
		case Size.Medium:
		case Size.Raider_1x1:
			return vector;
		}
	}

	public static bool IsStoryCompanion(this BaseUnitEntity unit)
	{
		return unit.Blueprint.GetComponent<UnitIsStoryCompanion>() != null;
	}

	public static void UpdateDropTransform(BaseUnitEntity ownerUnit, Transform loot, Vector3 rotation)
	{
		float scaleMultiplierBySize = GetScaleMultiplierBySize(ownerUnit);
		loot.localScale = new Vector3(scaleMultiplierBySize, scaleMultiplierBySize, scaleMultiplierBySize);
		loot.rotation = Quaternion.Euler(rotation);
	}

	public static float GetScaleMultiplierBySize(BaseUnitEntity ownerUnit)
	{
		BlueprintUnit blueprintUnit = ownerUnit?.Blueprint;
		if (blueprintUnit == null)
		{
			return 1f;
		}
		return blueprintUnit.Size switch
		{
			Size.Fine => 0.1f, 
			Size.Diminutive => 0.25f, 
			Size.Tiny => 0.5f, 
			Size.Small => 0.75f, 
			Size.Medium => 1f, 
			Size.Large => 1.5f, 
			Size.Huge => 2f, 
			Size.Gargantuan => 2.5f, 
			Size.Colossal => 3f, 
			_ => 1f, 
		};
	}

	public static void SnapToGrid(this IEnumerable<BaseUnitEntity> units)
	{
		foreach (BaseUnitEntity unit in units)
		{
			unit.MovementAgent.Blocker.Unblock();
		}
		foreach (BaseUnitEntity item in units.OrderByDescending((BaseUnitEntity v) => v.SizeRect.Height * v.SizeRect.Width))
		{
			try
			{
				CustomGridNodeBase customGridNodeBase = FindPositionForUnit(item);
				if (customGridNodeBase != null)
				{
					item.Movable.ForceHasMotion = true;
					item.Position = customGridNodeBase.GetStandPosition(item);
				}
			}
			catch (Exception exception)
			{
				PFLog.Default.ExceptionWithReport(exception, null);
			}
			finally
			{
				item.MovementAgent.UpdateBlocker();
			}
		}
	}

	public static void SnapToGrid(this BaseUnitEntity unit)
	{
		if ((bool)unit.Features.DisableSnapToGrid)
		{
			return;
		}
		UnitMovementAgentBase maybeMovementAgent = unit.MaybeMovementAgent;
		if (maybeMovementAgent == null)
		{
			return;
		}
		try
		{
			maybeMovementAgent.Blocker.Unblock();
			CustomGridNodeBase customGridNodeBase = FindPositionForUnit(unit);
			if (customGridNodeBase != null)
			{
				unit.Movable.ForceHasMotion = true;
				unit.Position = customGridNodeBase.GetStandPosition(unit);
			}
		}
		catch (Exception exception)
		{
			PFLog.Default.ExceptionWithReport(exception, null);
		}
		finally
		{
			maybeMovementAgent.UpdateBlocker();
		}
	}

	public static void SnapToGrid(this MeteorEntity meteor)
	{
		try
		{
			CustomGridNodeBase customGridNodeBase = FindPositionForUnit(meteor);
			if (customGridNodeBase != null)
			{
				meteor.Position = customGridNodeBase.Vector3Position;
				meteor.BlockCurrentNode();
			}
		}
		catch (Exception exception)
		{
			PFLog.Default.ExceptionWithReport(exception, null);
		}
	}

	public static bool CanStandHere(this MechanicEntity unit, GraphNode node, float? orientation = null)
	{
		UnitMovementAgentBase maybeMovementAgent = unit.MaybeMovementAgent;
		if (maybeMovementAgent == null)
		{
			return true;
		}
		Vector3 forward = ((!orientation.HasValue) ? unit.Forward : (Quaternion.AngleAxis(orientation.Value, Vector3.up) * Vector3.forward));
		NodeList nodes = GridAreaHelper.GetNodes(node, unit.SizeRect, forward);
		bool result = true;
		foreach (CustomGridNodeBase item in nodes)
		{
			if (((item == null || !item.Walkable) && !unit.CanEnterUnwalkableNode(item)) || WarhammerBlockManager.Instance.NodeContainsAnyExcept((GraphNode)item, maybeMovementAgent.Blocker) || !IsNodeConnected(item, in nodes, unit))
			{
				result = false;
				break;
			}
		}
		return result;
	}

	public static bool IsNodeConnected(CustomGridNodeBase node, in NodeList nodes, [CanBeNull] MechanicEntity unit = null)
	{
		if (!(node.Graph is CustomGridGraph customGridGraph))
		{
			return true;
		}
		for (int i = node.XCoordinateInGrid - 1; i < node.XCoordinateInGrid + 1; i++)
		{
			for (int j = node.ZCoordinateInGrid - 1; j < node.ZCoordinateInGrid + 1; j++)
			{
				if (i != node.XCoordinateInGrid || j != node.ZCoordinateInGrid)
				{
					CustomGridNodeBase node2 = customGridGraph.GetNode(i, j);
					if (node2 != null && nodes.Contains(node2) && !node.ContainsConnection(node2) && !node.IsConnectionPassableOnDestructibleCover(node2, unit))
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	[CanBeNull]
	public static CustomGridNodeBase FindPositionForUnit(MechanicEntity unit, float? orientation = null)
	{
		CustomGridNodeBase coverNode;
		CustomGridNodeBase customGridNodeBase = (DestructibleCoverPassabilityUtils.TryGetWalkableCoverNodeFor(unit, unit.Position, out coverNode) ? coverNode : ((CustomGridNodeBase)(GraphNode)unit.CurrentNode));
		if (customGridNodeBase == null)
		{
			PFLog.Default.ErrorWithReport($"UnitHelper.FindPositionForUnit: can't find origin node for {unit}");
			return null;
		}
		BlueprintAreaPart currentlyLoadedAreaPart = Game.Instance.CurrentlyLoadedAreaPart;
		Bounds? bounds = ((currentlyLoadedAreaPart == null) ? null : ObjectExtensions.Or(currentlyLoadedAreaPart.Bounds, null)?.MechanicBounds);
		if (customGridNodeBase.ContainsPoint(unit.Position) && unit.CanStandHere(customGridNodeBase, orientation) && (!bounds.HasValue || bounds.Value.ContainsXZ(customGridNodeBase.Vector3Position)))
		{
			return customGridNodeBase;
		}
		using (CloseToFarNodesEnumerator closeToFarNodesEnumerator = new CloseToFarNodesEnumerator(unit.Position))
		{
			while (closeToFarNodesEnumerator.MoveNext())
			{
				CustomGridNodeBase current = closeToFarNodesEnumerator.Current;
				if (current != null && unit.CanStandHere(current, orientation) && (!bounds.HasValue || bounds.Value.ContainsXZ(current.Vector3Position)))
				{
					return current;
				}
			}
		}
		if (!unit.CanStandHere(customGridNodeBase, orientation))
		{
			PFLog.Default.ErrorWithReport($"UnitHelper.FindPositionForUnit: can't find position for {unit}");
		}
		return customGridNodeBase;
	}

	public static UnitMoveToProperParams TryCreateMoveCommandTB(this BaseUnitEntity unit, MoveCommandSettings settings, bool showMovePrediction, Action<MoveCommandStatus> statusCallback = null)
	{
		if (unit is StarshipEntity starship)
		{
			if (UINetUtility.IsControlMainCharacter())
			{
				MoveCommandStatus status;
				UnitMoveToProperParams result = TryCreateMoveCommandTBShip(starship, settings, showMovePrediction, out status);
				statusCallback?.Invoke(status);
				return result;
			}
			statusCallback?.Invoke(MoveCommandStatus.NoForcedPath);
			return null;
		}
		return TryCreateMoveCommandTBUnit(unit, settings, showMovePrediction, statusCallback);
	}

	private static UnitMoveToProperParams TryCreateMoveCommandTBUnit(BaseUnitEntity unit, MoveCommandSettings settings, bool showMovePrediction, Action<MoveCommandStatus> statusCallback)
	{
		if (!unit.CanMove)
		{
			statusCallback?.Invoke(MoveCommandStatus.CannotMove);
			return null;
		}
		Dictionary<GraphNode, WarhammerPathPlayerCell> currentUnitMovableArea = Game.Instance.UnitMovableAreaController.CurrentUnitMovableArea;
		CustomGridNodeBase nearestNodeXZUnwalkable = settings.Destination.GetNearestNodeXZUnwalkable();
		if (nearestNodeXZUnwalkable != null && currentUnitMovableArea != null && currentUnitMovableArea.ContainsKey(nearestNodeXZUnwalkable))
		{
			MoveCommandStatus status;
			UnitMoveToProperParams result = TryCreateMoveCommandFromMovableArea(unit, settings, nearestNodeXZUnwalkable, showMovePrediction, out status);
			Action<MoveCommandStatus> action = statusCallback;
			if (action != null)
			{
				action(status);
				return result;
			}
			return result;
		}
		TurnBasedPathfindingService.Instance.FindPathTB_Delayed(unit.View.MovementAgent, settings.Destination, limitRangeByActionPoints: false, delegate(WarhammerPathPlayer path)
		{
			InvokeBadStatusOnPathCalculated(unit, settings, path, statusCallback);
		});
		return null;
	}

	private static UnitMoveToProperParams TryCreateMoveCommandFromMovableArea(BaseUnitEntity unit, MoveCommandSettings settings, CustomGridNodeBase positionNode, bool showMovePrediction, out MoveCommandStatus status)
	{
		ForcedPath forcedPath;
		using (ProfileScope.New("TryCreateMoveCommandTBUnit.ConstructPathTo"))
		{
			forcedPath = WarhammerPathHelper.ConstructPathTo(positionNode, Game.Instance.UnitMovableAreaController.CurrentUnitMovableArea);
		}
		RuleCalculateMovementCost ruleCalculateMovementCost = Rulebook.Trigger(new RuleCalculateMovementCost(unit, forcedPath));
		int num = ruleCalculateMovementCost?.ResultPointCount ?? 0;
		if (num < forcedPath.path.Count)
		{
			status = MoveCommandStatus.NotEnoughMovementPoints;
			return null;
		}
		num = TrimPathByBlockers(unit, forcedPath, num);
		if (num < 2)
		{
			status = MoveCommandStatus.NotEnoughPathPoints;
			return null;
		}
		IEnumerable<GraphNode> enumerable = forcedPath.path;
		if (num != ruleCalculateMovementCost.ResultPointCount)
		{
			enumerable = enumerable.Take(num);
		}
		ForcedPath forcedPath2 = ForcedPath.Construct(enumerable);
		if (IsSamePath(unit, forcedPath2))
		{
			status = MoveCommandStatus.SamePath;
			return null;
		}
		status = MoveCommandStatus.NewCommandCreated;
		float[] costPerEveryCell = ruleCalculateMovementCost.ResultAPCostPerPoint ?? Array.Empty<float>();
		UnitMoveToProperParams unitMoveToProperParams = CreateMoveCommandUnit(unit, settings, costPerEveryCell, forcedPath2);
		if (showMovePrediction)
		{
			DrawMovePrediction(unit, forcedPath2, costPerEveryCell, unitMoveToProperParams);
		}
		return unitMoveToProperParams;
	}

	private static void InvokeBadStatusOnPathCalculated(BaseUnitEntity unit, MoveCommandSettings settings, WarhammerPathPlayer path, Action<MoveCommandStatus> statusCallback)
	{
		if (path == null)
		{
			statusCallback?.Invoke(MoveCommandStatus.DestinationUnreachable);
			return;
		}
		using (PathDisposable<WarhammerPathPlayer>.Get(path, unit))
		{
			if (!GridAreaHelper.GetNodes(settings.Destination, unit.SizeRect).Contains(path.CalculatedPath[^1].Node))
			{
				statusCallback?.Invoke(MoveCommandStatus.DestinationUnreachable);
			}
			else
			{
				statusCallback?.Invoke(MoveCommandStatus.NotEnoughMovementPoints);
			}
		}
	}

	private static int TrimPathByBlockers(BaseUnitEntity unit, Path path, int pointsToTake)
	{
		while (pointsToTake > 0)
		{
			NodeList nodes = GridAreaHelper.GetNodes(path.path[pointsToTake - 1], unit.SizeRect);
			if (!WarhammerBlockManager.Instance.NodeContainsAnyExcept(in nodes, unit.View.MovementAgent.Blocker))
			{
				break;
			}
			pointsToTake--;
		}
		return pointsToTake;
	}

	private static bool IsSamePath(BaseUnitEntity unit, ForcedPath forcedPath)
	{
		Path path = UnitPathManager.Instance.GetPath(unit);
		if (path != null && path.vectorPath.SequenceEqual(forcedPath.vectorPath))
		{
			forcedPath.Claim(unit);
			forcedPath.Release(unit);
			return true;
		}
		return false;
	}

	public static void DrawMovePrediction([NotNull] BaseUnitEntity unit, [NotNull] Path forcedPath, [CanBeNull] float[] costPerEveryCell, [CanBeNull] UnitCommandParams unitCommandParams = null)
	{
		if (forcedPath.vectorPath != null)
		{
			Game.Instance.GameCommandQueue.DrawMovePrediction(unit, forcedPath, costPerEveryCell, unitCommandParams);
		}
	}

	public static void DrawMovePredictionLocal(BaseUnitEntity unit, Path forcedPath, float[] costPerEveryCell)
	{
		UnitPathManager.Instance.RemovePath(unit);
		UnitPathManager.Instance.AddPath(unit, forcedPath, unit.Blueprint.WarhammerMovementApPerCell, unit.CombatState.ActionPointsBlue, unit.CombatState.LastDiagonalCount % 2 == 1, costPerEveryCell);
		try
		{
			List<Vector3> vectorPath = forcedPath.vectorPath;
			Vector3 vector = vectorPath[vectorPath.Count - 1];
			Vector3 vector2;
			if (forcedPath.vectorPath.Count <= 1 || unit.SizeRect.Height == unit.SizeRect.Width)
			{
				vector2 = Vector3.zero;
			}
			else
			{
				List<Vector3> vectorPath2 = forcedPath.vectorPath;
				vector2 = (vector - vectorPath2[vectorPath2.Count - 2]).normalized;
			}
			Vector3 direction = vector2;
			UnitPredictionManager.Instance.SetMovementHologramPosition(unit, vector, direction);
		}
		catch (Exception ex)
		{
			PFLog.Default.Exception(ex);
		}
	}

	public static void ClearPrediction(BaseUnitEntity unit = null)
	{
		UnitPredictionManager.Instance.ClearAll();
		if (unit != null)
		{
			UnitPathManager.Instance.RemovePath(unit);
		}
		else
		{
			UnitPathManager.Instance.RemoveAllPaths();
		}
	}

	private static UnitMoveToProperParams CreateMoveCommandUnit(AbstractUnitEntity unit, MoveCommandSettings settings, float[] costPerEveryCell, ForcedPath forcedPath)
	{
		UnitMoveToProperParams unitMoveToProperParams = new UnitMoveToProperParams(forcedPath, unit.Blueprint.WarhammerMovementApPerCell, costPerEveryCell)
		{
			IsSynchronized = true,
			DisableApproachRadius = settings.DisableApproachRadius
		};
		if (BuildModeUtility.IsDevelopment)
		{
			if (CheatsAnimation.SpeedForce > 0f)
			{
				unitMoveToProperParams.OverrideSpeed = CheatsAnimation.SpeedForce;
			}
			if (unit.IsInPlayerParty && unit.IsInCombat)
			{
				unitMoveToProperParams.MovementType = WalkSpeedTypeByDistanceTB((settings.Destination - unit.Position).magnitude);
			}
			else
			{
				unitMoveToProperParams.MovementType = (WalkSpeedType)CheatsAnimation.MoveType;
			}
		}
		else if (unit.IsInPlayerParty && unit.IsInCombat)
		{
			unitMoveToProperParams.MovementType = WalkSpeedTypeByDistanceTB((settings.Destination - unit.Position).magnitude);
		}
		return unitMoveToProperParams;
	}

	private static UnitMoveToProperParams TryCreateMoveCommandTBShip(StarshipEntity starship, MoveCommandSettings settings, bool showMovePrediction, out MoveCommandStatus status)
	{
		ShipPath reachableTiles = starship.Navigation.ReachableTiles;
		if (reachableTiles == null)
		{
			status = MoveCommandStatus.NoReachableTile;
			return null;
		}
		using PathDisposable<ForcedPath> pathDisposable = PathDisposable<ForcedPath>.Get(starship.Navigation.FindPath(settings.Destination), starship);
		ForcedPath path = pathDisposable.Path;
		if (path == null)
		{
			status = MoveCommandStatus.NoForcedPath;
			return null;
		}
		if (!reachableTiles.Result.TryGetValue(path.path.Last(), out var value))
		{
			status = MoveCommandStatus.NoStartingCell;
			return null;
		}
		int diagonalsCount = value.DiagonalsCount;
		int straightDistance = value.StraightDistance;
		int length = value.Length;
		Path path2 = UnitPathManager.Instance.GetPath(starship);
		if (path2 != null && path2.vectorPath.SequenceEqual(path.vectorPath))
		{
			status = MoveCommandStatus.SamePath;
			return null;
		}
		status = MoveCommandStatus.NewCommandCreated;
		UnitMoveToProperParams unitMoveToProperParams = CreateMoveCommandShip(settings, straightDistance, diagonalsCount, length, path);
		if (showMovePrediction)
		{
			DrawMovePrediction(starship, path, null, unitMoveToProperParams);
		}
		return unitMoveToProperParams;
	}

	private static UnitMoveToProperParams CreateMoveCommandShip(MoveCommandSettings settings, int straightDistance, int diagonalsCount, int length, ForcedPath forcedPath)
	{
		UnitMoveToProperParams unitMoveToProperParams = new UnitMoveToProperParams(forcedPath, straightDistance, diagonalsCount, length)
		{
			IsSynchronized = true
		};
		if (BuildModeUtility.IsDevelopment)
		{
			if (CheatsAnimation.SpeedForce > 0f)
			{
				unitMoveToProperParams.OverrideSpeed = CheatsAnimation.SpeedForce;
			}
			unitMoveToProperParams.MovementType = (WalkSpeedType)CheatsAnimation.MoveType;
		}
		return unitMoveToProperParams;
	}

	public static UnitMoveToParams CreateMoveCommandParamsRT(BaseUnitEntity unit, MoveCommandSettings settings, ForcedPath path)
	{
		UnitMoveToParams unitMoveToParams = new UnitMoveToParams(path, settings.Destination, settings.DisableApproachRadius ? 0f : 0.3f, settings.LeaveFollowers)
		{
			IsSynchronized = true
		};
		if (BuildModeUtility.IsDevelopment)
		{
			if (CheatsAnimation.SpeedForce > 0f)
			{
				unitMoveToParams.OverrideSpeed = CheatsAnimation.SpeedForce;
			}
			if (unit.IsInPlayerParty && !unit.IsInCombat)
			{
				unitMoveToParams.MovementType = WalkSpeedTypeByDistanceRT((settings.Destination - unit.Position).magnitude);
			}
			else
			{
				unitMoveToParams.MovementType = (WalkSpeedType)CheatsAnimation.MoveType;
			}
		}
		else if (unit.IsInPlayerParty && !unit.IsInCombat)
		{
			unitMoveToParams.MovementType = WalkSpeedTypeByDistanceRT((settings.Destination - unit.Position).magnitude);
		}
		return unitMoveToParams;
	}

	public static UnitFollowParams CreateUnitFollowCommandParamsRT(BaseUnitEntity unit, MoveCommandSettings settings)
	{
		bool isSynchronized = !ContextData<GameCommandContext>.Current && !ContextData<UnitCommandContext>.Current;
		return new UnitFollowParams(settings.FollowedUnit, settings.Destination)
		{
			IsSynchronized = isSynchronized,
			IsGamepadMovement = settings.IsControllerGamepad
		};
	}

	private static WalkSpeedType WalkSpeedTypeByDistanceTB(float distance)
	{
		if (distance >= (float)BlueprintRoot.Instance.MinSprintDistanceInCombatCells * GraphParamsMechanicsCache.GridCellSize)
		{
			return WalkSpeedType.Sprint;
		}
		if (!(distance <= (float)BlueprintRoot.Instance.MaxWalkDistanceInCombatCells * GraphParamsMechanicsCache.GridCellSize + 0.05f))
		{
			return WalkSpeedType.Run;
		}
		return WalkSpeedType.Walk;
	}

	private static WalkSpeedType WalkSpeedTypeByDistanceRT(float distance)
	{
		if (distance > (float)BlueprintRoot.Instance.MinSprintDistance)
		{
			return WalkSpeedType.Sprint;
		}
		if (!(distance < (float)BlueprintRoot.Instance.MaxWalkDistance))
		{
			return WalkSpeedType.Run;
		}
		return WalkSpeedType.Walk;
	}

	public static BaseUnitEntity ReplaceUnit([NotNull] BaseUnitEntity original, in UnitReplacementSettings settings)
	{
		using (ContextData<SuppressedUnitReplacement>.RequestIf(settings.SuppressCombatTriggers))
		{
			string uniqueId = Uuid.Instance.CreateString();
			UnitEntity target = Entity.Initialize(new UnitEntity(uniqueId, original.IsInGame, settings.TargetUnit));
			target.Position = original.Position;
			target.SetOrientation(original.Orientation);
			target.AttachView(target.CreateView());
			target.View.transform.position = original.View.transform.position;
			target.View.transform.rotation = original.View.transform.rotation;
			bool isInCombat = original.IsInCombat;
			original.GetOrCreate<PartReplaceUnitTransition>().Setup(original, target, settings.SuppressCombatTriggers, isInCombat);
			target.GetOrCreate<PartReplaceUnitTransition>().Setup(original, target, settings.SuppressCombatTriggers, isInCombat);
			Game.Instance.EntitySpawner.SpawnEntity(target, original.HoldingState);
			original.MovementAgent.Blocker.Unblock();
			if (original.SpawnFromPsychicPhenomena)
			{
				target.MarkSpawnFromPsychicPhenomena();
			}
			if (isInCombat)
			{
				target.CombatState.JoinCombat();
				if (!settings.RerollInitiative)
				{
					target.Initiative.CopyFrom(original.Initiative);
				}
			}
			if (!settings.DoNotShareSummonPools)
			{
				Game.Instance.SummonPools.GetPoolsForUnit(original).ForEach(delegate(BlueprintSummonPool i)
				{
					Game.Instance.SummonPools.Register(i, target);
				});
			}
			if (!settings.DoNotShareFaction)
			{
				target.Faction.Set(original.Faction.Blueprint);
			}
			if (!settings.DoNotShareCombatGroup)
			{
				target.CombatGroup.Id = settings.CombatGroupId ?? original.CombatGroup.Id;
			}
			original.GetMultiInitiative()?.DisposePlaceholders();
			switch (settings.Policy)
			{
			case UnitReplacementPolicy.KillBrutally:
				GameHelper.KillUnit(original, original, 1, UnitDismemberType.InPower);
				StartVisualTransition(settings.VisualSettings, original, target);
				break;
			case UnitReplacementPolicy.Replace:
				StartVisualTransition(settings.VisualSettings, original, target);
				original.DetachView();
				Game.Instance.EntityDestroyer.Destroy(original);
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			if (settings.SnapToNearestLegalCell)
			{
				MoveToNearestLegalCell(target);
			}
			target.MovementAgent.Blocker.BlockAtCurrentPosition();
			try
			{
				target.GetOptional<UnitPartRestrictedToArea>()?.ReturnToZoneIfOutside();
			}
			catch (Exception exception)
			{
				PFLog.Default.ExceptionWithReport(exception, null);
			}
			return target;
		}
	}

	private static void MoveToNearestLegalCell([NotNull] BaseUnitEntity target)
	{
		target.MovementAgent.Blocker.Unblock();
		try
		{
			CustomGridNodeBase customGridNodeBase = FindPositionForUnit(target);
			if (customGridNodeBase != null && customGridNodeBase != target.CurrentNode.node)
			{
				target.Movable.ForceHasMotion = true;
				target.Position = customGridNodeBase.GetStandPosition(target);
			}
		}
		catch (Exception exception)
		{
			PFLog.Default.ExceptionWithReport(exception, null);
		}
	}

	private static void StartVisualTransition([CanBeNull] Polymorph.VisualTransitionSettings visualSettings, BaseUnitEntity original, BaseUnitEntity target)
	{
		IEnumerator routine = Polymorph.Transition(visualSettings, original.View, target.View);
		MonoSingleton<CoroutineRunner>.Instance.StartCoroutine(routine);
	}

	[Cheat(Name = "respec", Description = "Respec selected unit", ExecutionPolicy = ExecutionPolicy.PlayMode, Category = "Progression")]
	[UsedImplicitly]
	public static void CheatRespecUnit()
	{
		RespecCompanion respecCompanion = new RespecCompanion();
		respecCompanion.ForFree = true;
		respecCompanion.Run();
	}
}
