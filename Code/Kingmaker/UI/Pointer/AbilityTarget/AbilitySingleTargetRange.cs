using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.AttackRedirection;
using Kingmaker.UI.SurfaceCombatHUD;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Mechanics.Damage;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.StatefulRandom;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UI.Pointer.AbilityTarget;

public class AbilitySingleTargetRange : AbilityRange, IShowAoEAffectedUIHandler, ISubscriber
{
	private const float DistEps = 1E-05f;

	private Vector3 _cachedCasterPosition;

	private Vector3 _cachedTargetPosition;

	private MechanicEntity _cachedTargetEntity;

	private readonly List<AbilityTargetUIData> m_AbilityTargets = new List<AbilityTargetUIData>();

	private readonly List<CustomGridNodeBase> m_ContourCells = new List<CustomGridNodeBase>();

	private int MinRangeCells => Ability.MinRangeCells;

	private int MaxRangeCells => Ability.RangeCells;

	protected override bool CanEnable()
	{
		if (base.CanEnable())
		{
			return Ability.GetPatternSettings() == null;
		}
		return false;
	}

	protected override void SetRangeToWorldPosition(Vector3 desiredCastPosition, bool ignoreCache = false)
	{
		PointerController clickEventsController = Game.Instance.ClickEventsController;
		TargetWrapper target = Game.Instance.SelectedAbilityHandler.GetTarget(clickEventsController.PointerOn, clickEventsController.WorldPosition, Ability, desiredCastPosition);
		Vector3 vector = ((target != null) ? target.Point : Game.Instance.ClickEventsController.WorldPosition);
		MechanicEntity caster;
		bool flag = Ability.TryGetCasterForDistanceCalculation(out caster, forUi: true);
		if (caster == null)
		{
			caster = Ability.Caster;
		}
		CustomGridNodeBase customGridNodeBase = (flag ? caster.CurrentUnwalkableNode : Ability.GetBestShootingPosition(desiredCastPosition.GetNearestNodeXZUnwalkable(), vector));
		Vector3 gridAdjustedPosition = AoEPatternHelper.GetGridAdjustedPosition(flag ? customGridNodeBase.Vector3Position : desiredCastPosition, caster);
		Vector3 actualCastPosition = AoEPatternHelper.GetActualCastPosition(caster, gridAdjustedPosition, vector, MinRangeCells, MaxRangeCells);
		float sqrMagnitude = (_cachedCasterPosition - gridAdjustedPosition).sqrMagnitude;
		float sqrMagnitude2 = (_cachedTargetPosition - actualCastPosition).sqrMagnitude;
		MechanicEntity mechanicEntity = target?.Entity;
		if (!(sqrMagnitude > 1E-05f) && !(sqrMagnitude2 > 1E-05f) && mechanicEntity == _cachedTargetEntity)
		{
			return;
		}
		_cachedCasterPosition = gridAdjustedPosition;
		_cachedTargetPosition = actualCastPosition;
		_cachedTargetEntity = mechanicEntity;
		ItemEntityWeapon weapon = Ability.Weapon;
		int effectiveRange = ((weapon != null && weapon.Blueprint.IsRanged) ? Mathf.FloorToInt((float)MaxRangeCells / 2f) : 0);
		bool hasFiringArc = Ability.RestrictedFiringArc != RestrictedFiringArc.None;
		Vector3 currentUnitDirection = UnitPredictionManager.Instance.CurrentUnitDirection;
		bool ignoreRangesByDefault = false;
		RuleCalculateOverpenetration overpenRule = null;
		OrientedPatternData pattern = ((target != null && Ability.CanRedirectFromTarget(target)) ? Ability.RedirectPattern.GetOriented(customGridNodeBase, target.NearestNode, currentUnitDirection) : GetPatternData(hasFiringArc, gridAdjustedPosition, currentUnitDirection, target, out ignoreRangesByDefault, out overpenRule, customGridNodeBase));
		UnitPredictionManager.Instance.Or(null)?.SetAbilityPositions(flag ? desiredCastPosition : customGridNodeBase.Vector3Position, actualCastPosition);
		bool flag2 = false;
		bool flag3 = false;
		bool flag4 = (overpenRule?.OverpenetrationDamage)?.IsRicochet ?? false;
		m_AbilityTargets.Clear();
		if (!flag4)
		{
			UnitPredictionManager.Instance.Or(null)?.ClearIndirectPreview();
		}
		List<MechanicEntity> list = (flag4 ? null : CollectProjectileRedirectionTargets(target));
		if (list != null)
		{
			UnitPredictionManager.Instance.Or(null)?.SetIndirectPreview(list);
		}
		OverpenetrationUIData overpenetrationUIData = default(OverpenetrationUIData);
		overpenetrationUIData.CountOverpenetration = false;
		overpenetrationUIData.OverpenetrationDamagePercent = 100;
		overpenetrationUIData.OverpenetrationHitChance = 100f;
		OverpenetrationUIData overpenetrationData = overpenetrationUIData;
		if (target != null && !Ability.IsVariable)
		{
			if (Ability.CanRedirectFromTarget(target))
			{
				flag2 = true;
				foreach (MechanicEntity item in Ability.CalculateRedirectTargets(target))
				{
					m_AbilityTargets.Add(new AbilityTargetUIData(Ability, item, gridAdjustedPosition, ref overpenetrationData, isAbilityRedirected: true));
				}
			}
			else if (flag4)
			{
				flag3 = true;
				List<RicochetHelper.RicochetTargetData> orCreateRicochetTargets = overpenRule.GetOrCreateRicochetTargets();
				UnitPredictionManager.Instance.Or(null)?.SetIndirectPreview(orCreateRicochetTargets.Select((RicochetHelper.RicochetTargetData x) => x.RicochetTargetEntity));
				m_AbilityTargets.Add(new AbilityTargetUIData(Ability, target.Entity, gridAdjustedPosition, ref overpenetrationData));
				foreach (RicochetHelper.RicochetTargetData item2 in orCreateRicochetTargets)
				{
					m_AbilityTargets.Add(new AbilityTargetUIData(Ability, item2.RicochetTargetEntity, gridAdjustedPosition, ref overpenetrationData));
				}
			}
			else
			{
				Ability.GatherAffectedTargetsData(in pattern, desiredCastPosition, target, in m_AbilityTargets);
			}
		}
		if (!flag2 && !flag3 && pattern.IsEmpty)
		{
			MechanicEntity targetEntity = target?.Entity;
			if (targetEntity != null && !m_AbilityTargets.HasItem((AbilityTargetUIData i) => i.Target == targetEntity))
			{
				m_AbilityTargets.Add(new AbilityTargetUIData(Ability, targetEntity, gridAdjustedPosition, ref overpenetrationData));
			}
		}
		if (list != null)
		{
			foreach (MechanicEntity redirectionCandidate in list)
			{
				if (!m_AbilityTargets.HasItem((AbilityTargetUIData i) => i.Target == redirectionCandidate))
				{
					m_AbilityTargets.Add(new AbilityTargetUIData(Ability, redirectionCandidate, gridAdjustedPosition, ref overpenetrationData));
				}
			}
		}
		OrientedPatternData contourCore = GetContourCore(target);
		m_ContourCells.Clear();
		Ability.CollectContourPreview(contourCore, gridAdjustedPosition, target, in m_ContourCells, in m_AbilityTargets);
		bool flag5 = m_ContourCells.Count > 0;
		OrientedPatternData pattern2 = pattern;
		if (flag5)
		{
			pattern2 = AbilityDataHelper.BuildCoreHighlight(contourCore);
			ignoreRangesByDefault = true;
		}
		if (Game.Instance.SelectedAbilityHandler.IsAutoSelected)
		{
			CombatHUDRenderer.Instance.RemoveAbilityAreaHUD();
		}
		else
		{
			NodeList nodes = caster.GetOccupiedNodes(flag ? customGridNodeBase.Vector3Position : desiredCastPosition);
			if (GridPatterns.TryGetEnclosingRect(in nodes, out var result))
			{
				CombatHUDRenderer.AbilityAreaHudInfo abilityAreaHudInfo = default(CombatHUDRenderer.AbilityAreaHudInfo);
				abilityAreaHudInfo.pattern = pattern2;
				abilityAreaHudInfo.casterRect = result;
				abilityAreaHudInfo.minRange = MinRangeCells;
				abilityAreaHudInfo.maxRange = MaxRangeCells;
				abilityAreaHudInfo.effectiveRange = effectiveRange;
				abilityAreaHudInfo.ignoreRangesByDefault = ignoreRangesByDefault;
				abilityAreaHudInfo.ignorePatternPrimaryAreaByDefault = Ability.IsStarshipAttack;
				abilityAreaHudInfo.combatHudCommandsOverride = Ability.Blueprint.CombatHudCommandsOverride;
				abilityAreaHudInfo.contourNodes = (flag5 ? m_ContourCells : null);
				CombatHUDRenderer.AbilityAreaHudInfo abilityAreaHUD = abilityAreaHudInfo;
				CombatHUDRenderer.Instance.SetAbilityAreaHUD(abilityAreaHUD);
			}
		}
		EventBus.RaiseEvent(delegate(ICellAbilityHandler h)
		{
			h.HandleCellAbility(m_AbilityTargets);
		});
	}

	[CanBeNull]
	private List<MechanicEntity> CollectProjectileRedirectionTargets([CanBeNull] TargetWrapper target)
	{
		if (!(target?.Entity is UnitEntity unitEntity) || Ability.IsVariable || Ability.CanRedirectFromTarget(target) || !AttackRedirectionHelper.IsRedirectableAttack(Ability))
		{
			return null;
		}
		using (ContextData<DisableStatefulRandomContext>.Request())
		{
			using (Ability.CreateExecutionContext(unitEntity)?.GetDataScope(unitEntity))
			{
				RuleCalculateAttackRedirectionChance ruleCalculateAttackRedirectionChance = Rulebook.Trigger(new RuleCalculateAttackRedirectionChance(unitEntity, Ability.Caster, Ability));
				if (ruleCalculateAttackRedirectionChance.Result <= 0)
				{
					return null;
				}
				return (ruleCalculateAttackRedirectionChance.Candidates.Count > 0) ? ruleCalculateAttackRedirectionChance.Candidates : null;
			}
		}
	}

	private OrientedPatternData GetContourCore([CanBeNull] TargetWrapper target)
	{
		if (target == null || (target.Entity == null && !Ability.CanTargetPoint))
		{
			return OrientedPatternData.Empty;
		}
		HashSet<CustomGridNodeBase> value;
		using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			ContourDeliveryHelper.CollectCoreNodesFromTarget(target.Entity, target.NearestNode, value);
			return (value.Count == 0) ? OrientedPatternData.Empty : new OrientedPatternData(value, target.NearestNode);
		}
	}

	private OrientedPatternData GetPatternData(bool hasFiringArc, Vector3 casterPosition, Vector3 casterDirection, TargetWrapper target, out bool ignoreRangesByDefault, out RuleCalculateOverpenetration overpenRule, CustomGridNodeBase overrideCasterNode = null)
	{
		ignoreRangesByDefault = false;
		overpenRule = null;
		if (hasFiringArc)
		{
			HashSet<CustomGridNodeBase> restrictedFiringArcNodes = Ability.GetRestrictedFiringArcNodes(casterPosition.GetNearestNodeXZUnwalkable(), CustomGraphHelper.GuessDirection(casterDirection));
			ignoreRangesByDefault = true;
			return new OrientedPatternData(restrictedFiringArcNodes, restrictedFiringArcNodes.FirstOrDefault());
		}
		if (Ability.IsSingleShot)
		{
			if (target != null && target.HasEntity)
			{
				overpenRule = new RuleCalculateOverpenetration(Ability.Caster, target.Entity, Ability);
				Rulebook.Trigger(overpenRule);
			}
			DamageData damageData = overpenRule?.OverpenetrationDamage;
			ReadonlyList<CustomGridNodeBase> readonlyList = ((damageData == null || !damageData.IsRicochet) ? Ability.GetSingleShotAffectedNodes(target) : ((ReadonlyList<CustomGridNodeBase>)overpenRule.GetOrCreateRicochetTargets().SelectMany((RicochetHelper.RicochetTargetData x) => x.RicochetTargetEntity.GetOccupiedNodes()).ToTempList()));
			return new OrientedPatternData(readonlyList, readonlyList.FirstOrDefault());
		}
		if (Ability.IsChainLighting())
		{
			HashSet<CustomGridNodeBase> chainLightingTargets = Ability.GetChainLightingTargets(target);
			return new OrientedPatternData(chainLightingTargets, chainLightingTargets.FirstOrDefault());
		}
		PartAbilityPredictionForAreaEffect partAbilityPredictionForAreaEffect = Ability.TryGetPatternDataFromAreaEffect();
		if (partAbilityPredictionForAreaEffect != null)
		{
			OrientedPatternData? areaEffectPatternNotFromPatternCenter = partAbilityPredictionForAreaEffect.GetAreaEffectPatternNotFromPatternCenter(Ability, target ?? ((TargetWrapper)_cachedTargetPosition), overrideCasterNode);
			ignoreRangesByDefault = areaEffectPatternNotFromPatternCenter.HasValue;
			return areaEffectPatternNotFromPatternCenter ?? OrientedPatternData.Empty;
		}
		return OrientedPatternData.Empty;
	}

	public void HandleAoEMove(Vector3 pos, AbilityData ability)
	{
	}

	public void HandleAoECancel()
	{
		_cachedCasterPosition = Vector3.zero;
		_cachedTargetPosition = Vector3.zero;
		_cachedTargetEntity = null;
		CombatHUDRenderer.Instance.RemoveAbilityAreaHUD();
	}
}
