using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Properties;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Facts;
using Owlcat.QA.Validation;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[Serializable]
[AllowMultipleComponents]
[TypeId("dba9dbd41a904614809881497ddebe3b")]
public abstract class AbilityLifecycleTrigger : MechanicEntityFactComponentDelegate, IHashable
{
	private class TransientData : IEntityFactComponentTransientData
	{
		public AbilityExecutionContext ClaimedCast;
	}

	public PropertyCalculator Condition;

	public ActionList StartActions;

	public ActionList EndActions;

	[SerializeField]
	[ValidateNoNullEntries]
	private BlueprintMechanicEntityFact.Reference[] m_Facts = new BlueprintMechanicEntityFact.Reference[0];

	public ReferenceArrayProxy<BlueprintMechanicEntityFact> Facts
	{
		get
		{
			BlueprintReference<BlueprintMechanicEntityFact>[] facts = m_Facts;
			return facts;
		}
	}

	protected void RunStartActions(AbilityExecutionContext context)
	{
		if (!CheckCondition(context))
		{
			return;
		}
		base.Fact.MaybeContext?.Recalculate();
		TransientData transientData = RequestTransientData<TransientData>();
		if (context.ParentCast == null)
		{
			AbilityExecutionContext claimedCast = transientData.ClaimedCast;
			if (claimedCast == null || !claimedCast.HasLiveSubCasts)
			{
				transientData.ClaimedCast = context;
			}
		}
		foreach (BlueprintMechanicEntityFact fact in Facts)
		{
			base.Owner.AddFact(fact, base.Fact.MaybeContext)?.AddSource(base.Fact, this);
		}
		base.Fact.RunActionInContext(StartActions);
	}

	protected void RunEndActions(AbilityExecutionContext context)
	{
		TransientData transientData = RequestTransientData<TransientData>();
		bool num = transientData.ClaimedCast == context && context.HasSubCasts;
		if (transientData.ClaimedCast == context)
		{
			transientData.ClaimedCast = null;
		}
		RemoveAllFactsOriginatedFromThisComponent(base.Owner);
		if (num || !Condition.Any || CheckCondition(context))
		{
			base.Fact.MaybeContext?.Recalculate();
			base.Fact.RunActionInContext(EndActions);
		}
	}

	protected override void OnDeactivate()
	{
		RemoveAllFactsOriginatedFromThisComponent(base.Owner);
	}

	protected bool IsCoveredByParentCast(AbilityExecutionContext context)
	{
		AbilityExecutionContext parentCast = context.ParentCast;
		if (parentCast != null)
		{
			if (RequestTransientData<TransientData>().ClaimedCast != parentCast && !Condition.Empty)
			{
				return CheckCondition(parentCast);
			}
			return true;
		}
		return false;
	}

	private bool CheckCondition(AbilityExecutionContext context)
	{
		if (base.Fact.Blueprint is BlueprintAbility blueprintAbility && blueprintAbility != context.Ability.Blueprint)
		{
			return false;
		}
		PropertyContext context2 = new PropertyContext(base.Owner, base.Fact, context.MainTarget.Entity, base.Fact.MaybeContext, null, context.Ability);
		return Condition.GetValue(context2) != 0;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
