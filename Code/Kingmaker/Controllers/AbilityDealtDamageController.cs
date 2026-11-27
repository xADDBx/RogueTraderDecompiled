using JetBrains.Annotations;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Mechanics;

namespace Kingmaker.Controllers;

public class AbilityDealtDamageController : IController, IGlobalRulebookHandler<RuleDealDamage>, IRulebookHandler<RuleDealDamage>, ISubscriber, IGlobalRulebookSubscriber
{
	[CanBeNull]
	private static AbilityExecutionContext CurrentCast => ContextData<MechanicsContext.Data>.Current?.Context?.SourceAbilityContext;

	public void OnEventAboutToTrigger(RuleDealDamage evt)
	{
	}

	public void OnEventDidTrigger(RuleDealDamage evt)
	{
		CurrentCast?.RegisterDealtDamage(evt.Target, evt.Result);
	}
}
