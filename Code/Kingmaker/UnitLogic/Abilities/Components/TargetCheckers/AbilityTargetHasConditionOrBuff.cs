using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Blueprints.Root;
using Kingmaker.Localization;
using Kingmaker.UI.Common;
using Kingmaker.UI.Models.Log.GameLogCntxt;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.Utility;
using UnityEngine;
using UnityEngine.Serialization;

namespace Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;

[TypeId("2c17e0f060c2e1c46aa4cb7f9fa860df")]
public class AbilityTargetHasConditionOrBuff : BlueprintComponent, IAbilityTargetRestriction
{
	public bool Not;

	public UnitCondition Condition;

	[SerializeField]
	[FormerlySerializedAs("Buffs")]
	private BlueprintBuffReference[] m_Buffs;

	public bool BuffFromCaster;

	public ReferenceArrayProxy<BlueprintBuff> Buffs
	{
		get
		{
			BlueprintReference<BlueprintBuff>[] buffs = m_Buffs;
			return buffs;
		}
	}

	public bool IsTargetRestrictionPassed(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		if (target.Entity == null)
		{
			return false;
		}
		bool flag = false;
		flag = ((!BuffFromCaster) ? Buffs.Any((BlueprintBuff p) => target.Entity.Buffs.Contains(p)) : Buffs.Any((BlueprintBuff p) => target.Entity.Buffs.Contains(p) && target.Entity.Buffs.Get(p)?.Context.MaybeCaster == ability.Caster));
		bool flag2 = target.Entity.HasCondition(Condition) || flag;
		if (!(!Not && flag2))
		{
			if (Not)
			{
				return !flag2;
			}
			return false;
		}
		return true;
	}

	public string GetAbilityTargetRestrictionUIText(AbilityData ability, TargetWrapper target, Vector3 casterPosition)
	{
		LocalizedString obj = (Not ? BlueprintRoot.Instance.LocalizedTexts.Reasons.TargetHasConditionOrBuff : BlueprintRoot.Instance.LocalizedTexts.Reasons.TargetHasNoConditionAndBuff);
		List<string> list = new List<string>();
		if (Condition != 0)
		{
			string conditionText = UIUtilityTexts.GetConditionText(Condition);
			if (!string.IsNullOrEmpty(conditionText))
			{
				list.Add(conditionText);
			}
		}
		list.AddRange(Buffs.Select((BlueprintBuff b) => b.Name));
		string text = UIUtilityTexts.JoinLocalized(list);
		return obj.ToString(delegate
		{
			GameLogContext.Text = text;
		});
	}
}
