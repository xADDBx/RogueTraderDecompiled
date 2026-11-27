using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Commands.Base;

namespace Kingmaker.Controllers.Units;

public readonly struct ForcedMoveResult
{
	[NotNull]
	public readonly BaseUnitEntity Unit;

	[NotNull]
	public readonly CustomGridNodeBase Destination;

	[NotNull]
	public readonly UnitCommandHandle Command;

	public ForcedMoveResult([NotNull] BaseUnitEntity unit, [NotNull] CustomGridNodeBase destination, [NotNull] UnitCommandHandle command)
	{
		Unit = unit;
		Destination = destination;
		Command = command;
	}
}
