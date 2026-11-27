using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities;

public interface IDamagePredictingAction
{
	[CanBeNull]
	DamagePredictionData GetDamagePrediction([NotNull] AbilityExecutionContext context, [CanBeNull] MechanicEntity target, Vector3 casterPosition);
}
