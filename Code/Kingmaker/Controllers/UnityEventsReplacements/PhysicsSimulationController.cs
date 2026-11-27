using System;
using Kingmaker.Controllers.Interfaces;
using Kingmaker.Controllers.Units;
using UnityEngine;

namespace Kingmaker.Controllers.UnityEventsReplacements;

public class PhysicsSimulationController : IControllerTick, IController
{
	private static long PhysicsStepInMilliseconds => (Application.platform != RuntimePlatform.Switch2) ? 50 : (UpdatePreviousPositionController.IsAnyPlatformOrElevatorInUse ? 50 : 100);

	private static float PhysicsStepInSeconds => (float)PhysicsStepInMilliseconds * 0.001f;

	private static long PhysicsStepInTicks => PhysicsStepInMilliseconds * 10000;

	TickType IControllerTick.GetTickType()
	{
		return TickType.Simulation;
	}

	void IControllerTick.Tick()
	{
		TickInternal();
	}

	private static void TickInternal()
	{
		TimeSpan gameTime = Game.Instance.TimeController.GameTime;
		TimeSpan timeSpan = gameTime - Game.Instance.TimeController.DeltaTimeSpan;
		long num = timeSpan.Ticks / PhysicsStepInTicks;
		long num2 = gameTime.Ticks / PhysicsStepInTicks + 1;
		for (long num3 = num; num3 < num2; num3++)
		{
			TimeSpan timeSpan2 = new TimeSpan(num3 * PhysicsStepInTicks);
			if (timeSpan < timeSpan2 && timeSpan2 <= gameTime)
			{
				Physics.Simulate(PhysicsStepInSeconds);
			}
		}
	}
}
