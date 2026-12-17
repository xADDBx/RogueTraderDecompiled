using Kingmaker.Code.UI.MVVM.VM.Overtips.Unit.UnitOvertipParts;
using Kingmaker.UI.Common.Animations;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UniRx;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.Unit.UnitOvertipParts;

public class OvertipTrailBlockView : ViewBase<OvertipTrailBlockVM>
{
	[SerializeField]
	private Image m_Icon;

	[SerializeField]
	private FadeAnimator m_FadeAnimator;

	[SerializeField]
	private bool m_InTrailUnitsMarkerOnly;

	private bool? m_IsHoveredVariantCache;

	private bool IsHoveredVariant
	{
		get
		{
			bool valueOrDefault = m_IsHoveredVariantCache.GetValueOrDefault();
			if (!m_IsHoveredVariantCache.HasValue)
			{
				valueOrDefault = base.gameObject.name.Contains("_Hovered") && !base.gameObject.name.Contains("_NotHovered");
				m_IsHoveredVariantCache = valueOrDefault;
			}
			return m_IsHoveredVariantCache.Value;
		}
	}

	private bool CheckCanBeVisible
	{
		get
		{
			if (base.ViewModel.UnitState.Unit.IsVisibleForPlayer && !base.ViewModel.UnitState.HasHiddenCondition.Value && !base.ViewModel.IsInDialog.Value)
			{
				if (base.ViewModel.UnitState.IsDeadOrUnconsciousIsDead.Value)
				{
					return !base.ViewModel.UnitState.IsTBM.Value;
				}
				return true;
			}
			return false;
		}
	}

	private bool IsNotHoveredTriggered
	{
		get
		{
			if (!base.ViewModel.UnitState.IsTBM.Value || !base.ViewModel.UnitState.IsCurrentUnitTurn.Value)
			{
				return base.ViewModel.UnitState.ForceHotKeyPressed.Value;
			}
			return true;
		}
	}

	private bool CheckVisibleTrigger
	{
		get
		{
			if (!IsHoveredVariant)
			{
				return IsNotHoveredTriggered;
			}
			if (base.ViewModel.UnitState.IsMouseOverUnit.Value)
			{
				return !IsNotHoveredTriggered;
			}
			return false;
		}
	}

	private bool CheckSelfVisible
	{
		get
		{
			if (!m_InTrailUnitsMarkerOnly && base.ViewModel.InTrailIcon.Value != null)
			{
				return CheckVisibleTrigger;
			}
			return false;
		}
	}

	private bool CheckInTrailUnitMarker
	{
		get
		{
			if (m_InTrailUnitsMarkerOnly || !IsHoveredVariant)
			{
				return base.ViewModel.UnitState.InTrailUnitMarkIcon.Value != null;
			}
			return false;
		}
	}

	private bool CheckVisibility
	{
		get
		{
			if (CheckCanBeVisible)
			{
				if (!CheckSelfVisible)
				{
					return CheckInTrailUnitMarker;
				}
				return true;
			}
			return false;
		}
	}

	protected override void BindViewImplementation()
	{
		AddDisposable(base.ViewModel.UnitState.InTrailUnitMarkIcon.Subscribe(delegate
		{
			UpdateVisibility();
		}));
		AddDisposable(base.ViewModel.IsInDialog.Subscribe(delegate
		{
			UpdateVisibility();
		}));
		AddDisposable(base.ViewModel.InTrailIcon.CombineLatest(base.ViewModel.UnitState.IsVisibleForPlayer, base.ViewModel.UnitState.IsMouseOverUnit, base.ViewModel.UnitState.ForceHotKeyPressed, base.ViewModel.UnitState.IsCurrentUnitTurn, base.ViewModel.UnitState.HasHiddenCondition, base.ViewModel.UnitState.IsDeadOrUnconsciousIsDead, (Sprite _, bool _, bool _, bool _, bool _, bool _, bool _) => true).ObserveLastValueOnLateUpdate().Subscribe(delegate
		{
			UpdateVisibility();
		}));
	}

	protected override void DestroyViewImplementation()
	{
	}

	private void UpdateVisibility()
	{
		if (CheckSelfVisible)
		{
			m_Icon.sprite = base.ViewModel.InTrailIcon.Value;
		}
		else if (CheckInTrailUnitMarker)
		{
			m_Icon.sprite = base.ViewModel.UnitState.InTrailUnitMarkIcon.Value;
		}
		m_FadeAnimator.PlayAnimation(CheckVisibility);
	}
}
