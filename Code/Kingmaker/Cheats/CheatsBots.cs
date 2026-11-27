using System.Linq;
using Core.Cheats;
using Kingmaker.Blueprints;
using Kingmaker.QA.Clockwork;
using UnityEngine;

namespace Kingmaker.Cheats;

internal class CheatsBots
{
	[Cheat(Name = "clockwork_start", Description = "Starts the named Clockwork autotest scenario (in the editor edit mode, boots the Start scene into play mode first).", Category = "Clockwork")]
	public static void ConsoleClockworkStart(string scenario)
	{
		if (Clockwork.IsRunning)
		{
			Clockwork.Instance.Stop();
		}
		Clockwork.Instance.Start(scenario);
	}

	[Cheat(Name = "clockwork_stop", Description = "Stops the running Clockwork scenario.", Category = "Clockwork")]
	public static void ConsoleClockworkStop()
	{
		if (Clockwork.IsRunning)
		{
			Clockwork.Instance.Stop();
		}
	}

	[Cheat(Name = "clockwork_list_scenarios", Description = "Lists all available Clockwork scenarios (and copies them to the clipboard in the editor).", Category = "Clockwork")]
	public static string ConsoleClockworkScenarioList()
	{
		return $"Available {ClockworkScenarioIndex.Instance.Instructions.Count()} Clockwork scenarios:\n\n" + string.Join("\n", ClockworkScenarioIndex.Instance.Instructions.OrderBy((string x) => x));
	}

	[Cheat(Name = "clockwork_status", Description = "Logs the current Clockwork status (running/starting/stopped/disabled).", Category = "Clockwork")]
	public static string ConsoleClockworkStatus()
	{
		string @string = PlayerPrefs.GetString("ClockworkScenario", "");
		if (Clockwork.IsRunning || Clockwork.GameIsLoadingWithScenario)
		{
			if (string.IsNullOrEmpty(@string))
			{
				Clockwork instance = Clockwork.Instance;
				return "running " + ((instance == null) ? null : SimpleBlueprintExtendAsObject.Or(instance.Scenario, null)?.ScenarioName);
			}
			return "starting " + @string;
		}
		if (!Clockwork.Enabled)
		{
			return "Clockwork is not ready or disabled.";
		}
		return "stop";
	}
}
