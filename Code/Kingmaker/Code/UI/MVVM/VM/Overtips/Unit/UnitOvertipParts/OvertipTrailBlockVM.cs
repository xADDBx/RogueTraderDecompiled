using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.Common.UnitState;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UniRx;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.Overtips.Unit.UnitOvertipParts;

public class OvertipTrailBlockVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IUnitBuffHandler<EntitySubscriber>, IEventTag<IUnitBuffHandler, EntitySubscriber>, IUnitBuffHandler, ISubscriber<IBaseUnitEntity>, ISubscriber, IEntitySubscriber, IAbilityTargetHoverUIHandler, IGameModeHandler
{
	public readonly UnitState UnitState;

	public readonly ReactiveProperty<Sprite> InTrailIcon = new ReactiveProperty<Sprite>();

	public readonly ReactiveProperty<bool> IsInDialog = new ReactiveProperty<bool>();

	private readonly MechanicEntity m_Unit;

	private readonly List<UnitState> m_MarkedStates = new List<UnitState>();

	private Sprite m_TrailIcon;

	private bool m_HasTrail;

	private PsyonicTrailHelper.TrailAbilitiesFilter? m_HoveredInnateAbilityFilter;

	private bool IsMarksRequested
	{
		get
		{
			if (!UnitState.IsMouseOverUnit.Value)
			{
				return m_HoveredInnateAbilityFilter.HasValue;
			}
			return true;
		}
	}

	public OvertipTrailBlockVM(UnitState unitState)
	{
		UnitState = unitState;
		m_Unit = unitState.Unit.MechanicEntity;
		IsInDialog.Value = Game.Instance.CurrentMode == GameModeType.Dialog;
		AddDisposable(EventBus.Subscribe(this));
		AddDisposable(UnitState.IsMouseOverUnit.Subscribe(delegate
		{
			UpdateInTrailUnitsMarks();
		}));
		UpdateData();
	}

	protected override void DisposeImplementation()
	{
		ClearInTrailUnitsMarks();
	}

	public IEntity GetSubscribingEntity()
	{
		return m_Unit;
	}

	public void HandleBuffDidAdded(Buff buff)
	{
		if (!ShouldHandle(buff))
		{
			return;
		}
		DelayedInvoker.InvokeInFrames(delegate
		{
			if (!base.IsDisposed)
			{
				UpdateData();
			}
		}, 1);
	}

	public void HandleBuffDidRemoved(Buff buff)
	{
		if (ShouldHandle(buff))
		{
			UpdateData();
		}
	}

	public void HandleBuffIsSuppressedChanged(Buff buff)
	{
		if (ShouldHandle(buff))
		{
			UpdateData();
		}
	}

	public void HandleBuffRankIncreased(Buff buff)
	{
	}

	public void HandleBuffRankDecreased(Buff buff)
	{
	}

	public void HandleAbilityTargetHover(AbilityData ability, bool hover)
	{
		if (!(ability == null) && ability.Caster == m_Unit)
		{
			PsyonicTrailHelper psyonicTrailHelper = UIConfig.Instance.PsyonicTrailHelper;
			if (psyonicTrailHelper != null && psyonicTrailHelper.TryGetTrailAbilitiesFilter(ability.Blueprint, out var filter))
			{
				m_HoveredInnateAbilityFilter = (hover ? new PsyonicTrailHelper.TrailAbilitiesFilter?(filter) : null);
				UpdateInTrailUnitsMarks();
			}
		}
	}

	void IGameModeHandler.OnGameModeStart(GameModeType gameMode)
	{
		IsInDialog.Value = gameMode == GameModeType.Dialog;
	}

	void IGameModeHandler.OnGameModeStop(GameModeType gameMode)
	{
	}

	private bool ShouldHandle(Buff buff)
	{
		return buff.Owner == m_Unit;
	}

	private void UpdateData()
	{
		Buff buff = FindTrailBuff(m_Unit);
		m_HasTrail = buff != null;
		m_TrailIcon = (m_HasTrail ? ObjectExtensions.Or(buff.Icon, UIConfig.Instance.UIIcons.DefaultAbilityIcon) : null);
		InTrailIcon.Value = (m_HasTrail ? null : FindOwnerIcon());
		if (IsMarksRequested)
		{
			UpdateInTrailUnitsMarks();
		}
	}

	[CanBeNull]
	private Sprite FindOwnerIcon()
	{
		Buff buff = FindInTrailBuff(m_Unit);
		if (buff == null)
		{
			return null;
		}
		Buff obj = FindTrailBuff(buff.Context?.MaybeCaster) ?? FindAnyCarrierTrailBuff();
		if (obj == null)
		{
			return null;
		}
		return ObjectExtensions.Or(obj.Icon, UIConfig.Instance.UIIcons.DefaultAbilityIcon);
	}

	[CanBeNull]
	private static Buff FindTrailBuff([CanBeNull] MechanicEntity unit)
	{
		List<BlueprintBuffReference> list = UIConfig.Instance.PsyonicTrailHelper?.PsyonicTrails;
		if (list == null || unit?.Buffs == null)
		{
			return null;
		}
		foreach (Buff item in unit.Buffs.Enumerable)
		{
			foreach (BlueprintBuffReference item2 in list)
			{
				if (item.Blueprint == item2.Get())
				{
					return item;
				}
			}
		}
		return null;
	}

	[CanBeNull]
	private static Buff FindInTrailBuff([CanBeNull] MechanicEntity unit)
	{
		BlueprintBuff blueprintBuff = UIConfig.Instance.PsyonicTrailHelper?.InTrailBuff?.Get();
		if (blueprintBuff != null)
		{
			return unit?.Buffs?.GetBuff(blueprintBuff);
		}
		return null;
	}

	[CanBeNull]
	private static Buff FindAnyCarrierTrailBuff()
	{
		foreach (BaseUnitEntity allBaseUnit in Game.Instance.State.AllBaseUnits)
		{
			Buff buff = FindTrailBuff(allBaseUnit);
			if (buff != null)
			{
				return buff;
			}
		}
		return null;
	}

	private void UpdateInTrailUnitsMarks()
	{
		ClearInTrailUnitsMarks();
		if (!IsMarksRequested || !m_HasTrail)
		{
			return;
		}
		PsyonicTrailHelper.TrailAbilitiesFilter filter = ((!UnitState.IsMouseOverUnit.Value) ? m_HoveredInnateAbilityFilter.GetValueOrDefault() : PsyonicTrailHelper.TrailAbilitiesFilter.All);
		foreach (BaseUnitEntity allBaseUnit in Game.Instance.State.AllBaseUnits)
		{
			if (allBaseUnit != m_Unit && FindInTrailBuff(allBaseUnit) != null && IsHitByFilter(allBaseUnit, filter))
			{
				UnitState orCreateUnitState = UnitStatesHolderVM.Instance.GetOrCreateUnitState(allBaseUnit);
				orCreateUnitState.InTrailUnitMarkIcon.Value = m_TrailIcon;
				m_MarkedStates.Add(orCreateUnitState);
			}
		}
	}

	private bool IsHitByFilter(BaseUnitEntity peer, PsyonicTrailHelper.TrailAbilitiesFilter filter)
	{
		return filter switch
		{
			PsyonicTrailHelper.TrailAbilitiesFilter.Positive => peer.CombatGroup.IsAlly(m_Unit), 
			PsyonicTrailHelper.TrailAbilitiesFilter.Negative => peer.CombatGroup.IsEnemy(m_Unit), 
			_ => true, 
		};
	}

	private void ClearInTrailUnitsMarks()
	{
		foreach (UnitState markedState in m_MarkedStates)
		{
			markedState.InTrailUnitMarkIcon.Value = null;
		}
		m_MarkedStates.Clear();
	}
}
