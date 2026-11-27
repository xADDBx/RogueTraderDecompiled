using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Root;
using Kingmaker.Code.UI.MVVM.VM.Common.UnitState;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.View.MapObjects;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.Overtips.Unit.UnitOvertipParts;

public class OvertipAreaEffectOutlineVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IAreaEffectHandler, ISubscriber<IAreaEffectEntity>, ISubscriber
{
	private readonly MechanicEntity m_Unit;

	private readonly List<AreaEffectView> m_HighlightedViews = new List<AreaEffectView>();

	private readonly List<UnitState> m_MarkedStates = new List<UnitState>();

	private bool m_IsHovered;

	public OvertipAreaEffectOutlineVM(UnitState unitState)
	{
		m_Unit = unitState.Unit.MechanicEntity;
		AddDisposable(unitState.IsMouseOverUnit.Subscribe(UpdateHighlights));
		AddDisposable(EventBus.Subscribe(this));
	}

	protected override void DisposeImplementation()
	{
		ClearHighlights();
	}

	void IAreaEffectHandler.HandleAreaEffectSpawned()
	{
		RefreshWhileHovered();
	}

	void IAreaEffectHandler.HandleAreaEffectDestroyed()
	{
		RefreshWhileHovered();
	}

	private void RefreshWhileHovered()
	{
		if (m_IsHovered && EventInvokerExtensions.Entity is AreaEffectEntity areaEffectEntity && ReactsToHover(areaEffectEntity.Blueprint))
		{
			UpdateHighlights(isHover: true);
		}
	}

	private void UpdateHighlights(bool isHover)
	{
		ClearHighlights();
		m_IsHovered = isHover;
		if (!isHover || m_Unit == null)
		{
			return;
		}
		foreach (AreaEffectEntity areaEffect in Game.Instance.State.AreaEffects)
		{
			if (areaEffect.AttachedToUnit == m_Unit && ReactsToHover(areaEffect.Blueprint))
			{
				if (areaEffect.Blueprint.HighlightOnCasterHover)
				{
					ShowOutline(areaEffect);
				}
				if (areaEffect.Blueprint.MarkUnitsInsideOnCasterHover)
				{
					MarkUnitsInside(areaEffect);
				}
			}
		}
	}

	private void ShowOutline(AreaEffectEntity area)
	{
		AreaEffectView view = area.View;
		if (!(view == null))
		{
			view.SetOutlineVisible(visible: true);
			m_HighlightedViews.Add(view);
		}
	}

	private void MarkUnitsInside(AreaEffectEntity area)
	{
		Sprite value = area.Blueprint.Icon.Or(UIConfig.Instance.UIIcons.DefaultAbilityIcon);
		foreach (BaseUnitEntity item in area.InGameUnitsInside)
		{
			if (item != m_Unit)
			{
				UnitState orCreateUnitState = UnitStatesHolderVM.Instance.GetOrCreateUnitState(item);
				orCreateUnitState.InTrailUnitMarkIcon.Value = value;
				m_MarkedStates.Add(orCreateUnitState);
			}
		}
	}

	private void ClearHighlights()
	{
		foreach (AreaEffectView highlightedView in m_HighlightedViews)
		{
			if (highlightedView != null)
			{
				highlightedView.SetOutlineVisible(visible: false);
			}
		}
		m_HighlightedViews.Clear();
		foreach (UnitState markedState in m_MarkedStates)
		{
			markedState.InTrailUnitMarkIcon.Value = null;
		}
		m_MarkedStates.Clear();
	}

	private static bool ReactsToHover([CanBeNull] BlueprintAbilityAreaEffect blueprint)
	{
		if (blueprint != null && (blueprint.HighlightOnCasterHover || blueprint.MarkUnitsInsideOnCasterHover))
		{
			return true;
		}
		return false;
	}
}
