using Core.Cheats;
using Kingmaker.Controllers;
using Kingmaker.GameCommands;

namespace Kingmaker.AreaLogic.Cutscenes;

public static class CutsceneCheats
{
	[Cheat(Name = "skip_cutscene", Description = "Skips the currently playing cutscene.", Category = "Cutscenes")]
	public static void SkipCutscene()
	{
		Game.Instance.GameCommandQueue.SkipCutscene();
	}

	[Cheat(Name = "skip_bark", Description = "Skips the current bark banter.", Category = "Cutscenes")]
	public static void SkipBark()
	{
		CutsceneController.SkipBarkBanter();
	}
}
