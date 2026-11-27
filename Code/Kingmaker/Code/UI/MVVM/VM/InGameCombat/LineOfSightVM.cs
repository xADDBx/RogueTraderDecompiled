using System;
using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.VM.Common.UnitState;
using Kingmaker.Code.UI.MVVM.VM.PointMarkers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Items;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UI.PathRenderer;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.CodeTimer;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View.Covers;
using Kingmaker.View.Mechanics.Entities;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.Code.UI.MVVM.VM.InGameCombat;

public class LineOfSightVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IAbilityTargetSelectionUIHandler, ISubscriber, IVirtualPositionUIHandler, IUnitActiveEquipmentSetHandler, ISubscriber<IBaseUnitEntity>, IUnitDirectHoverUIHandler, ICellAbilityHandler
{
	public readonly ReactiveProperty<bool> IsVisible = new ReactiveProperty<bool>();

	public readonly ReactiveProperty<Vector3> StartPos = new ReactiveProperty<Vector3>(Vector3.zero);

	public Vector3 StartObjectOffset = Vector3.zero;

	public readonly ReactiveProperty<Vector3> EndPos = new ReactiveProperty<Vector3>(Vector3.zero);

	public Vector3 EndObjectOffset = Vector3.zero;

	public readonly ReactiveProperty<Vector3?> BestStartPos = new ReactiveProperty<Vector3?>(null);

	public readonly ReactiveProperty<float> HitChance = new ReactiveProperty<float>(0f);

	public readonly MechanicEntity Owner;

	private readonly UnitState m_UnitState;

	private readonly MechanicEntity m_CurrentUnit;

	private AbilityData m_CurrentAbility;

	private MechanicEntity m_HoveredUnit;

	private bool m_HitChanceDirty = true;

	private LineOfSightVM(Vector3 start, Vector3 endPosition, MechanicEntity currentUnit, MechanicEntity owner)
	{
		StartPos.Value = start;
		StartObjectOffset = UnitPathManager.Instance?.GetCellOffsetForUnit(currentUnit) ?? Vector3.zero;
		EndPos.Value = endPosition;
		EndObjectOffset = UnitPathManager.Instance?.GetCellOffsetForUnit(owner) ?? Vector3.zero;
		Owner = owner;
		m_CurrentUnit = currentUnit;
		m_CurrentAbility = Game.Instance.SelectedAbilityHandler?.Ability;
		m_UnitState = UnitStatesHolderVM.Instance.GetOrCreateUnitState(owner);
		AddDisposable(EventBus.Subscribe(this));
		EventBus.RaiseEvent(delegate(ILineOfSightHandler h)
		{
			h.OnLineOfSightCreated(this);
		});
	}

	public LineOfSightVM(MechanicEntity start, MechanicEntity end)
		: this(Game.Instance.VirtualPositionController?.GetDesiredPosition(start) ?? start.Position, end.Position, start, end)
	{
		AddDisposable(MainThreadDispatcher.UpdateAsObservable().Subscribe(delegate
		{
			UpdatePosition();
		}));
		UpdatePosition();
		if (!base.IsDisposed)
		{
			UpdateVisibility();
		}
	}

	protected override void DisposeImplementation()
	{
		EventBus.RaiseEvent(delegate(ILineOfSightHandler h)
		{
			h.OnLineOfSightDestroyed(this);
		});
	}

	public void HandleAbilityTargetSelectionStart(AbilityData ability)
	{
		m_CurrentAbility = ability;
		MarkHitChanceDirty();
	}

	public void HandleAbilityTargetSelectionEnd(AbilityData ability)
	{
		m_CurrentAbility = null;
		MarkHitChanceDirty();
	}

	public void HandleVirtualPositionChanged(Vector3? position)
	{
		UpdatePosition();
		if (!base.IsDisposed)
		{
			MarkHitChanceDirty();
		}
	}

	public void HandleUnitChangeActiveEquipmentSet()
	{
		MarkHitChanceDirty();
	}

	public void HandleHoverChange(AbstractUnitEntityView unitEntityView, bool isHover)
	{
		m_HoveredUnit = ((!isHover) ? null : unitEntityView?.EntityData);
		UpdateVisibility();
	}

	public void HandleCellAbility(List<AbilityTargetUIData> abilityTargets)
	{
		UpdateVisibility();
	}

	private void UpdatePosition()
	{
		if (Owner != null)
		{
			PartLifeState partLifeState = m_UnitState?.Unit.LifeState;
			if ((partLifeState == null || partLifeState.State != UnitLifeState.Dead) && !Owner.IsDisposed)
			{
				using (ProfileScope.New("LineOfSight UpdatePosition"))
				{
					if (!LoadingProcess.Instance.IsLoadingInProcess)
					{
						if (UnitPredictionManager.Instance.IsIndirectPreview && m_HoveredUnit != null)
						{
							StartPos.Value = m_HoveredUnit.Position;
						}
						else
						{
							StartPos.Value = Game.Instance.VirtualPositionController?.GetDesiredPosition(m_CurrentUnit) ?? m_CurrentUnit.Position;
						}
						StartObjectOffset = UnitPathManager.Instance.Or(null)?.GetCellOffsetForUnit(m_CurrentUnit) ?? Vector3.zero;
						EndPos.Value = Owner.Position;
						EndObjectOffset = UnitPathManager.Instance.Or(null)?.GetCellOffsetForUnit(Owner) ?? Vector3.zero;
						BestStartPos.Value = UnitPredictionManager.RealHologramPosition;
					}
					return;
				}
			}
		}
		Dispose();
	}

	private void MarkHitChanceDirty()
	{
		m_HitChanceDirty = true;
		UpdateVisibility();
	}

	private void UpdateVisibility()
	{
		if (!Owner.IsDisposed)
		{
			ItemEntityWeapon itemEntityWeapon = TryGetCurrentWeapon();
			AbilityData abilityData = m_CurrentAbility ?? itemEntityWeapon?.Abilities.FirstOrDefault()?.Data;
			bool num = itemEntityWeapon?.Blueprint.IsMelee ?? false;
			bool flag = abilityData?.IsCharge ?? false;
			bool flag2 = m_CurrentAbility != null || m_UnitState.IsMouseOverUnit.Value || m_UnitState.IsAoETarget.Value || (Game.Instance.VirtualPositionController?.HasVirtualPosition ?? false);
			bool isIndirectPreview = UnitPredictionManager.Instance.IsIndirectPreview;
			bool flag3 = !num && !flag;
			bool flag4 = flag3 && flag2 && (isIndirectPreview ? UnitPredictionManager.Instance.IsUnitIndirectPreviewTarget(Owner) : Owner.IsPlayerEnemy);
			if (m_HitChanceDirty && (flag4 || (flag3 && m_CurrentAbility != null)))
			{
				UpdateHitChance(abilityData);
			}
			IsVisible.Value = (isIndirectPreview ? flag4 : (flag4 && HitChance.Value > 0f));
		}
	}

	private void UpdateHitChance(AbilityData abilityData)
	{
		m_HitChanceDirty = UnitPredictionManager.Instance.IsUnitIndirectPreviewTarget(Owner);
		float value = 0f;
		Vector3 vector = Game.Instance.VirtualPositionController?.GetDesiredPosition(m_CurrentUnit) ?? m_CurrentUnit.Position;
		if (abilityData != null)
		{
			CustomGridNodeBase gridNode = AoEPatternHelper.GetGridNode(vector);
			if (abilityData.CanTargetFromNode(gridNode, null, Owner, out var _, out var _))
			{
				CustomGridNodeBase bestShootingPositionForDesiredPosition = abilityData.GetBestShootingPositionForDesiredPosition(EndPos.Value);
				AbilityTargetUIData abilityTargetUIData;
				if (abilityData.IsScatter && !abilityData.IsMelee)
				{
					CustomGridNodeBase gridNode2 = AoEPatternHelper.GetGridNode(EndPos.Value);
					OrientedPatternData pattern = abilityData.GetPatternSettings().GetOrientedPattern(abilityData, bestShootingPositionForDesiredPosition, gridNode2);
					List<AbilityTargetUIData> value2;
					using (CollectionPool<List<AbilityTargetUIData>, AbilityTargetUIData>.Get(out value2))
					{
						abilityData.GatherAffectedTargetsData(in pattern, bestShootingPositionForDesiredPosition.Vector3Position, Owner, in value2, Owner);
						abilityTargetUIData = value2.FirstOrDefault((AbilityTargetUIData t) => t.Target == Owner);
					}
				}
				else
				{
					OverpenetrationUIData overpenetrationUIData = default(OverpenetrationUIData);
					overpenetrationUIData.CountOverpenetration = false;
					overpenetrationUIData.OverpenetrationDamagePercent = 100;
					overpenetrationUIData.OverpenetrationHitChance = 100f;
					OverpenetrationUIData overpenetrationData = overpenetrationUIData;
					abilityTargetUIData = new AbilityTargetUIData(abilityData, Owner, bestShootingPositionForDesiredPosition.Vector3Position, ref overpenetrationData, isAbilityRedirected: false, 100, hitChanceOnly: true);
				}
				value = abilityTargetUIData.HitWithAvoidanceChance;
			}
		}
		else
		{
			value = LosCalculations.GetWarhammerLos(vector, m_CurrentUnit.SizeRect, Owner).CoverType switch
			{
				LosCalculations.CoverType.None => 80f, 
				LosCalculations.CoverType.Half => 50f, 
				LosCalculations.CoverType.Full => 10f, 
				LosCalculations.CoverType.Invisible => 0f, 
				_ => throw new ArgumentOutOfRangeException(), 
			};
		}
		HitChance.Value = value;
	}

	private ItemEntityWeapon TryGetCurrentWeapon()
	{
		HandsEquipmentSet obj = (m_CurrentUnit as UnitEntity)?.Body.CurrentHandsEquipmentSet;
		ItemEntityWeapon itemEntityWeapon = obj?.PrimaryHand.MaybeWeapon;
		ItemEntityWeapon itemEntityWeapon2 = obj?.SecondaryHand.MaybeWeapon;
		if (CheckWeapon(itemEntityWeapon))
		{
			return itemEntityWeapon;
		}
		if (CheckWeapon(itemEntityWeapon2))
		{
			return itemEntityWeapon2;
		}
		return itemEntityWeapon;
		static bool CheckWeapon(ItemEntityWeapon weapon)
		{
			return weapon?.Blueprint.IsRanged ?? false;
		}
	}
}
