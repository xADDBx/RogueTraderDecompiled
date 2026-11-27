using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.Utility;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities;

public interface IContourCellsProvider : IContourProvider
{
	void CollectContourCells(MechanicEntity caster, Vector3 casterPosition, [CanBeNull] AbilityData ability, [CanBeNull] TargetWrapper target, List<CustomGridNodeBase> cellsOut, List<TargetWrapper> targetsOut);
}
