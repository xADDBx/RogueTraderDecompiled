using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands.Base;

namespace Kingmaker.UnitLogic.Parts;

public sealed class InterceptAttackRecord
{
	public readonly AbstractUnitCommand EnemyCmd;

	public readonly AbilityData Ability;

	public readonly BaseUnitEntity Attacker;

	public readonly BaseUnitEntity Ally;

	public readonly CustomGridNodeBase InterceptNode;

	public readonly bool DisplacesAlly;

	public readonly bool RetargetOwner;

	[CanBeNull]
	public readonly HashSet<CustomGridNodeBase> PatternNodes;

	public readonly float AllyPushSeconds;

	public bool RetargetDone;

	public bool AimOwed
	{
		get
		{
			if (RetargetOwner)
			{
				return !RetargetDone;
			}
			return false;
		}
	}

	public InterceptAttackRecord(AbstractUnitCommand enemyCmd, AbilityData ability, BaseUnitEntity attacker, BaseUnitEntity ally, CustomGridNodeBase interceptNode, bool displacesAlly, bool retargetOwner = true, [CanBeNull] HashSet<CustomGridNodeBase> patternNodes = null, float allyPushSeconds = 0f)
	{
		EnemyCmd = enemyCmd;
		Ability = ability;
		Attacker = attacker;
		Ally = ally;
		InterceptNode = interceptNode;
		DisplacesAlly = displacesAlly;
		RetargetOwner = retargetOwner;
		PatternNodes = patternNodes;
		AllyPushSeconds = allyPushSeconds;
	}
}
