using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.Utility;

namespace Kingmaker.UnitLogic.Abilities;

public interface IContourCoreProvider : IContourProvider
{
	void CollectContourCore(OrientedPatternData corePattern, MechanicEntity caster, [CanBeNull] TargetWrapper target, HashSet<CustomGridNodeBase> coreOut);
}
