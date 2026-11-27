using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.EntitySystem.Properties;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.QA;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Kingmaker.Utility.DotNetExtensions;
using StateHasher.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Parts;

public class UnitPartInterceptAttackOnAlly : UnitPart, IUnitRunCommandHandler, ISubscriber, IUnitMoveToProperHandler, IUnitCommandWillActHandler, ISubscriber<IMechanicEntity>, IUnitCommandEndHandler, IGameTimeChangedHandler, IHashable
{
	private readonly struct Entry : IEquatable<Entry>
	{
		public readonly UnitFact Fact;

		public readonly InterceptAttackOnAlly Component;

		public Entry(UnitFact fact, InterceptAttackOnAlly component)
		{
			Fact = fact;
			Component = component;
		}

		public bool Equals(Entry other)
		{
			if (Fact == other.Fact)
			{
				return Component == other.Component;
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
			return HashCode.Combine(Fact, Component);
		}
	}

	private readonly HashSet<Entry> _entries = new HashSet<Entry>();

	private readonly List<InterceptAttackRecord> _interceptions = new List<InterceptAttackRecord>();

	[CanBeNull]
	private InterceptAttackRunIn _runIn;

	[CanBeNull]
	private InterceptAttackDisplacement _displacement;

	public void Register(UnitFact fact, InterceptAttackOnAlly component)
	{
		_entries.Add(new Entry(fact, component));
	}

	public void Unregister(UnitFact fact, InterceptAttackOnAlly component)
	{
		_entries.Remove(new Entry(fact, component));
		if (_entries.Empty())
		{
			RemoveSelf();
		}
	}

	public void HandleUnitRunCommand(AbstractUnitCommand cmd)
	{
		Sweep(cmd);
		if (!(cmd.Executor is BaseUnitEntity baseUnitEntity) || baseUnitEntity == base.Owner)
		{
			return;
		}
		if (!(cmd is UnitAttackOfOpportunity unitAttackOfOpportunity))
		{
			if (!(cmd is UnitOverwatchAttack unitOverwatchAttack))
			{
				if (cmd is UnitUseAbility unitUseAbility)
				{
					TryIntercept(cmd, unitUseAbility.Ability, baseUnitEntity, displacesAlly: true);
				}
			}
			else
			{
				TryIntercept(cmd, unitOverwatchAttack.Ability, baseUnitEntity, displacesAlly: false);
			}
		}
		else
		{
			TryIntercept(cmd, unitAttackOfOpportunity.Ability, baseUnitEntity, displacesAlly: false);
		}
	}

	private void TryIntercept([NotNull] AbstractUnitCommand enemyCmd, [CanBeNull] AbilityData ability, [NotNull] BaseUnitEntity attacker, bool displacesAlly)
	{
		if (displacesAlly && (base.Owner.SizeRect.Width != 1 || base.Owner.SizeRect.Height != 1))
		{
			displacesAlly = false;
		}
		if (ability == null || base.Owner.IsAlly(attacker))
		{
			return;
		}
		if (ability.IsAOE)
		{
			if (displacesAlly)
			{
				TryInterceptAreaAttack(enemyCmd, ability, attacker);
			}
		}
		else
		{
			if (!(enemyCmd.TargetUnit is BaseUnitEntity baseUnitEntity) || baseUnitEntity == base.Owner || !base.Owner.IsAlly(baseUnitEntity) || !IsOwnerReadyToIntercept(displacesAlly) || !IsInterceptableAttack(ability) || (displacesAlly && !CanAllyBeDisplaced(baseUnitEntity)) || !HasPassingEntry(ability, attacker, baseUnitEntity))
			{
				return;
			}
			CustomGridNodeBase customGridNodeBase = (displacesAlly ? InterceptAttackGeometry.FindDisplacementInterceptNode(base.Owner, ability, attacker, baseUnitEntity) : InterceptAttackGeometry.FindInterceptNodeAroundAttacker(base.Owner, ability, attacker, baseUnitEntity));
			if (customGridNodeBase == null)
			{
				return;
			}
			InterceptAttackRecord interceptAttackRecord = new InterceptAttackRecord(enemyCmd, ability, attacker, baseUnitEntity, customGridNodeBase, displacesAlly);
			_interceptions.Add(interceptAttackRecord);
			if (displacesAlly)
			{
				if (!InterceptAttackRunIn.TryIssue(base.Owner, interceptAttackRecord, ref _runIn))
				{
					ReleaseInterception(interceptAttackRecord);
				}
			}
			else if (customGridNodeBase != (_runIn?.TargetNode ?? base.Owner.CurrentUnwalkableNode))
			{
				InterceptAttackRunIn.TryIssue(base.Owner, interceptAttackRecord, ref _runIn);
			}
		}
	}

	private void TryInterceptAreaAttack([NotNull] AbstractUnitCommand enemyCmd, [NotNull] AbilityData ability, [NotNull] BaseUnitEntity attacker)
	{
		if (!IsOwnerReadyToIntercept(displacesAlly: true) || enemyCmd.Target == null || !IsInterceptableAttack(ability) || ability.GetPatternSettings() == null)
		{
			return;
		}
		MechanicEntity mechanicEntity = (enemyCmd.Target.IsPoint ? null : enemyCmd.Target.Entity);
		if (mechanicEntity == base.Owner)
		{
			return;
		}
		OrientedPatternData pattern = ability.GetPattern(enemyCmd.Target, attacker.Position);
		HashSet<CustomGridNodeBase> hashSet = null;
		List<BaseUnitEntity> value;
		using (CollectionPool<List<BaseUnitEntity>, BaseUnitEntity>.Get(out value))
		{
			InterceptAttackGeometry.CollectAlliesUnderPattern(base.Owner, pattern, value);
			foreach (BaseUnitEntity item in value)
			{
				if (!CanAllyBeDisplaced(item) || !HasPassingEntry(ability, attacker, item))
				{
					continue;
				}
				bool flag = item == mechanicEntity;
				CustomGridNodeBase customGridNodeBase = InterceptAttackGeometry.FindAllyCellInterceptNode(base.Owner, ability, attacker, item, flag);
				if (customGridNodeBase == null)
				{
					continue;
				}
				HashSet<CustomGridNodeBase> patternNodes = (flag ? InterceptAttackGeometry.GetPatternAimedAtOwner(base.Owner, ability, attacker, customGridNodeBase).Nodes.ToHashSet() : (hashSet ?? (hashSet = pattern.Nodes.ToHashSet())));
				if (InterceptAttackGeometry.TryFindPatternEscape(item, customGridNodeBase, patternNodes, out var pushSeconds))
				{
					InterceptAttackRecord interceptAttackRecord = new InterceptAttackRecord(enemyCmd, ability, attacker, item, customGridNodeBase, displacesAlly: true, flag, patternNodes, pushSeconds);
					_interceptions.Add(interceptAttackRecord);
					if (InterceptAttackRunIn.TryIssue(base.Owner, interceptAttackRecord, ref _runIn))
					{
						break;
					}
					ReleaseInterception(interceptAttackRecord);
					if (!IsOwnerReadyToIntercept(displacesAlly: true))
					{
						break;
					}
				}
			}
		}
	}

	private bool IsOwnerReadyToIntercept(bool displacesAlly)
	{
		if (IsOwnerAbleToIntercept())
		{
			if (base.Owner.Commands.Current != null)
			{
				if (!displacesAlly && _runIn != null)
				{
					return base.Owner.Commands.Current.Params == _runIn.MoveParams;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private bool IsOwnerAbleToIntercept()
	{
		if (!HasDisplacementInterceptionInFlight() && !base.Owner.IsDeadOrUnconscious && base.Owner.State.CanAct && base.Owner.State.CanMove && base.Owner.CombatState.CanActInCombat)
		{
			return Game.Instance.TurnController.CurrentUnit != base.Owner;
		}
		return false;
	}

	private bool HasDisplacementInterceptionInFlight()
	{
		foreach (InterceptAttackRecord interception in _interceptions)
		{
			if (interception.DisplacesAlly)
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsInterceptableAttack([NotNull] AbilityData ability)
	{
		return ability.Blueprint.GetComponent<AbilityCustomBladeDance>() == null;
	}

	private static bool CanAllyBeDisplaced([NotNull] BaseUnitEntity ally)
	{
		if (!ally.Features.DisablePush.Value)
		{
			return !ally.Features.IgnoreAnyForceMove.Value;
		}
		return false;
	}

	private bool HasPassingEntry([NotNull] AbilityData ability, [NotNull] BaseUnitEntity attacker, [NotNull] BaseUnitEntity ally)
	{
		int num = base.Owner.DistanceToInCells(ally);
		foreach (Entry entry in _entries)
		{
			if (num <= entry.Component.RangeInCells.Calculate(entry.Fact.MaybeContext))
			{
				PropertyContext context = new PropertyContext(entry.Fact, attacker).WithAbility(ability);
				if (entry.Component.Restriction.IsPassed(context) && entry.Component.AllyRestriction.IsPassed(context.WithCurrentTarget(ally)))
				{
					return true;
				}
			}
		}
		return false;
	}

	public void HandleUnitMoveToProper(UnitMoveToProper cmd)
	{
		if (_runIn != null && cmd.Executor == base.Owner && cmd.Params == _runIn.MoveParams)
		{
			InterceptAttackRecord record = _runIn.Record;
			if (record.DisplacesAlly)
			{
				ArriveWithDisplacement(cmd, record);
			}
			else
			{
				ArriveWithoutDisplacement(cmd, record);
			}
		}
	}

	private void ArriveWithDisplacement([NotNull] UnitMoveToProper cmd, [NotNull] InterceptAttackRecord record)
	{
		if (cmd.Result != AbstractUnitCommand.ResultType.Success)
		{
			base.Owner.SnapToGrid();
			ReleaseInterception(record);
			InterceptAttackRunIn.Release(ref _runIn);
			return;
		}
		bool flag = record.AimOwed && CanRetargetBeforeAct(record);
		bool num = (!record.AimOwed || flag) && InterceptAttackDisplacement.TryDisplaceAlly(base.Owner, record, ref _displacement);
		if (num && flag)
		{
			RetargetOntoOwner(record);
		}
		if (!num && !InterceptAttackDisplacement.TryPush(base.Owner, record.InterceptNode, base.Owner))
		{
			base.Owner.SnapToGrid();
		}
		ReleaseInterception(record);
		InterceptAttackRunIn.Release(ref _runIn);
	}

	private void ArriveWithoutDisplacement([NotNull] UnitMoveToProper cmd, [NotNull] InterceptAttackRecord record)
	{
		InterceptAttackRunIn.Release(ref _runIn);
		if (cmd.Result != AbstractUnitCommand.ResultType.Success)
		{
			base.Owner.SnapToGrid();
		}
		if (_interceptions.Contains(record) && !record.EnemyCmd.IsActed && CanStillTakeTheHit(record.EnemyCmd, record.Ally))
		{
			ReleaseInterception(record);
			RetargetOntoOwner(record);
		}
	}

	public void HandleUnitCommandWillAct(AbstractUnitCommand command)
	{
		InterceptAttackRecord interceptAttackRecord = FindInterception(command);
		if (interceptAttackRecord == null || interceptAttackRecord.RetargetDone)
		{
			return;
		}
		bool flag = CanStillTakeTheHit(command, interceptAttackRecord.Ally);
		if (!interceptAttackRecord.DisplacesAlly)
		{
			ReleaseInterception(interceptAttackRecord);
			if (flag)
			{
				RetargetOntoOwner(interceptAttackRecord);
			}
		}
		else if (flag && interceptAttackRecord.AimOwed)
		{
			RetargetOntoOwner(interceptAttackRecord);
		}
	}

	[CanBeNull]
	private InterceptAttackRecord FindInterception([NotNull] AbstractUnitCommand enemyCmd)
	{
		foreach (InterceptAttackRecord interception in _interceptions)
		{
			if (enemyCmd == interception.EnemyCmd)
			{
				return interception;
			}
		}
		return null;
	}

	private bool CanStillTakeTheHit([NotNull] AbstractUnitCommand enemyCmd, [NotNull] BaseUnitEntity ally)
	{
		if (!enemyCmd.IsFinished && enemyCmd.TargetUnit == ally)
		{
			return !base.Owner.IsDeadOrUnconscious;
		}
		return false;
	}

	private bool CanRetargetBeforeAct([NotNull] InterceptAttackRecord record)
	{
		if (CanStillTakeTheHit(record.EnemyCmd, record.Ally) && !record.EnemyCmd.IsActed)
		{
			return record.Ability.CanTarget(new TargetWrapper(base.Owner));
		}
		return false;
	}

	private void RetargetOntoOwner([NotNull] InterceptAttackRecord record)
	{
		PartUnitCommands.RedirectCommandTarget(record.EnemyCmd, new TargetWrapper(base.Owner));
		record.RetargetDone = true;
		InterceptAttackPresentation.AimAttackerAtCommandTarget(record.EnemyCmd, record.Attacker);
	}

	private void ReleaseInterception([NotNull] InterceptAttackRecord record)
	{
		_interceptions.Remove(record);
	}

	private void DropInterception([NotNull] InterceptAttackRecord record)
	{
		if (record.DisplacesAlly)
		{
			AbortInterception(record);
		}
		else
		{
			ReleaseInterception(record);
		}
	}

	private void AbortInterception([NotNull] InterceptAttackRecord record)
	{
		InterceptAttackRunIn obj = ((_runIn?.Record == record) ? _runIn : null);
		UnitCommandHandle unitCommandHandle = obj?.MoveHandle;
		if (unitCommandHandle != null && !unitCommandHandle.IsFinished)
		{
			base.Owner.SnapToGrid();
			unitCommandHandle.ForceFinishForTurnBased(AbstractUnitCommand.ResultType.Fail);
		}
		ReleaseInterception(record);
		if (obj != null)
		{
			InterceptAttackRunIn.Release(ref _runIn);
		}
	}

	protected override void OnDetach()
	{
		base.OnDetach();
		List<InterceptAttackRecord> value;
		using (CollectionPool<List<InterceptAttackRecord>, InterceptAttackRecord>.Get(out value))
		{
			value.AddRange(_interceptions);
			foreach (InterceptAttackRecord item in value)
			{
				if (_interceptions.Contains(item))
				{
					DropInterception(item);
				}
			}
		}
		InterceptAttackRunIn.Cancel(ref _runIn);
		_interceptions.Clear();
		InterceptAttackDisplacement.Finish(ref _displacement);
	}

	public void HandleGameTimeChanged(TimeSpan delta)
	{
		Sweep(null);
		InterceptAttackPresentation.SkipCoverExit(base.Owner, _runIn != null || HasDisplacementInterceptionInFlight());
		_runIn?.SampleProgress();
		SyncAttackerWindup();
		_runIn?.MatchSpeedToAttackerWindup();
		if (_runIn != null)
		{
			InterceptAttackPresentation.SyncOwnerTraverseSpeed(base.Owner);
		}
	}

	public void HandleNonGameTimeChanged()
	{
	}

	private void SyncAttackerWindup()
	{
		if (_runIn != null)
		{
			InterceptAttackPresentation.SyncAttackerWindupSpeed(_runIn);
			return;
		}
		InterceptAttackDisplacement displacement = _displacement;
		if (displacement != null && displacement.HoldsAttackerWindup)
		{
			AbstractUnitCommand attackCommand = displacement.AttackCommand;
			if (attackCommand.IsActed || attackCommand.IsFinished)
			{
				displacement.ReleaseAttackerWindup();
			}
			else
			{
				InterceptAttackPresentation.SyncAttackerWindupSpeed(displacement.Attacker, attackCommand.Animation, displacement.SlideSecondsRemaining());
			}
		}
	}

	public void HandleUnitCommandDidEnd(AbstractUnitCommand command)
	{
		Sweep(command);
	}

	private void Sweep([CanBeNull] AbstractUnitCommand commandInFlight)
	{
		InterceptAttackDisplacement.Tick(ref _displacement);
		InterceptAttackRunIn interceptAttackRunIn = null;
		if (commandInFlight != null)
		{
			InterceptAttackRunIn runIn = _runIn;
			if (runIn != null && commandInFlight.Params == runIn.MoveParams)
			{
				interceptAttackRunIn = runIn;
			}
		}
		if (_interceptions.Count > 0)
		{
			List<InterceptAttackRecord> value;
			using (CollectionPool<List<InterceptAttackRecord>, InterceptAttackRecord>.Get(out value))
			{
				value.AddRange(_interceptions);
				foreach (InterceptAttackRecord item in value)
				{
					if (_interceptions.Contains(item) && (!item.DisplacesAlly || interceptAttackRunIn?.Record != item) && !item.RetargetDone && (item.EnemyCmd.IsActed || item.EnemyCmd.IsFinished))
					{
						DropInterception(item);
					}
				}
			}
		}
		if (_runIn == null)
		{
			return;
		}
		if (_runIn != interceptAttackRunIn && _runIn.Deadline.IsPast())
		{
			RecoverFromDeadline();
		}
		else if (commandInFlight != null && _runIn != interceptAttackRunIn)
		{
			UnitCommandHandle moveHandle = _runIn.MoveHandle;
			if (moveHandle != null && moveHandle.IsFinished)
			{
				PFLog.Default.ErrorWithReport("Interception run-in outlived its move command without being released, swept");
				DropRunIn();
			}
		}
	}

	private void RecoverFromDeadline()
	{
		InterceptAttackRunIn runIn = _runIn;
		InterceptAttackRecord record = runIn.Record;
		UnitCommandHandle moveHandle = runIn.MoveHandle;
		if (moveHandle == null || moveHandle.IsFinished)
		{
			PFLog.Default.ErrorWithReport("Interception run-in outgrew its real time deadline, cancelled");
			DropRunIn();
		}
		else if (!IsInterceptNodeStillLegal(record))
		{
			PFLog.Default.ErrorWithReport("Interception run-in outgrew its real time deadline, intercept cell no longer legal, cancelled");
			DropRunIn();
		}
		else
		{
			PFLog.Default.ErrorWithReport("Interception run-in outgrew its real time deadline, owner teleported to the intercept cell");
			base.Owner.MaybeMovementAgent?.NodeLinkTraverser.Reset();
			moveHandle.ForceFinishForTurnBased(AbstractUnitCommand.ResultType.Success);
		}
	}

	private bool IsInterceptNodeStillLegal([NotNull] InterceptAttackRecord record)
	{
		CustomGridNodeBase interceptNode = record.InterceptNode;
		if (!interceptNode.Walkable)
		{
			return false;
		}
		BaseUnitEntity ally = record.Ally;
		if (ally == null || ally.IsDisposed)
		{
			return false;
		}
		UnitPartRestrictedToArea optional = base.Owner.GetOptional<UnitPartRestrictedToArea>();
		if (optional != null && optional.IsRestricting && optional.IsFootprintInside() && !optional.IsCellAllowed(interceptNode, base.Owner.SizeRect, base.Owner.Forward))
		{
			return false;
		}
		if (base.Owner.State.IsProne)
		{
			return false;
		}
		WarhammerSingleNodeBlocker warhammerSingleNodeBlocker = base.Owner.MaybeMovementAgent?.Blocker;
		if (warhammerSingleNodeBlocker != null && WarhammerBlockManager.Instance.NodeContainsInvisibleAnyExcept(interceptNode, warhammerSingleNodeBlocker))
		{
			return false;
		}
		if (!record.DisplacesAlly)
		{
			return base.Owner.CanStandHere(interceptNode);
		}
		if (!record.Ally.IsDeadOrUnconscious && record.Ally.GetOccupiedNodes().Contains(interceptNode) && CanAllyBeDisplaced(record.Ally))
		{
			return InterceptAttackGeometry.FindDisplacementNodeOutside(record.Ally, interceptNode, record.PatternNodes) != null;
		}
		return false;
	}

	private void DropRunIn()
	{
		if (_runIn.Record.DisplacesAlly)
		{
			AbortInterception(_runIn.Record);
			return;
		}
		UnitCommandHandle moveHandle = _runIn.MoveHandle;
		if (moveHandle != null && moveHandle.IsFinished)
		{
			InterceptAttackRunIn.Release(ref _runIn);
		}
		else
		{
			InterceptAttackRunIn.Cancel(ref _runIn);
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
