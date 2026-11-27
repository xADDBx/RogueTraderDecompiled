using System;
using System.Collections.Generic;
using System.Linq;
using Code.Visual.Animation;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.QA;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.Attributes;
using Kingmaker.View;
using Kingmaker.View.Animation;
using Owlcat.QA.Validation;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.AreaLogic.Cutscenes.Commands;

[Serializable]
[TypeId("a4e707da5c330fe46b75d6d911120405")]
[KDB("Группа юнитов атакует список целей. Цели раздаются атакующим по кругу: каждый добивает свою очередь по одной, при нехватке целей лишние атакующие простаивают, при избытке — каждый добивает несколько по очереди. Атакуют только живые юниты, способные держать оружие; цель погибшего по ходу атакующего передаётся живому.")]
public class CommandGroupAttack : CommandBase
{
	public enum AttackKind
	{
		CurrentWeapon,
		Ranged,
		Melee
	}

	private class AttackerState
	{
		public AbstractUnitEntity Unit;

		public readonly List<MechanicEntity> Targets = new List<MechanicEntity>();

		public int TargetIndex;

		public bool IsCounter;

		public AttackKind WeaponKind;

		public AbilityData Ability;

		public BlueprintAbility AbilityBlueprint;

		public ItemEntityWeapon Weapon;

		public IAbilityCustomAnimation CustomAnimation;

		public bool CutsceneWeaponSet;

		[CanBeNull]
		public UnitCommandHandle MoveCmdHandle;

		[CanBeNull]
		public UnitCommandHandle AttackCmdHandle;

		public Path Path;

		public bool Interrupted;

		[CanBeNull]
		public MechanicEntity CurrentTarget
		{
			get
			{
				if (TargetIndex < 0 || TargetIndex >= Targets.Count)
				{
					return null;
				}
				return Targets[TargetIndex];
			}
		}
	}

	private class Data
	{
		public readonly List<AttackerState> Attackers = new List<AttackerState>();

		public float TimeoutSeconds = 20f;

		public bool TakingTooLong;

		public bool Interrupted;

		public bool IsTryingToSkip;
	}

	[KDB("Команда не завершается сама и повторяет атаки по кругу, пока катсцену не пропустят или не прервут. Несовместимо с Kill Target.")]
	[HideIf("KillTarget")]
	public bool Continuous;

	[Tooltip("Finish command immediately after attack ability is executed, without waiting for attacker animation to finish.")]
	[HideIf("Continuous")]
	public bool FinishOnAttackExecuted;

	[Tooltip("Leading attackers. Ignored when Active Party is on.")]
	[KDB("Кто атакует. Не учитывается, если включён Active Party.")]
	[SerializeReference]
	[HideIf("ActiveParty")]
	public AbstractUnitEvaluator[] UnitGroup;

	[Tooltip("Use the whole current party (player + companions) as attackers instead of the Unit Group list.")]
	[KDB("Атакуют все юниты текущей партии (игрок и компаньоны) вместо списка Unit Group. Скрытые, мёртвые и отсутствующие в игре не берутся.")]
	public bool ActiveParty;

	[Tooltip("Which weapon the Unit Group attacks with. Current Weapon = active slot. Ranged/Melee = look for that weapon type; a unit lacking it skips, but if nobody in the group has it everyone uses their current weapon.")]
	[KDB("Чем бьёт Unit Group. Current Weapon — оружие активной выкладки. Ranged/Melee — ищет оружие этого типа: сперва в активной выкладке, затем в запасной; у кого его нет нигде — тот не атакует; если нужного типа нет ни у кого в группе — все бьют текущим оружием.")]
	public AttackKind Kind;

	public WalkSpeedType Animation = WalkSpeedType.Walk;

	public bool OverrideSpeed;

	[ShowIf("OverrideSpeed")]
	public float Speed = 5f;

	[Tooltip("Targets to attack. Distributed round-robin across the attackers.")]
	[KDB("Цели. Раздаются атакующим по кругу. Если Continuous выключен, уже мёртвые цели пропускаются.")]
	[SerializeReference]
	[ValidateNotEmpty]
	[ValidateNoNullEntries]
	public MechanicEntityEvaluator[] Targets;

	public AttackHitPolicyType HitPolicy = AttackHitPolicyType.AutoHit;

	[KDB("FxOnly — только визуал, без урона. Чтобы цель погибла, включи Kill Target.")]
	public DamagePolicyType DamagePolicy = DamagePolicyType.FxOnly;

	[Tooltip("Scripted kill of the target. Incompatible with Continuous.")]
	[KDB("Скриптово убивает цель. Несовместимо с Continuous.")]
	[HideIf("Continuous")]
	public bool KillTarget;

	public bool NeedLoS;

	public bool EnableLog;

	public bool MuteAttacker;

	[Tooltip("Targets strike back at the Unit Group (round-robin, with their current weapon).")]
	[KDB("Цели бьют в ответ по Unit Group (по кругу, своим текущим оружием, без убийства).")]
	public bool TargetsCounterattack;

	[Tooltip("Counterattacks deal real damage to the Unit Group (otherwise FX only).")]
	[KDB("Ответные атаки наносят реальный урон Unit Group. Выключено — только визуал.")]
	[ShowIf("TargetsCounterattack")]
	public bool CounterattackDealsDamage;

	public BlueprintAbilityFXSettings.Reference SpellWeaponFXSettings => BlueprintWarhammerRoot.Instance.CutsceneRoot.SpellWeaponFXSettings;

	public override bool IsContinuous => Continuous;

	public override void OnEnable()
	{
		base.OnEnable();
		if (Continuous && KillTarget)
		{
			KillTarget = false;
		}
	}

	public override IEnumerable<AbstractUnitEntity> GetControlledUnits()
	{
		List<AbstractUnitEntity> list = new List<AbstractUnitEntity>();
		HashSet<AbstractUnitEntity> hashSet = new HashSet<AbstractUnitEntity>();
		foreach (AbstractUnitEntity item2 in CollectAttackers())
		{
			if (hashSet.Add(item2))
			{
				list.Add(item2);
			}
		}
		if (TargetsCounterattack)
		{
			foreach (MechanicEntity item3 in ResolveTargets())
			{
				if (item3 is AbstractUnitEntity item && hashSet.Add(item))
				{
					list.Add(item);
				}
			}
		}
		return list;
	}

	protected override void OnRun(CutscenePlayerData player, bool skipping)
	{
		Data commandData = player.GetCommandData<Data>(this);
		List<AbstractUnitEntity> list = CollectAttackers();
		if (list.Count == 0)
		{
			PFLog.Default.ErrorWithReport($"{this}: no attackers resolved (Unit Group is empty and Active Party produced nobody)");
			return;
		}
		List<MechanicEntity> list2 = ResolveTargets();
		if (list2.Count == 0)
		{
			PFLog.Default.ErrorWithReport($"{this}: no valid targets resolved");
			return;
		}
		BuildSide(commandData, list, list2, skipping, isCounter: false);
		if (TargetsCounterattack)
		{
			List<AbstractUnitEntity> list3 = CollectCounterAttackers(list2);
			if (list3.Count > 0)
			{
				List<MechanicEntity> targets = list.ConvertAll((Converter<AbstractUnitEntity, MechanicEntity>)((AbstractUnitEntity u) => u));
				BuildSide(commandData, list3, targets, skipping: false, isCounter: true);
			}
		}
		int num = 1;
		foreach (AttackerState attacker in commandData.Attackers)
		{
			num = Mathf.Max(num, attacker.Targets.Count);
		}
		commandData.TimeoutSeconds = 20 * num;
	}

	private void BuildSide(Data data, IReadOnlyList<AbstractUnitEntity> attackerUnits, IReadOnlyList<MechanicEntity> targets, bool skipping, bool isCounter)
	{
		if (attackerUnits.Count == 0 || targets.Count == 0)
		{
			return;
		}
		List<AbstractUnitEntity> list = new List<AbstractUnitEntity>();
		foreach (AbstractUnitEntity attackerUnit in attackerUnits)
		{
			if (CanAttack(attackerUnit))
			{
				list.Add(attackerUnit);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		AttackKind weaponKind;
		List<AbstractUnitEntity> list2;
		if (isCounter || Kind == AttackKind.CurrentWeapon)
		{
			weaponKind = AttackKind.CurrentWeapon;
			list2 = list;
		}
		else
		{
			bool ranged = Kind == AttackKind.Ranged;
			List<AbstractUnitEntity> list3 = list.Where((AbstractUnitEntity unit) => HasWeaponOfKind(unit, ranged)).ToList();
			if (list3.Count == 0)
			{
				weaponKind = AttackKind.CurrentWeapon;
				list2 = list;
			}
			else
			{
				weaponKind = Kind;
				list2 = list3;
			}
		}
		List<AttackerState> list4 = new List<AttackerState>(list2.Count);
		foreach (AbstractUnitEntity item2 in list2)
		{
			AttackerState item = new AttackerState
			{
				Unit = item2,
				IsCounter = isCounter,
				WeaponKind = weaponKind
			};
			list4.Add(item);
			data.Attackers.Add(item);
		}
		for (int i = 0; i < targets.Count; i++)
		{
			PickAttackerFor(list4, i, targets[i])?.Targets.Add(targets[i]);
		}
		List<AttackerState> list5 = new List<AttackerState>();
		List<AttackerState> list6 = null;
		foreach (AttackerState item3 in list4)
		{
			if (item3.Targets.Count != 0)
			{
				if (ResolveWeapon(item3))
				{
					list5.Add(item3);
				}
				else
				{
					(list6 ?? (list6 = new List<AttackerState>())).Add(item3);
				}
			}
		}
		if (list6 != null)
		{
			foreach (AttackerState item4 in list6)
			{
				ReassignTargets(item4, list5);
				item4.Targets.Clear();
			}
		}
		foreach (AttackerState item5 in list5)
		{
			if (Continuous && item5.Unit.View is UnitEntityView unitEntityView)
			{
				unitEntityView.HandsEquipment.SetCombatVisualState(inCombat: true);
			}
			if (!isCounter && !Continuous && skipping && KillTarget)
			{
				foreach (MechanicEntity target in item5.Targets)
				{
					PartLifeState lifeStateOptional = target.GetLifeStateOptional();
					if (lifeStateOptional != null)
					{
						lifeStateOptional.MarkedForDeath = true;
					}
				}
			}
			StartTowardCurrent(item5);
			if (!isCounter && MuteAttacker && item5.Unit.View != null)
			{
				AkSoundEngine.SetRTPCValue("MuteEntity", 0f, item5.Unit.View.gameObject);
			}
		}
	}

	private static void ReassignTargets(AttackerState fromState, List<AttackerState> armed)
	{
		foreach (MechanicEntity target in fromState.Targets)
		{
			AttackerState attackerState = null;
			foreach (AttackerState item in armed)
			{
				if (item.Unit != target && (attackerState == null || item.Targets.Count < attackerState.Targets.Count))
				{
					attackerState = item;
				}
			}
			attackerState?.Targets.Add(target);
		}
	}

	private static AttackerState PickAttackerFor(List<AttackerState> states, int index, MechanicEntity target)
	{
		int count = states.Count;
		for (int i = 0; i < count; i++)
		{
			AttackerState attackerState = states[(index + i) % count];
			if (attackerState.Unit != target)
			{
				return attackerState;
			}
		}
		return null;
	}

	private void RedistributeTargets(AttackerState fromState, Data data)
	{
		for (int i = fromState.TargetIndex; i < fromState.Targets.Count; i++)
		{
			MechanicEntity mechanicEntity = fromState.Targets[i];
			AttackerState attackerState = null;
			foreach (AttackerState attacker in data.Attackers)
			{
				if (attacker != fromState && attacker.IsCounter == fromState.IsCounter && !(attacker.Ability == null) && attacker.Unit != null && !attacker.Unit.IsDisposed && !attacker.Unit.IsDeadOrUnconscious && attacker.Unit != mechanicEntity && (attackerState == null || Remaining(attacker) < Remaining(attackerState)))
				{
					attackerState = attacker;
				}
			}
			if (attackerState != null)
			{
				bool num = attackerState.Path == null && attackerState.MoveCmdHandle == null && attackerState.TargetIndex >= attackerState.Targets.Count;
				attackerState.Targets.Add(mechanicEntity);
				if (num)
				{
					StartTowardCurrent(attackerState);
				}
			}
		}
	}

	private static int Remaining(AttackerState state)
	{
		return state.Targets.Count - state.TargetIndex;
	}

	private static bool CanAttack(AbstractUnitEntity unit)
	{
		if (unit != null && !unit.IsDisposed && !unit.IsDeadOrUnconscious)
		{
			return unit.GetBodyOptional() != null;
		}
		return false;
	}

	private static bool HasWeaponOfKind(AbstractUnitEntity unit, bool ranged)
	{
		return FindWeaponOfKind(unit, ranged, activeSet: true, notActiveSets: true) != null;
	}

	private List<AbstractUnitEntity> CollectAttackers()
	{
		List<AbstractUnitEntity> list = new List<AbstractUnitEntity>();
		HashSet<AbstractUnitEntity> hashSet = new HashSet<AbstractUnitEntity>();
		if (ActiveParty)
		{
			foreach (BaseUnitEntity characters in Game.Instance.Player.GetCharactersList(Player.CharactersList.PartyCharacters))
			{
				if (characters != null && characters.IsInGame && !characters.IsDeadOrUnconscious && !characters.HasMechanicFeature(MechanicsFeatureType.Hidden) && hashSet.Add(characters))
				{
					list.Add(characters);
				}
			}
		}
		else if (UnitGroup != null)
		{
			AbstractUnitEvaluator[] unitGroup = UnitGroup;
			foreach (AbstractUnitEvaluator abstractUnitEvaluator in unitGroup)
			{
				if ((bool)abstractUnitEvaluator && abstractUnitEvaluator.TryGetValue(out var value) && value != null && value.IsInGame && !value.IsDeadOrUnconscious && !value.HasMechanicFeature(MechanicsFeatureType.Hidden) && hashSet.Add(value))
				{
					list.Add(value);
				}
			}
		}
		return list;
	}

	private List<MechanicEntity> ResolveTargets()
	{
		List<MechanicEntity> list = new List<MechanicEntity>();
		if (Targets == null)
		{
			return list;
		}
		MechanicEntityEvaluator[] targets = Targets;
		foreach (MechanicEntityEvaluator mechanicEntityEvaluator in targets)
		{
			if ((bool)mechanicEntityEvaluator && mechanicEntityEvaluator.TryGetValue(out var value) && value != null && (Continuous || !(value is AbstractUnitEntity { IsDeadOrUnconscious: not false })))
			{
				list.Add(value);
			}
		}
		return list;
	}

	private List<AbstractUnitEntity> CollectCounterAttackers(List<MechanicEntity> targets)
	{
		List<AbstractUnitEntity> list = new List<AbstractUnitEntity>();
		HashSet<AbstractUnitEntity> hashSet = new HashSet<AbstractUnitEntity>();
		foreach (MechanicEntity target in targets)
		{
			if (target is AbstractUnitEntity { IsDeadOrUnconscious: false } abstractUnitEntity && hashSet.Add(abstractUnitEntity))
			{
				list.Add(abstractUnitEntity);
			}
		}
		return list;
	}

	private bool ResolveWeapon(AttackerState state)
	{
		AbstractUnitEntity unit = state.Unit;
		BlueprintItemWeapon blueprintItemWeapon = ResolveWeaponBlueprint(unit, state.WeaponKind);
		if (blueprintItemWeapon == null)
		{
			blueprintItemWeapon = ((state.WeaponKind == AttackKind.Melee) ? BlueprintWarhammerRoot.Instance.CutsceneRoot.DefaultWeaponMelee : BlueprintWarhammerRoot.Instance.CutsceneRoot.DefaultWeaponRanged);
		}
		if (blueprintItemWeapon == null)
		{
			PFLog.Default.ErrorWithReport($"{this}: can't find suitable weapon for attacker {unit}, skipping it");
			return false;
		}
		BlueprintAbility abilityBlueprint = GetAbilityBlueprint(blueprintItemWeapon);
		bool cutsceneWeaponSet = false;
		ItemEntityWeapon weapon = GetWeapon(unit, blueprintItemWeapon, ref cutsceneWeaponSet);
		if (weapon == null)
		{
			PFLog.Default.ErrorWithReport($"{this}: attacker {unit} has no body to hold a weapon, skipping it");
			return false;
		}
		state.AbilityBlueprint = abilityBlueprint;
		state.Weapon = weapon;
		state.CutsceneWeaponSet = cutsceneWeaponSet;
		state.CustomAnimation = blueprintItemWeapon.WeaponAbilities.FirstOrDefault()?.Ability?.GetComponent<IAbilityCustomAnimation>();
		state.Ability = new AbilityData(abilityBlueprint, unit)
		{
			OverrideWeapon = weapon,
			FXSettingsOverride = (CanOverrideBecauseOfStaffWeapon(weapon.Blueprint) ? SpellWeaponFXSettings.Get() : FindSuitableFXSettings(weapon, weapon.Blueprint.IsMelee))
		};
		return true;
	}

	private static BlueprintItemWeapon ResolveWeaponBlueprint(AbstractUnitEntity unit, AttackKind kind)
	{
		return kind switch
		{
			AttackKind.Ranged => FindWeaponOfKind(unit, ranged: true, activeSet: true, notActiveSets: true), 
			AttackKind.Melee => FindWeaponOfKind(unit, ranged: false, activeSet: true, notActiveSets: true), 
			_ => GetActiveWeaponBlueprint(unit), 
		};
	}

	[CanBeNull]
	private static BlueprintItemWeapon GetActiveWeaponBlueprint(AbstractUnitEntity unit)
	{
		PartUnitBody bodyOptional = unit.GetBodyOptional();
		if (bodyOptional == null)
		{
			return null;
		}
		HandsEquipmentSet currentHandsEquipmentSet = bodyOptional.CurrentHandsEquipmentSet;
		object obj = currentHandsEquipmentSet.PrimaryHand.MaybeWeapon?.Blueprint;
		if (obj == null)
		{
			ItemEntityWeapon maybeWeapon = currentHandsEquipmentSet.SecondaryHand.MaybeWeapon;
			if (maybeWeapon == null)
			{
				return null;
			}
			obj = maybeWeapon.Blueprint;
		}
		return (BlueprintItemWeapon)obj;
	}

	private void StartTowardCurrent(AttackerState state)
	{
		MechanicEntity target = state.CurrentTarget;
		if (target == null)
		{
			return;
		}
		state.AttackCmdHandle = null;
		if (CalculateNeedForApproach(state.Unit.DistanceToInCells(target), state.Weapon, state.AbilityBlueprint))
		{
			float distance = state.Weapon.AttackRange;
			state.Path = RealTimePathfindingService.Instance.FindPathRT_Delayed(state.Unit.MovementAgent, target.Position, distance, 1, delegate(ForcedPath path)
			{
				state.Path = null;
				if (!state.Interrupted)
				{
					if (path.error)
					{
						PFLog.Cutscene.Warning($"{this}: attack did not play as configured — failed to build an approach path for attacker " + $"'{state.Unit}' to target '{target}' ({path.errorLog}). Attacking from the current position " + "without the move-up, so it may look wrong.");
						IssueAttackOnCurrent(state);
					}
					else
					{
						UnitMoveToParams cmdParams = new UnitMoveToParams(path, target.Position, distance)
						{
							OverrideSpeed = (OverrideSpeed ? new float?(Speed) : null),
							MovementType = ((Animation == WalkSpeedType.Sprint) ? WalkSpeedType.Walk : Animation)
						};
						state.MoveCmdHandle = state.Unit.Commands.Run(cmdParams);
					}
				}
			});
		}
		else
		{
			IssueAttackOnCurrent(state);
		}
	}

	private void IssueAttackOnCurrent(AttackerState state)
	{
		MechanicEntity currentTarget = state.CurrentTarget;
		if (currentTarget != null)
		{
			UnitUseAbilityParams cmdParams = CreateAttackCommandParams(state, currentTarget);
			state.AttackCmdHandle = state.Unit.Commands.Run(cmdParams);
		}
	}

	protected override void OnSetTime(double time, CutscenePlayerData player)
	{
		Data commandData = player.GetCommandData<Data>(this);
		if (time > (double)commandData.TimeoutSeconds && !Continuous)
		{
			commandData.TakingTooLong = true;
			return;
		}
		foreach (AttackerState attacker in commandData.Attackers)
		{
			TickAttacker(attacker, commandData);
		}
	}

	private void TickAttacker(AttackerState state, Data data)
	{
		if (state.Unit == null || state.Unit.IsDisposed || state.Unit.IsDeadOrUnconscious)
		{
			state.Path = null;
			state.MoveCmdHandle = null;
			if (!state.IsCounter)
			{
				RedistributeTargets(state, data);
			}
			state.TargetIndex = state.Targets.Count;
		}
		else
		{
			if (state.Path != null)
			{
				return;
			}
			if (state.MoveCmdHandle != null)
			{
				if (state.MoveCmdHandle.IsFinished)
				{
					state.MoveCmdHandle = null;
					IssueAttackOnCurrent(state);
				}
			}
			else if (state.TargetIndex >= state.Targets.Count)
			{
				if (Continuous && state.Targets.Count > 0)
				{
					state.TargetIndex = 0;
					StartTowardCurrent(state);
				}
			}
			else if (state.AttackCmdHandle != null && IsCurrentAttackFinished(state, data))
			{
				state.TargetIndex++;
				if (state.TargetIndex < state.Targets.Count)
				{
					StartTowardCurrent(state);
				}
				else if (Continuous && state.Targets.Count > 0)
				{
					state.TargetIndex = 0;
					StartTowardCurrent(state);
				}
			}
		}
	}

	private bool IsCurrentAttackFinished(AttackerState state, Data data)
	{
		UnitUseAbility unitUseAbility = (UnitUseAbility)(state.AttackCmdHandle?.Cmd);
		if (unitUseAbility == null)
		{
			return true;
		}
		if (unitUseAbility.IsFinished)
		{
			return true;
		}
		if (state.Unit.IsDeadOrUnconscious)
		{
			return true;
		}
		if (unitUseAbility.IsActed && unitUseAbility.ExecutionProcess.IsEnded)
		{
			if (!data.Interrupted)
			{
				return FinishOnAttackExecuted;
			}
			return true;
		}
		return false;
	}

	public override bool IsFinished(CutscenePlayerData player)
	{
		bool flag = !player.Cutscene.NonSkippable;
		Data commandData = player.GetCommandData<Data>(this);
		if (Continuous && (!flag || !commandData.Interrupted))
		{
			return false;
		}
		if (commandData.TakingTooLong)
		{
			return true;
		}
		foreach (AttackerState attacker in commandData.Attackers)
		{
			if (attacker.Path != null)
			{
				return false;
			}
			if (attacker.MoveCmdHandle != null)
			{
				return false;
			}
			if (attacker.TargetIndex < attacker.Targets.Count - 1)
			{
				return false;
			}
			if (attacker.TargetIndex < attacker.Targets.Count && !IsCurrentAttackFinished(attacker, commandData))
			{
				return false;
			}
		}
		return true;
	}

	public override bool TryPrepareForStop(CutscenePlayerData player)
	{
		bool flag = !player.Cutscene.NonSkippable;
		if (!(player.GetCommandData<Data>(this).Interrupted && Continuous && flag))
		{
			return base.TryPrepareForStop(player);
		}
		return true;
	}

	public override bool TrySkip(CutscenePlayerData player)
	{
		bool flag = !player.Cutscene.NonSkippable;
		Data commandData = player.GetCommandData<Data>(this);
		commandData.IsTryingToSkip = !Continuous || (Continuous && flag);
		return commandData.IsTryingToSkip;
	}

	public override void Interrupt(CutscenePlayerData player)
	{
		base.Interrupt(player);
		Data commandData = player.GetCommandData<Data>(this);
		commandData.Interrupted = true;
		foreach (AttackerState attacker in commandData.Attackers)
		{
			attacker.Interrupted = true;
		}
		if (!commandData.IsTryingToSkip)
		{
			return;
		}
		commandData.TakingTooLong = true;
		foreach (AttackerState attacker2 in commandData.Attackers)
		{
			UnitCommandHandle moveCmdHandle = attacker2.MoveCmdHandle;
			if (moveCmdHandle == null || moveCmdHandle.IsFinished || moveCmdHandle.Cmd == null)
			{
				continue;
			}
			AbstractUnitEntity unit = attacker2.Unit;
			if (unit != null && !unit.IsDisposed)
			{
				unit.View.MovementAgent.Stop();
				unit.View.MovementAgent.Blocker.BlockAtCurrentPosition();
				Vector3 vector = attacker2.MoveCmdHandle.Cmd.ForcedPath.vectorPath.Last();
				MechanicEntity currentTarget = attacker2.CurrentTarget;
				float? orientation = null;
				if (currentTarget != null)
				{
					Vector3 vector2 = currentTarget.Position - vector;
					Vector3 normalized = new Vector3(vector2.x, 0f, vector2.z).normalized;
					orientation = ((normalized.magnitude > 0.5f) ? new float?(Quaternion.FromToRotation(Vector3.forward, normalized).eulerAngles.y) : null);
				}
				unit.Translocate(vector, orientation);
			}
		}
		if (Continuous || !KillTarget)
		{
			return;
		}
		foreach (AttackerState attacker3 in commandData.Attackers)
		{
			if (attacker3.IsCounter)
			{
				continue;
			}
			for (int i = attacker3.TargetIndex; i < attacker3.Targets.Count; i++)
			{
				PartLifeState lifeStateOptional = attacker3.Targets[i].GetLifeStateOptional();
				if (lifeStateOptional != null)
				{
					lifeStateOptional.MarkedForDeath = true;
				}
			}
		}
	}

	protected override void OnStop(CutscenePlayerData player)
	{
		Data commandData = player.GetCommandData<Data>(this);
		foreach (AttackerState attacker in commandData.Attackers)
		{
			attacker.Interrupted = true;
			attacker.MoveCmdHandle?.Interrupt();
			if (commandData.Interrupted || player.IsStoppingInProgress)
			{
				attacker.AttackCmdHandle?.Interrupt();
			}
			if (attacker.Unit != null && !attacker.Unit.IsDisposed)
			{
				if (attacker.CutsceneWeaponSet)
				{
					attacker.Unit.GetBodyOptional()?.SetCutsceneHandsEquipment(null);
				}
				if (Continuous && attacker.Unit.View is UnitEntityView unitEntityView)
				{
					unitEntityView.HandsEquipment.SetCombatVisualState(inCombat: false);
				}
				if (!attacker.IsCounter && MuteAttacker && attacker.Unit.View != null)
				{
					AkSoundEngine.SetRTPCValue("MuteEntity", 1f, attacker.Unit.View.gameObject);
				}
			}
		}
		player.ClearCommandData(this);
		base.OnStop(player);
	}

	public override string GetCaption()
	{
		string obj = (ActiveParty ? "party" : ((UnitGroup != null) ? (UnitGroup.Length + " unit(s)") : "???"));
		MechanicEntityEvaluator[] targets = Targets;
		return obj + " <b>group attacks</b> " + ((targets != null) ? targets.Length : 0) + " target(s)";
	}

	private static bool CalculateNeedForApproach(float distanceToTarget, ItemEntityWeapon weapon, BlueprintAbility abilityBlueprint)
	{
		if (CanOverrideBecauseOfStaffWeapon(weapon.Blueprint) && abilityBlueprint.Range == AbilityRange.Custom)
		{
			return distanceToTarget > (float)abilityBlueprint.CustomRange;
		}
		return distanceToTarget > (float)weapon.AttackRange;
	}

	private static bool CanOverrideBecauseOfStaffWeapon(BlueprintItemWeapon weapon)
	{
		return weapon.VisualParameters.AnimStyle == WeaponAnimationStyle.Staff;
	}

	private static BlueprintAbility GetAbilityBlueprint(BlueprintItemWeapon weaponBlueprint)
	{
		if (CanOverrideBecauseOfStaffWeapon(weaponBlueprint))
		{
			return BlueprintWarhammerRoot.Instance.CutsceneRoot.AttackSpell;
		}
		return BlueprintWarhammerRoot.Instance.CutsceneRoot.AttackSingle;
	}

	private static ItemEntityWeapon GetWeapon(AbstractUnitEntity unit, BlueprintItemWeapon weaponBlueprint, ref bool cutsceneWeaponSet)
	{
		PartUnitBody bodyOptional = unit.GetBodyOptional();
		if (bodyOptional == null)
		{
			return null;
		}
		foreach (HandSlot hand in bodyOptional.CurrentHandsEquipmentSet.Hands)
		{
			if (hand.MaybeWeapon?.Blueprint == weaponBlueprint)
			{
				return hand.Weapon;
			}
		}
		ItemEntityWeapon itemEntityWeapon = weaponBlueprint.CreateEntity<ItemEntityWeapon>();
		bodyOptional.SetCutsceneHandsEquipment(itemEntityWeapon);
		cutsceneWeaponSet = true;
		return itemEntityWeapon;
	}

	private UnitUseAbilityParams CreateAttackCommandParams(AttackerState state, MechanicEntity target)
	{
		bool isCounter = state.IsCounter;
		DamagePolicyType damagePolicy = ((!isCounter) ? DamagePolicy : ((!CounterattackDealsDamage) ? DamagePolicyType.FxOnly : DamagePolicyType.Default));
		AttackHitPolicyType hitPolicy = (isCounter ? AttackHitPolicyType.AutoHit : HitPolicy);
		bool killTarget = !isCounter && !Continuous && KillTarget;
		bool disableLog = isCounter || !EnableLog;
		bool needLoS = !isCounter && NeedLoS;
		return new UnitUseAbilityParams(state.Ability, target)
		{
			DisableLog = disableLog,
			HitPolicy = hitPolicy,
			DamagePolicy = damagePolicy,
			NeedLoS = needLoS,
			KillTarget = killTarget,
			CustomAnimationOverride = state.CustomAnimation,
			DisableCameraFollow = true,
			DisableCameraReturn = (state.Ability.Blueprint.GetComponent<AbilityMultiTarget>() != null)
		};
	}

	[CanBeNull]
	private static BlueprintItemWeapon FindWeaponOfKind(AbstractUnitEntity unit, bool ranged, bool activeSet, bool notActiveSets)
	{
		PartUnitBody bodyOptional = unit.GetBodyOptional();
		if (bodyOptional == null)
		{
			return null;
		}
		HandsEquipmentSet currentHandsEquipmentSet = bodyOptional.CurrentHandsEquipmentSet;
		if (activeSet)
		{
			BlueprintItemWeapon blueprintItemWeapon = GetSuitableWeaponInternal(currentHandsEquipmentSet.PrimaryHand, ranged) ?? GetSuitableWeaponInternal(currentHandsEquipmentSet.SecondaryHand, ranged);
			if (blueprintItemWeapon != null)
			{
				return blueprintItemWeapon;
			}
		}
		if (notActiveSets)
		{
			foreach (HandsEquipmentSet handsEquipmentSet in bodyOptional.HandsEquipmentSets)
			{
				if (handsEquipmentSet != currentHandsEquipmentSet)
				{
					BlueprintItemWeapon blueprintItemWeapon2 = GetSuitableWeaponInternal(handsEquipmentSet.PrimaryHand, ranged) ?? GetSuitableWeaponInternal(handsEquipmentSet.SecondaryHand, ranged);
					if (blueprintItemWeapon2 != null)
					{
						return blueprintItemWeapon2;
					}
				}
			}
		}
		return null;
		static BlueprintItemWeapon GetSuitableWeaponInternal(HandSlot slot, bool isRanged)
		{
			ItemEntityWeapon maybeWeapon = slot.MaybeWeapon;
			if (maybeWeapon == null)
			{
				return null;
			}
			if (!(isRanged ? maybeWeapon.Blueprint.IsRanged : maybeWeapon.Blueprint.IsMelee))
			{
				return null;
			}
			return maybeWeapon.Blueprint;
		}
	}

	[CanBeNull]
	private static BlueprintAbilityFXSettings FindSuitableFXSettings(ItemEntityWeapon weapon, bool melee)
	{
		BlueprintAbilityFXSettings blueprintAbilityFXSettings = null;
		foreach (Ability ability in weapon.Abilities)
		{
			AttackAbilityType? attackType = ability.Blueprint.AttackType;
			if (!attackType.HasValue || ability.Data.FXSettings == null)
			{
				continue;
			}
			blueprintAbilityFXSettings = ability.Data.FXSettings;
			bool flag;
			if (melee)
			{
				flag = ability.Data.IsMelee;
				goto IL_007b;
			}
			bool flag2;
			if (attackType.HasValue)
			{
				AttackAbilityType valueOrDefault = attackType.GetValueOrDefault();
				if ((uint)valueOrDefault <= 2u)
				{
					flag2 = true;
					goto IL_0077;
				}
			}
			flag2 = false;
			goto IL_0077;
			IL_007b:
			if (flag)
			{
				return blueprintAbilityFXSettings;
			}
			continue;
			IL_0077:
			flag = flag2;
			goto IL_007b;
		}
		if (blueprintAbilityFXSettings == null)
		{
			PFLog.Default.ErrorWithReport("Can't find FXSettings for cutscene attack ability");
		}
		return blueprintAbilityFXSettings;
	}

	protected override void OnRunException()
	{
		if (MuteAttacker)
		{
			foreach (AbstractUnitEntity item in CollectAttackers())
			{
				if (item.View != null)
				{
					AkSoundEngine.SetRTPCValue("MuteEntity", 1f, item.View.gameObject);
				}
			}
		}
		base.OnRunException();
	}
}
