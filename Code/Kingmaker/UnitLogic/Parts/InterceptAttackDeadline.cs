using System;
using Kingmaker.Blueprints.Root;

namespace Kingmaker.UnitLogic.Parts;

public sealed class InterceptAttackDeadline
{
	private const double MaxObservedStepSeconds = 0.5;

	private double _elapsedSeconds;

	private TimeSpan _lastSeenRealTime;

	public InterceptAttackDeadline()
	{
		_lastSeenRealTime = Game.Instance.TimeController.RealTime;
	}

	public bool IsPast()
	{
		TimeSpan realTime = Game.Instance.TimeController.RealTime;
		_elapsedSeconds += Math.Min((realTime - _lastSeenRealTime).TotalSeconds, 0.5);
		_lastSeenRealTime = realTime;
		return _elapsedSeconds > (double)Root.WH.CombatRoot.InterceptRunInTimeoutRealSeconds;
	}
}
