using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.Utility.Attributes;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Buffs;

[Serializable]
[TypeId("b49bc383429646038f5e6fecbf48f708")]
public class ReplaceUnitTransition : UnitBuffComponentDelegate, IHashable
{
	[SerializeField]
	private BlueprintUnit.Reference m_TargetUnit;

	[SerializeField]
	private UnitReplacementPolicy m_OriginalUnitPolicy;

	public bool DoNotShareFaction;

	public bool DoNotShareCombatGroup;

	[HideIf("DoNotShareCombatGroup")]
	public bool GetCombatGroupIdFromEvaluator;

	[ShowIf("GetCombatGroupIdFromEvaluator")]
	[SerializeReference]
	public StringEvaluator CombatGroupIdEvaluator;

	public bool DoNotShareSummonPools;

	public Polymorph.VisualTransitionSettings VisualSettings;

	public BlueprintUnit TargetUnit => m_TargetUnit;

	protected override void OnActivate()
	{
		BaseUnitEntity owner = base.Owner;
		UnitReplacementSettings settings = BuildReplacementSettings();
		UnitHelper.ReplaceUnit(owner, in settings);
		base.Owner.Facts.Remove(base.Fact);
	}

	private UnitReplacementSettings BuildReplacementSettings()
	{
		bool flag = !DoNotShareCombatGroup;
		string text = null;
		if (flag && GetCombatGroupIdFromEvaluator)
		{
			text = CombatGroupIdEvaluator.GetValue();
			if (string.IsNullOrEmpty(text))
			{
				PFLog.Default.Error($"String Evaluator of {this} cant find CombatGroupId");
				flag = false;
			}
		}
		UnitReplacementSettings result = default(UnitReplacementSettings);
		result.TargetUnit = TargetUnit;
		result.Policy = m_OriginalUnitPolicy;
		result.DoNotShareFaction = DoNotShareFaction;
		result.DoNotShareCombatGroup = !flag;
		result.CombatGroupId = text;
		result.DoNotShareSummonPools = DoNotShareSummonPools;
		result.VisualSettings = VisualSettings;
		return result;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
