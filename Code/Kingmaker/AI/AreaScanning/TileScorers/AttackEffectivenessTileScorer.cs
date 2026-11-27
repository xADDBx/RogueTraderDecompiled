using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.AI.AreaScanning.Scoring;
using Kingmaker.AI.Learning;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View.Covers;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;

namespace Kingmaker.AI.AreaScanning.TileScorers;

public class AttackEffectivenessTileScorer : ProtectionTileScorer
{
	private static readonly float[] fireCoverValues = new float[4] { 1f, 0.02f, 0.0004f, 0f };

	private Dictionary<CustomGridNodeBase, List<AffectedTarget>> _affectedTargetsCache = new Dictionary<CustomGridNodeBase, List<AffectedTarget>>();

	private readonly AbilityInfo _abilityOverrideForScore;

	private UnitDataStorage AiCollectedDataStorage => Game.Instance.Player.AiCollectedDataStorage;

	public IReadOnlyDictionary<CustomGridNodeBase, List<AffectedTarget>> ScoredTiles => _affectedTargetsCache;

	public AttackEffectivenessTileScorer()
	{
	}

	public AttackEffectivenessTileScorer(AbilityInfo abilityOverrideForScore)
	{
		_abilityOverrideForScore = abilityOverrideForScore;
	}

	public ScoreSet CalculateAttackScore(DecisionContext context, AbilityInfo abilityInfo, MechanicEntity target, int distance, LosCalculations.CoverType los)
	{
		ScoreSet result = default(ScoreSet);
		result.Set(ScoreType.EnemyCoverScore, new Score(fireCoverValues[(int)los]));
		result.Set(ScoreType.EffectiveDistanceScore, new Score((distance <= abilityInfo.effectiveRange) ? 1f : 0f));
		result.Set(ScoreType.EnemyThreatScore, CalculateEnemyTargetThreatScore(context, target));
		result.Set(ScoreType.PriorityScore, new Score(context.Unit.Brain.GetTargetPriority(abilityInfo.ability, target)));
		PartHealth healthOptional = target.GetHealthOptional();
		result.Set(ScoreType.EnemyHPLeftScore, new Score((healthOptional != null) ? (1f / (float)healthOptional.HitPointsLeft) : 0f));
		result.Set(ScoreType.ClosinessScore, new Score((float)(abilityInfo.maxRange - distance) / (float)abilityInfo.maxRange));
		return result;
	}

	public override GraphNode GetHighestScoreNode(DecisionContext context, List<CustomGridNodeBase> nodes, ScoreOrder scoreOrder = null)
	{
		AbilityInfo abilityInfo = GetAbilityInfo(context);
		if (abilityInfo == null)
		{
			if (scoreOrder != null && scoreOrder.Order.First() == ScoreType.BodyGuardScore)
			{
				List<CustomGridNodeBase> list = TempList.Get<CustomGridNodeBase>();
				list.AddRange(nodes);
				ScoreOrder scoreOrder2 = new ScoreOrder();
				foreach (object value in Enum.GetValues(typeof(ScoreType)))
				{
					scoreOrder2.SetFactor((ScoreType)value, ScoreFactor.Ignored);
				}
				scoreOrder2.SetFactor(ScoreType.BodyGuardScore, ScoreFactor.Default);
				return base.GetHighestScoreNode(context, list, scoreOrder2);
			}
			return null;
		}
		List<CustomGridNodeBase> list2 = TempList.Get<CustomGridNodeBase>();
		if (scoreOrder == null || scoreOrder.Order.First() != ScoreType.BodyGuardScore)
		{
			AbilityTargetSelector targetSelector = abilityInfo.GetAbilityTargetSelector();
			list2.AddRange(nodes.Where((CustomGridNodeBase n) => targetSelector.HasPossibleTarget(context, n)));
		}
		else
		{
			list2.AddRange(nodes);
		}
		_affectedTargetsCache.Clear();
		return base.GetHighestScoreNode(context, list2, scoreOrder);
	}

	public float GetTargetWeight(DecisionContext context, AffectedTarget target)
	{
		float num = (float)target.DamagePercent / 100f;
		BaseUnitEntity unit = context.Unit;
		AbilityInfo abilityInfo = GetAbilityInfo(context);
		bool flag = abilityInfo != null && abilityInfo.aoeIntendedTargets == TargetType.Ally;
		float hitUnintendedTargetPenalty = unit.Brain.HitUnintendedTargetPenalty;
		if (target.Entity == unit)
		{
			return 0f;
		}
		if (unit.CombatGroup.IsEnemy(target.Entity) || unit.Brain.IsTraitor)
		{
			return (flag ? (0f - hitUnintendedTargetPenalty) : 1f) * num;
		}
		if (unit.CombatGroup.IsAlly(target.Entity))
		{
			return (flag ? 1f : (0f - hitUnintendedTargetPenalty)) * num;
		}
		return 0f;
	}

	protected override AbilityInfo GetAbilityInfo(DecisionContext context)
	{
		return _abilityOverrideForScore ?? context.AbilityInfo;
	}

	private List<AffectedTarget> GetTargets(DecisionContext context, CustomGridNodeBase node)
	{
		if (!_affectedTargetsCache.TryGetValue(node, out var value))
		{
			AbilityInfo abilityInfo = GetAbilityInfo(context);
			AbilityTargetSelector abilityTargetSelector = abilityInfo.GetAbilityTargetSelector();
			TargetWrapper targetWrapper = abilityTargetSelector.SelectTarget(context, node);
			value = new List<AffectedTarget>(abilityTargetSelector.AffectedTargets);
			if (value.Count == 0 && targetWrapper?.Entity != null)
			{
				value.Add(new AffectedTarget(targetWrapper.Entity));
			}
			if (value.Count > 0)
			{
				List<TargetInfo> availableTargets = context.GetAvailableTargets(abilityInfo.ability);
				value = value.Where((AffectedTarget t) => availableTargets.Contains((TargetInfo u) => u.Entity == t.Entity)).ToList();
			}
			_affectedTargetsCache[node] = value;
		}
		return value;
	}

	protected override Score CalculateEnemyCoverScore(DecisionContext context, CustomGridNodeBase node)
	{
		Score result = new Score(default(float));
		AbilityData abilityData = GetAbilityInfo(context)?.ability;
		foreach (AffectedTarget target in GetTargets(context, node))
		{
			MechanicEntity entity = target.Entity;
			LosCalculations.CoverType coverType = LosCalculations.CoverType.None;
			if (abilityData != null && abilityData.NeedLoS)
			{
				CustomGridNodeBase end = (CustomGridNodeBase)(GraphNode)entity.CurrentNode;
				coverType = LosCalculations.GetWarhammerLos(LosCalculations.GetBestShootingNode(node, context.Unit.SizeRect, end, entity.SizeRect), context.Unit.SizeRect, end, entity.SizeRect);
			}
			result += new Score(fireCoverValues[(int)coverType] * GetTargetWeight(context, target));
		}
		return result;
	}

	protected override Score CalculateEffectiveDistanceScore(DecisionContext context, CustomGridNodeBase node)
	{
		Score result = new Score(default(float));
		AbilityInfo abilityInfo = GetAbilityInfo(context);
		foreach (AffectedTarget target in GetTargets(context, node))
		{
			int num = target.Entity.DistanceToInCells(node.Vector3Position);
			result += new Score(((num <= abilityInfo.effectiveRange) ? 1f : 0f) * GetTargetWeight(context, target));
		}
		return result;
	}

	protected override Score CalculateEnemyThreatScore(DecisionContext context, CustomGridNodeBase node)
	{
		Score result = new Score(default(float));
		foreach (AffectedTarget target in GetTargets(context, node))
		{
			result += new Score(CalculateEnemyTargetThreatValue(context, target.Entity) * GetTargetWeight(context, target));
		}
		return result;
	}

	protected override Score CalculatePriorityScore(DecisionContext context, CustomGridNodeBase node)
	{
		Score result = new Score(default(float));
		foreach (AffectedTarget target in GetTargets(context, node))
		{
			result += new Score(context.GetTargetPriority(target.Entity) * GetTargetWeight(context, target));
		}
		return result;
	}

	protected override Score CalculateEnemyHPLeftScore(DecisionContext context, CustomGridNodeBase node)
	{
		Score result = new Score(default(float));
		foreach (AffectedTarget target in GetTargets(context, node))
		{
			PartHealth healthOptional = target.Entity.GetHealthOptional();
			result += new Score(((healthOptional != null) ? (1f / (float)healthOptional.HitPointsLeft) : 0f) * GetTargetWeight(context, target));
		}
		return result;
	}

	protected override Score CalculateClosinessScore(DecisionContext context, CustomGridNodeBase node)
	{
		Score result = new Score(default(float));
		AbilityInfo abilityInfo = GetAbilityInfo(context);
		if (abilityInfo.maxRange == 0)
		{
			return result;
		}
		foreach (AffectedTarget target in GetTargets(context, node))
		{
			int num = target.Entity.DistanceToInCells(node.Vector3Position);
			result += new Score((float)(abilityInfo.maxRange - num) / (float)abilityInfo.maxRange * GetTargetWeight(context, target));
		}
		return result;
	}

	protected override Score CalculateBodyGuardScore(DecisionContext context, CustomGridNodeBase node)
	{
		UnitPartBodyGuard optional = context.Unit.GetOptional<UnitPartBodyGuard>();
		if (optional == null || optional.Defendant == null || optional.Defendant.IsDeadOrUnconscious)
		{
			return default(Score);
		}
		float num = optional.Defendant.DistanceToInCells(node.Vector3Position);
		return new Score((num == 0f) ? 2f : (1f / num));
	}

	private Score CalculateEnemyTargetThreatScore(DecisionContext context, MechanicEntity entity)
	{
		return new Score(CalculateEnemyTargetThreatValue(context, entity));
	}

	private float CalculateEnemyTargetThreatValue(DecisionContext context, MechanicEntity entity)
	{
		float result = 0f;
		if (!(entity is BaseUnitEntity baseUnitEntity))
		{
			return result;
		}
		int threatRange = AiCollectedDataStorage[baseUnitEntity].AttackDataCollection.GetThreatRange();
		float actionPointsBlue = baseUnitEntity.CombatState.ActionPointsBlue;
		int num = context.Unit.DistanceToInCells(baseUnitEntity);
		if (num <= threatRange)
		{
			result = 1f;
		}
		else if ((float)num <= (float)threatRange + actionPointsBlue)
		{
			result = 0.5f;
		}
		return result;
	}
}
