using System.Linq;
using Core.Cheats;
using Kingmaker.AreaLogic.Cutscenes;

namespace Kingmaker.Cheats;

internal static class CheatsCutscenes
{
	[Cheat(Name = "stop_cutscene", Description = "Stops all running instances of the given cutscene.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void StopCutscenes(Cutscene cutscene)
	{
		foreach (CutscenePlayerData item in Game.Instance.State.Cutscenes.Where((CutscenePlayerData p) => p.Cutscene == cutscene))
		{
			item.Stop();
		}
	}

	[Cheat(Name = "play_cutscene", Description = "Plays the given cutscene.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void PlayCutscene(Cutscene cutscene)
	{
		CutscenePlayerView.Play(cutscene, null);
	}
}
