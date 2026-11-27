using Kingmaker.UnitLogic.Abilities;

namespace Kingmaker.AI.BehaviourTrees.Nodes;

public class KeepReferenceAbility : Decorator
{
	private bool _referenceAbilityCaptured;

	private AbilityData _referenceAbility;

	public KeepReferenceAbility(BehaviourTreeNode node)
		: base(node)
	{
	}

	public KeepReferenceAbility(string debugDescription, BehaviourTreeNode node)
		: base(debugDescription, node)
	{
	}

	protected override void InitInternal()
	{
		base.InitInternal();
		_referenceAbilityCaptured = false;
		_referenceAbility = null;
	}

	protected override Status TickInternal(Blackboard blackboard)
	{
		DecisionContext decisionContext = blackboard.DecisionContext;
		if (!_referenceAbilityCaptured)
		{
			_referenceAbility = decisionContext.Ability;
			_referenceAbilityCaptured = true;
		}
		Status status = base.Child.Tick(blackboard);
		if (status == Status.Running)
		{
			return status;
		}
		_referenceAbilityCaptured = false;
		if (status == Status.Failure)
		{
			decisionContext.Ability = _referenceAbility;
		}
		return status;
	}
}
