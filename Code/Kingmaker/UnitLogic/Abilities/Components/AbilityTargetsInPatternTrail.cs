using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Properties;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.PatternAttack;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Groups;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Utility.Attributes;
using Kingmaker.View;
using Kingmaker.View.Covers;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components;

[TypeId("ac023e5fb28349e2b8f0c2f50eea3d6a")]
public class AbilityTargetsInPatternTrail : AbilitySelectTarget, IAbilityAoEPatternProvider
{
	[SerializeField]
	private AbilityAoEPatternSettings m_PatternSettings;

	[SerializeField]
	private bool m_IncludeDead;

	[SerializeField]
	private bool m_IncludeCaster;

	[SerializeField]
	private bool m_IncludeNonUnitTargets;

	[SerializeField]
	private bool m_OnlyNearestTarget;

	[SerializeField]
	private BlueprintProjectileReference m_Projectile;

	[SerializeField]
	private ConditionsChecker m_Condition;

	[SerializeField]
	private bool m_CheckNumberOfTargets;

	[SerializeField]
	[ShowIf("m_CheckNumberOfTargets")]
	private PropertyCalculator m_NumberOfTargets;

	public bool IsIgnoreLos => m_PatternSettings.IsIgnoreLos;

	public bool UseMeleeLos => m_PatternSettings.UseMeleeLos;

	public bool IsIgnoreLevelDifference => m_PatternSettings.IsIgnoreLevelDifference;

	public int PatternAngle => m_PatternSettings.PatternAngle;

	public bool CalculateAttackFromPatternCentre => m_PatternSettings.CalculateAttackFromPatternCentre;

	public bool ExcludeUnwalkable => false;

	public TargetType Targets => m_PatternSettings.Targets;

	public override bool IncludesNonUnitTargets
	{
		get
		{
			if (m_IncludeNonUnitTargets)
			{
				return Targets != TargetType.Ally;
			}
			return false;
		}
	}

	public AoEPattern Pattern => m_PatternSettings.Pattern;

	public void OverridePattern(AoEPattern pattern)
	{
		m_PatternSettings.OverridePattern(pattern);
	}

	public OrientedPatternData GetOrientedPattern(IAbilityDataProviderForPattern ability, CustomGridNodeBase casterNode, CustomGridNodeBase targetNode, bool coveredTargetsOnly = false)
	{
		return m_PatternSettings.GetOrientedPattern(ability, casterNode, targetNode, coveredTargetsOnly);
	}

	public override IEnumerable<TargetWrapper> Select(AbilityExecutionContext context, TargetWrapper anchor)
	{
		MechanicEntity caster = context.Caster;
		CustomGridNodeBase targetNode = (CustomGridNodeBase)ObstacleAnalyzer.GetNearestNode(anchor.Point).node;
		Vector3 position = caster.Position;
		CustomGridNodeBase casterNode = (CustomGridNodeBase)ObstacleAnalyzer.GetNearestNode(position).node;
		AbilityAoEPatternSettings patternSettings = m_PatternSettings;
		PartAbilityPatternSettings abilityPatternSettingsOptional = caster.GetAbilityPatternSettingsOptional();
		_ = Pattern;
		if (abilityPatternSettingsOptional != null)
		{
			foreach (var item in abilityPatternSettingsOptional.m_OverrideRadius)
			{
				using (item.Runtime.RequestEventContext())
				{
					AoEPattern pattern2 = item.Component.OverrideRadius(context.Ability, Pattern);
					patternSettings.OverridePattern(pattern2);
				}
			}
		}
		OrientedPatternData pattern = GetOrientedPattern(context.Ability, casterNode, targetNode);
		PropertyContext context2 = new PropertyContext(caster, null, null, context, null, context.Ability);
		int numberOfTargets = (m_CheckNumberOfTargets ? m_NumberOfTargets.GetValue(context2) : int.MaxValue);
		if (m_OnlyNearestTarget)
		{
			MechanicEntity mechanicEntity = null;
			float num = float.MaxValue;
			foreach (MechanicEntity mechanicEntity2 in Game.Instance.State.MechanicEntities)
			{
				if (WouldSelect(mechanicEntity2))
				{
					float sqrMagnitude = (mechanicEntity2.Position - caster.Position).sqrMagnitude;
					if (sqrMagnitude < num)
					{
						num = sqrMagnitude;
						mechanicEntity = mechanicEntity2;
					}
				}
			}
			if (mechanicEntity != null)
			{
				LaunchProjectile(mechanicEntity);
				yield return new TargetWrapper(mechanicEntity);
			}
			yield break;
		}
		foreach (MechanicEntity mechanicEntity3 in Game.Instance.State.MechanicEntities)
		{
			if (WouldSelect(mechanicEntity3))
			{
				LaunchProjectile(mechanicEntity3);
				yield return new TargetWrapper(mechanicEntity3);
				numberOfTargets--;
				if (numberOfTargets <= 0)
				{
					break;
				}
			}
		}
		void LaunchProjectile(MechanicEntity entity)
		{
			if (m_Projectile != null)
			{
				new ProjectileLauncher(m_Projectile.Get(), anchor, entity).Ability(context.Ability).Launch();
			}
		}
		bool WouldSelect(MechanicEntity entity)
		{
			if (!(entity is BaseUnitEntity) && (!m_IncludeNonUnitTargets || !entity.IsIntactDestructible()))
			{
				return false;
			}
			if (!m_IncludeDead && entity != null && entity.IsDeadOrUnconscious)
			{
				return false;
			}
			if (entity == context.Caster && !m_IncludeCaster)
			{
				return false;
			}
			if ((entity != context.Caster || !m_IncludeCaster) && entity.IsUntargetableFor(caster))
			{
				return false;
			}
			if (!AoEPatternHelper.WouldTargetEntity(pattern, entity))
			{
				return false;
			}
			if (Targets != TargetType.Any)
			{
				PartCombatGroup combatGroupOptional = entity.GetCombatGroupOptional();
				TargetType targets = Targets;
				if (targets != 0)
				{
					if (targets == TargetType.Ally && (combatGroupOptional == null || !combatGroupOptional.IsAlly(caster)))
					{
						goto IL_00c1;
					}
				}
				else if (combatGroupOptional != null && !combatGroupOptional.IsEnemy(caster))
				{
					goto IL_00c1;
				}
			}
			if (m_Condition.HasConditions)
			{
				using (context.GetDataScope(entity.ToITargetWrapper()))
				{
					if (!m_Condition.Check())
					{
						return false;
					}
				}
			}
			if (!IsIgnoreLos)
			{
				CustomGridNodeBase applicationNode = context.Pattern.ApplicationNode;
				if (LosCalculations.GetWarhammerLos(applicationNode.Walkable ? applicationNode.Vector3Position : casterNode.Vector3Position, context.Caster.SizeRect, entity).CoverType == LosCalculations.CoverType.Invisible)
				{
					return false;
				}
			}
			return true;
			IL_00c1:
			return false;
		}
	}
}
