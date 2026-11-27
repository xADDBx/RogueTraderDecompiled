using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.Utility;

namespace Kingmaker.AI.TargetSelectors.CustomSelectors;

public class BladeDanceTargetSelector : AbilityTargetSelector
{
	private const int DefaultMustHitTargetsCount = 1;

	private readonly AbilityCustomBladeDance _bladeDance;

	private int MustHitTargetsCount => AbilityInfo.settings?.MustHitTargetsCount ?? 1;

	public BladeDanceTargetSelector(AbilityInfo abilityInfo)
		: base(abilityInfo)
	{
		_bladeDance = abilityInfo.ability.Blueprint.GetComponent<AbilityCustomBladeDance>();
	}

	public static bool CanSelectTargetFor([CanBeNull] AbilityData ability)
	{
		return ability?.Blueprint.GetComponent<AbilityCustomBladeDance>() != null;
	}

	public override bool HasPossibleTarget(DecisionContext context, CustomGridNodeBase casterNode)
	{
		int num = 0;
		foreach (TargetInfo hatedTarget in context.HatedTargets)
		{
			if (IsAffectedFromNode(casterNode, hatedTarget))
			{
				num++;
				if (num >= MustHitTargetsCount)
				{
					return true;
				}
			}
		}
		return false;
	}

	public override TargetWrapper SelectTarget(DecisionContext context, CustomGridNodeBase casterNode)
	{
		base.AffectedTargets.Clear();
		base.SelectedTarget = null;
		foreach (TargetInfo hatedTarget in context.HatedTargets)
		{
			if (IsAffectedFromNode(casterNode, hatedTarget))
			{
				base.AffectedTargets.Add(new AffectedTarget(hatedTarget.Entity));
			}
		}
		if (base.AffectedTargets.Count < MustHitTargetsCount)
		{
			base.AffectedTargets.Clear();
			return null;
		}
		base.SelectedTarget = new TargetWrapper(AbilityInfo.Caster);
		return base.SelectedTarget;
	}

	private bool IsAffectedFromNode(CustomGridNodeBase casterNode, TargetInfo target)
	{
		if (!(target.Entity is BaseUnitEntity unit) || !IsValidTarget(target.Entity) || !IsTargetCounts(target.Entity))
		{
			return false;
		}
		return AbilityCustomBladeDance.CheckUnitTargetable(AbilityInfo.Caster, casterNode.Vector3Position, unit, _bladeDance.TargetOnlyEnemies);
	}
}
