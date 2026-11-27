using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Utility;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("12bb59639e1d4c809a464a9882fbcd56")]
[KDB("Двигает цель по трекеру инициативы на Delta шагов. Очередь замкнута в кольцо, поэтому сдвиг за край переносит юнита через границу раунда: вперёд за начало очереди — возвращает уже походившего в текущий раунд, назад за конец — отправляет в следующий. Изменение трекера постоянное.")]
public class ContextActionChangeInitiative : ContextAction
{
	private class Batch
	{
		private readonly struct SnapshotEntry
		{
			public readonly EntityRef<MechanicEntity> Unit;

			public readonly float Value;

			public readonly int Order;

			public readonly bool TurnSpent;

			public readonly bool IsCurrent;

			public SnapshotEntry(MechanicEntity unit)
			{
				Unit = unit;
				Value = unit.Initiative.Value;
				Order = unit.Initiative.Order;
				IsCurrent = unit == Game.Instance.TurnController.CurrentUnit;
				TurnSpent = unit.Initiative.ActedThisRound || IsCurrent;
			}
		}

		private class Mover
		{
			public int SnapshotIndex;

			public int Delta;

			public bool TurnStateApplied;

			public int Raw => SnapshotIndex - Delta;
		}

		public readonly int Stamp;

		private readonly SnapshotEntry[] m_Snapshot;

		private readonly int[] m_NormalizedOrders;

		private readonly List<Mover> m_Movers = new List<Mover>();

		private readonly int m_GameRound;

		private readonly int m_CombatRound;

		public Batch(MechanicEntity[] unitsOrder, int stamp)
		{
			Stamp = stamp;
			m_GameRound = Game.Instance.TurnController.GameRound;
			m_CombatRound = Game.Instance.TurnController.CombatRound;
			m_Snapshot = new SnapshotEntry[unitsOrder.Length];
			for (int i = 0; i < unitsOrder.Length; i++)
			{
				m_Snapshot[i] = new SnapshotEntry(unitsOrder[i]);
			}
			m_NormalizedOrders = NormalizeOrders();
		}

		public bool TryAddMover(MechanicEntity unit, int delta)
		{
			int index = FindSnapshotIndex(unit);
			if (index < 0)
			{
				return false;
			}
			Mover mover = m_Movers.Find((Mover m) => m.SnapshotIndex == index);
			if (mover != null)
			{
				mover.Delta += delta;
			}
			else
			{
				m_Movers.Add(new Mover
				{
					SnapshotIndex = index,
					Delta = delta
				});
			}
			return true;
		}

		public void Apply(MechanicsContext context, BlueprintBuff overflowBuff, BlueprintBuff crossRoundBuff)
		{
			bool num = ApplyTurnStateChanges(context, overflowBuff, crossRoundBuff);
			bool flag = ApplyPermutation(BuildFinalOrder());
			if (num || flag)
			{
				EventBus.RaiseEvent(delegate(IInitiativeChangeHandler h)
				{
					h.HandleInitiativeChanged();
				});
			}
		}

		private int FindSnapshotIndex(MechanicEntity unit)
		{
			for (int i = 0; i < m_Snapshot.Length; i++)
			{
				if (m_Snapshot[i].Unit == unit)
				{
					return i;
				}
			}
			return -1;
		}

		private List<int> BuildFinalOrder()
		{
			bool[] array = new bool[m_Snapshot.Length];
			foreach (Mover mover in m_Movers)
			{
				array[mover.SnapshotIndex] = true;
			}
			List<int> list = new List<int>(m_Snapshot.Length);
			for (int i = 0; i < m_Snapshot.Length; i++)
			{
				if (!array[i])
				{
					list.Add(i);
				}
			}
			foreach (Mover item in from m in m_Movers
				orderby FinalIndex(m), m.SnapshotIndex
				select m)
			{
				int index = Mathf.Clamp(FinalIndex(item), 0, list.Count);
				list.Insert(index, item.SnapshotIndex);
			}
			return list;
		}

		private int FinalIndex(Mover mover)
		{
			return WrapIndex(mover.Raw);
		}

		private int WrapIndex(int raw)
		{
			int num = m_Snapshot.Length;
			return (raw % num + num) % num;
		}

		private int SeamCrossings(Mover mover)
		{
			return Math.Abs(FloorDiv(mover.Raw, m_Snapshot.Length));
		}

		private static int FloorDiv(int dividend, int divisor)
		{
			int num = dividend / divisor;
			if (dividend % divisor != 0 && dividend < 0 != divisor < 0)
			{
				num--;
			}
			return num;
		}

		private bool ApplyTurnStateChanges(MechanicsContext context, BlueprintBuff overflowBuff, BlueprintBuff crossRoundBuff)
		{
			bool result = false;
			foreach (Mover mover in m_Movers)
			{
				if (mover.TurnStateApplied || SeamCrossings(mover) % 2 == 0)
				{
					continue;
				}
				mover.TurnStateApplied = true;
				SnapshotEntry snapshotEntry = m_Snapshot[mover.SnapshotIndex];
				MechanicEntity entity = snapshotEntry.Unit.Entity;
				if (entity == null || !entity.IsInCombat)
				{
					continue;
				}
				if (crossRoundBuff != null)
				{
					BuffDuration duration = new BuffDuration(1.Rounds(), BuffEndCondition.CombatEnd);
					AddBuffCastByOwner(entity, crossRoundBuff, context, duration);
				}
				if (!snapshotEntry.TurnSpent)
				{
					entity.Initiative.LastTurn = m_GameRound;
					entity.Initiative.WasPreparedForRound = m_CombatRound;
				}
				else if (!snapshotEntry.IsCurrent)
				{
					entity.Initiative.LastTurn = m_GameRound - 1;
					entity.Initiative.WasPreparedForRound = m_CombatRound - 1;
				}
				else
				{
					entity.Initiative.WasPreparedForRound = m_CombatRound - 1;
					if (overflowBuff != null)
					{
						BuffDuration duration2 = new BuffDuration(1.Rounds(), BuffEndCondition.TurnEndOrCombatEnd);
						AddBuffCastByOwner(entity, overflowBuff, context, duration2);
					}
					else
					{
						PFLog.Default.Warning($"ContextActionChangeInitiative: overflow buff is not set, current unit {entity} " + "gets no extra turn");
					}
				}
				result = true;
			}
			return result;
		}

		private static void AddBuffCastByOwner(MechanicEntity unit, BlueprintBuff buff, MechanicsContext context, BuffDuration duration)
		{
			unit.Buffs.Add(buff, context.CloneFor(context.AssociatedBlueprint, unit, unit), duration);
		}

		private bool ApplyPermutation(List<int> finalOrder)
		{
			bool result = false;
			for (int i = 0; i < finalOrder.Count; i++)
			{
				MechanicEntity entity = m_Snapshot[finalOrder[i]].Unit.Entity;
				if (entity != null && entity.IsInCombat)
				{
					Initiative initiative = entity.Initiative;
					if (initiative.Value != m_Snapshot[i].Value || initiative.Order != m_NormalizedOrders[i])
					{
						initiative.Value = m_Snapshot[i].Value;
						initiative.Order = m_NormalizedOrders[i];
						result = true;
					}
				}
			}
			return result;
		}

		private int[] NormalizeOrders()
		{
			int[] array = new int[m_Snapshot.Length];
			int num = 0;
			while (num < array.Length)
			{
				int i;
				for (i = num + 1; i < array.Length && m_Snapshot[i].Value == m_Snapshot[num].Value; i++)
				{
				}
				for (int j = num; j < i; j++)
				{
					array[j] = ((i - num > 1) ? (j - num) : m_Snapshot[j].Order);
				}
				num = i;
			}
			return array;
		}
	}

	private const int DefaultShift = 2;

	private static readonly ConditionalWeakTable<MechanicsContext, Dictionary<ContextActionChangeInitiative, Batch>> _Batches = new ConditionalWeakTable<MechanicsContext, Dictionary<ContextActionChangeInitiative, Batch>>();

	[SerializeField]
	[KDB("Бафф на дополнительный ход. Вешается только на юнита, который ходит прямо сейчас, и только если сдвиг перенёс его через границу раунда: DoesNotCountTurns внутри баффа съедает конец текущего хода, и юнит ходит ещё раз в этом же раунде. Как метку пересечения границы не использовать — для этого есть CrossRoundBuff.")]
	private BlueprintBuffReference m_OverflowBuff;

	[SerializeField]
	[KDB("Метка «этот юнит уже переносился через границу раунда». Вешается на раунд на каждого, кто границу пересёк, в обе стороны. Нужна, чтобы массовый сдвиг мог таких юнитов отфильтровать через FilterNoFacts у обёртки и они не таскали друг друга по кругу. Обязательно заполнить, если экшн стоит внутри массового экшна.")]
	private BlueprintBuffReference m_CrossRoundBuff;

	[SerializeField]
	[KDB("На сколько шагов сдвинуть цель по трекеру. Положительное значение двигает вперёд, отрицательное — назад. Сдвиг за край очереди переносит юнита через границу раунда.")]
	private ContextValue m_Delta = 2;

	public BlueprintBuff OverflowBuff => m_OverflowBuff?.Get();

	public BlueprintBuff CrossRoundBuff => m_CrossRoundBuff?.Get();

	public override string GetCaption()
	{
		return $"Moves the unit along the initiative ladder by {m_Delta} steps";
	}

	protected override void RunAction()
	{
		MechanicEntity entity = base.Target.Entity;
		if (entity == null)
		{
			return;
		}
		int num = m_Delta.Calculate(base.Context);
		if (num != 0)
		{
			Batch orStartBatch = GetOrStartBatch();
			if (orStartBatch != null && orStartBatch.TryAddMover(entity, num))
			{
				orStartBatch.Apply(base.Context, OverflowBuff, CrossRoundBuff);
			}
		}
	}

	private Batch GetOrStartBatch()
	{
		int currentSystemStepIndex = Game.Instance.RealTimeController.CurrentSystemStepIndex;
		Dictionary<ContextActionChangeInitiative, Batch> orCreateValue = _Batches.GetOrCreateValue(base.Context);
		if (orCreateValue.TryGetValue(this, out var value) && value.Stamp == currentSystemStepIndex)
		{
			return value;
		}
		MechanicEntity[] array = Game.Instance.TurnController.TurnOrder.UnitsOrderWithStandardTurn.ToArray();
		if (array.Length <= 2)
		{
			return null;
		}
		return orCreateValue[this] = new Batch(array, currentSystemStepIndex);
	}
}
