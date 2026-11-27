using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Properties;
using Kingmaker.Mechanics.Entities;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Interfaces;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Facts;
using Kingmaker.UnitLogic.Progression.Features;
using Kingmaker.UnitLogic.Progression.Features.Advancements;
using Kingmaker.Utility.Attributes;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[Serializable]
[AllowedOn(typeof(BlueprintFeature))]
[AllowedOn(typeof(BlueprintBuff))]
[AllowMultipleComponents]
[TypeId("735b0f7df0d179c4485cd3c8e30ca6db")]
public class RerollD100 : MechanicEntityFactComponentDelegate, IGlobalRulebookHandler<RuleRollChance>, IRulebookHandler<RuleRollChance>, ISubscriber, IGlobalRulebookSubscriber, IGlobalRulebookHandler<RulePerformAttackRoll>, IRulebookHandler<RulePerformAttackRoll>, IGlobalRulebookHandler<RulePerformSavingThrow>, IRulebookHandler<RulePerformSavingThrow>, IHashable
{
	private class ComponentData : IEntityFactComponentTransientData
	{
		public bool ShouldDoActionsOnReroll = true;

		public bool ShouldRemoveSelfAfterReroll;
	}

	private const int DefaultRerollCount = 1;

	public RestrictionCalculator Restrictions = new RestrictionCalculator();

	[SerializeField]
	[KDB("Шанс, против которого сравнивается результат реролла. На тип ролла Save не влияет — спасброск перебрасывается против своего же DC; для Save также игнорируются CanBeGreaterThanBaseChance, ModifyBaseChance и ShouldStopAfterSuccessfulReroll")]
	private PropertyCalculator m_Chance = new PropertyCalculator();

	[SerializeField]
	private bool m_CanBeGreaterThanBaseChance;

	[SerializeField]
	private bool m_ShouldStopAfterSuccessfulReroll;

	[SerializeField]
	[EnumFlagsAsButtons]
	private RollType m_RerollSuccess;

	[SerializeField]
	[EnumFlagsAsButtons]
	private RollType m_RerollFail;

	[SerializeField]
	private bool m_RerollOnlyAgainstSourceOwner;

	[SerializeField]
	[ShowIf("RollTypeIsAttribute")]
	private bool m_RerollConcreteAttribute;

	[SerializeField]
	[ShowIf("RollTypeIsSkill")]
	private bool m_RerollConcreteSkill;

	[SerializeField]
	private bool m_AllowRerollMultipleTimes;

	[SerializeField]
	[ShowIf("AllowRerollMultipleTimes")]
	private PropertyCalculator m_RerollCount = new PropertyCalculator();

	[ShowIf("CanRerollConcreteSkill")]
	public BlueprintSkillAdvancement.SkillType SkillType;

	[ShowIf("CanRerollConcreteAttribute")]
	public BlueprintAttributeAdvancement.AttributeType AttributeType;

	public bool ModifyBaseChance;

	public bool RemoveSelfAfterReroll;

	public ActionList ActionsOnReroll;

	[UsedImplicitly]
	private bool RollTypeIsSkill
	{
		get
		{
			if ((m_RerollFail & RollType.Skill) == 0)
			{
				return (m_RerollSuccess & RollType.Skill) != 0;
			}
			return true;
		}
	}

	[UsedImplicitly]
	private bool RollTypeIsAttribute
	{
		get
		{
			if ((m_RerollFail & RollType.Attribute) == 0)
			{
				return (m_RerollSuccess & RollType.Attribute) != 0;
			}
			return true;
		}
	}

	private bool CanRerollConcreteAttribute
	{
		get
		{
			if (m_RerollConcreteAttribute)
			{
				return RollTypeIsAttribute;
			}
			return false;
		}
	}

	private bool CanRerollConcreteSkill
	{
		get
		{
			if (m_RerollConcreteSkill)
			{
				return RollTypeIsSkill;
			}
			return false;
		}
	}

	private bool AllowRerollMultipleTimes => m_AllowRerollMultipleTimes;

	private bool ShouldStopAfterSuccessfulReroll => m_ShouldStopAfterSuccessfulReroll;

	public void OnEventAboutToTrigger(RuleRollChance evt)
	{
		if (!IsEventCorrect(evt))
		{
			return;
		}
		if (!ShouldStopAfterSuccessfulReroll)
		{
			RequestTransientData<ComponentData>().ShouldDoActionsOnReroll = true;
		}
		int num = m_Chance.GetValue(MakeContext(evt));
		if (ModifyBaseChance)
		{
			num = evt.Chance + num;
		}
		if (!m_CanBeGreaterThanBaseChance)
		{
			num = Math.Min(num, evt.Chance);
		}
		if (num <= 0 || !evt.RollTypeValue.HasValue)
		{
			return;
		}
		int rerollCount = GetRerollCount(evt);
		if (rerollCount > 0)
		{
			if ((m_RerollSuccess & evt.RollTypeValue) != 0)
			{
				evt.AddRerollSuccess(num, rerollCount, base.Fact);
			}
			if ((m_RerollFail & evt.RollTypeValue) != 0)
			{
				evt.AddRerollFail(num, rerollCount, base.Fact);
			}
			if (RemoveSelfAfterReroll)
			{
				RequestTransientData<ComponentData>().ShouldRemoveSelfAfterReroll = true;
			}
		}
	}

	public void OnEventDidTrigger(RuleRollChance evt)
	{
		if (!IsEventCorrect(evt) || evt.Chance <= 0)
		{
			return;
		}
		ComponentData componentData = RequestTransientData<ComponentData>();
		if (componentData.ShouldDoActionsOnReroll)
		{
			ActionList actionsOnReroll = ActionsOnReroll;
			if (actionsOnReroll != null && actionsOnReroll.HasActions && evt.RollHistory.Count > 1)
			{
				base.Fact.RunActionInContext(ActionsOnReroll, base.Owner.ToITargetWrapper());
				componentData.ShouldDoActionsOnReroll = ((m_RerollSuccess & evt.RollTypeValue) == 0 || evt.Success) && ((m_RerollFail & evt.RollTypeValue) == 0 || !evt.Success);
			}
		}
		if (componentData.ShouldRemoveSelfAfterReroll)
		{
			base.Fact.Detach();
		}
	}

	private bool IsEventCorrect(RuleRollChance evt)
	{
		if (evt.Initiator != base.Owner)
		{
			return false;
		}
		if (!evt.RollTypeValue.HasValue)
		{
			return false;
		}
		if (m_RerollOnlyAgainstSourceOwner && base.Fact.Sources.All((EntityFactSource x) => x.Fact?.Owner != evt.AttackInitiator as MechanicEntity))
		{
			return false;
		}
		if (evt.IsResultOverriden)
		{
			return false;
		}
		if (RollTypeIsAttribute && evt.AttributeType != AttributeType && ((uint?)evt.RollTypeValue & 0x10u) != 0 && m_RerollConcreteAttribute)
		{
			return false;
		}
		if (RollTypeIsSkill && evt.SkillType != SkillType && ((uint?)evt.RollTypeValue & 8u) != 0 && m_RerollConcreteSkill)
		{
			return false;
		}
		if (!Restrictions.IsPassed(base.Fact, evt, evt.Reason.Ability))
		{
			return false;
		}
		return true;
	}

	public void OnEventAboutToTrigger(RulePerformSavingThrow evt)
	{
		if (IsEventCorrect(evt))
		{
			int rerollCount = GetRerollCount(evt);
			if ((m_RerollSuccess & RollType.Save) != 0)
			{
				evt.AddRerollOnSuccess(rerollCount, base.Fact);
			}
			if ((m_RerollFail & RollType.Save) != 0)
			{
				evt.AddRerollOnFail(rerollCount, base.Fact);
			}
		}
	}

	public void OnEventDidTrigger(RulePerformSavingThrow evt)
	{
		List<RerollData> rerolls = evt.D100.Rerolls;
		if (rerolls != null && rerolls.Any((RerollData x) => x.Source == base.Fact))
		{
			ActionList actionsOnReroll = ActionsOnReroll;
			if (actionsOnReroll != null && actionsOnReroll.HasActions)
			{
				base.Fact.RunActionInContext(ActionsOnReroll, base.Owner.ToITargetWrapper());
			}
			if (RemoveSelfAfterReroll)
			{
				base.Fact.Detach();
			}
		}
	}

	private bool IsEventCorrect(RulePerformSavingThrow evt)
	{
		if (((m_RerollSuccess | m_RerollFail) & RollType.Save) == 0)
		{
			return false;
		}
		if (evt.Initiator != base.Owner)
		{
			return false;
		}
		if (m_RerollOnlyAgainstSourceOwner && base.Fact.Sources.All((EntityFactSource x) => x.Fact?.Owner != evt.GetRuleTarget() as MechanicEntity))
		{
			return false;
		}
		return Restrictions.IsPassed(base.Fact, evt, evt.Reason.Ability);
	}

	public void OnEventAboutToTrigger(RulePerformAttackRoll evt)
	{
	}

	public void OnEventDidTrigger(RulePerformAttackRoll evt)
	{
		RequestTransientData<ComponentData>().ShouldDoActionsOnReroll = true;
	}

	private int GetRerollCount(RulebookEvent evt)
	{
		if (!m_AllowRerollMultipleTimes)
		{
			return 1;
		}
		return m_RerollCount.GetValue(MakeContext(evt));
	}

	private PropertyContext MakeContext(RulebookEvent evt)
	{
		return new PropertyContext(evt.ConcreteInitiator, base.Fact, evt.ConcreteInitiator, null, evt);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
