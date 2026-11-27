using System.Collections.Generic;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.DotNetExtensions;
using UnityEngine.Pool;

namespace Kingmaker.Controllers.Units;

public class OverwatchController : IControllerTick, IController, ITurnBasedModeHandler, ISubscriber, IUnitCommandStartHandler, ISubscriber<IMechanicEntity>, IEntityPositionChangedHandler, ISubscriber<IEntity>
{
	private readonly HashSet<BaseUnitEntity> m_TriggersUpdateList = new HashSet<BaseUnitEntity>();

	public TickType GetTickType()
	{
		return TickType.Simulation;
	}

	public void Tick()
	{
		if (!TurnController.IsInTurnBasedCombat())
		{
			m_TriggersUpdateList.Clear();
			return;
		}
		foreach (BaseUnitEntity allBaseAwakeUnit in Game.Instance.State.AllBaseAwakeUnits)
		{
			allBaseAwakeUnit.GetOptional<PartOverwatch>()?.ReconcileAimPose();
		}
		if (m_TriggersUpdateList.Empty())
		{
			return;
		}
		List<BaseUnitEntity> value;
		using (CollectionPool<List<BaseUnitEntity>, BaseUnitEntity>.Get(out value))
		{
			value.AddRange(m_TriggersUpdateList);
			m_TriggersUpdateList.Clear();
			foreach (BaseUnitEntity allBaseAwakeUnit2 in Game.Instance.State.AllBaseAwakeUnits)
			{
				foreach (BaseUnitEntity item in value)
				{
					PartOverwatch optional = allBaseAwakeUnit2.GetOptional<PartOverwatch>();
					if (optional == null)
					{
						break;
					}
					if (allBaseAwakeUnit2.IsEnemy(item) && optional.Contains(item))
					{
						optional.TryTriggerAttack(item);
					}
				}
			}
		}
	}

	public void HandleTurnBasedModeSwitched(bool isTurnBased)
	{
		if (!isTurnBased)
		{
			m_TriggersUpdateList.Clear();
		}
	}

	public void HandleUnitCommandDidStart(AbstractUnitCommand command)
	{
		if (IsTriggersOverwatch(command) && command.Executor is BaseUnitEntity item)
		{
			m_TriggersUpdateList.Add(item);
		}
	}

	public void HandleEntityPositionChanged()
	{
		if (EventInvokerExtensions.Entity is BaseUnitEntity baseUnitEntity && !baseUnitEntity.HasMechanicFeature(MechanicsFeatureType.DoNotTriggerOverwatch))
		{
			m_TriggersUpdateList.Add(baseUnitEntity);
		}
	}

	private static bool IsTriggersOverwatch(AbstractUnitCommand cmd)
	{
		AbilityData abilityData = ((cmd is UnitUseAbility unitUseAbility) ? unitUseAbility.Ability : ((!(cmd is UnitAttackOfOpportunity unitAttackOfOpportunity)) ? null : unitAttackOfOpportunity.Ability));
		if ((object)abilityData == null)
		{
			return false;
		}
		return abilityData.Blueprint.UsingInOverwatchArea == BlueprintAbility.UsingInOverwatchAreaType.WillCauseAttack;
	}
}
