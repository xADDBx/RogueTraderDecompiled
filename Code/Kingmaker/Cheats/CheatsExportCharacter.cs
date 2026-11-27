using Core.Cheats;

namespace Kingmaker.Cheats;

internal static class CheatsExportCharacter
{
	[Cheat(Name = "export_character", Description = "Editor-only: exports the selected character to a pregen blueprint and feature list (career paths, selections, soul marks, items).", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ExportCharacter(string preset)
	{
	}
}
