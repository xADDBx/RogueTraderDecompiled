using Owlcat.Runtime.UI.Tooltips;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;

public class TooltipBrickDangerLevelVM : TooltipBaseBrickVM
{
	public readonly string Title;

	public readonly Color BackgroundColor;

	public readonly Color SkullColor;

	public readonly int SkullsPerSide;

	public TooltipBrickDangerLevelVM(string title, Color backgroundColor, Color skullColor, int skullsPerSide)
	{
		Title = title;
		BackgroundColor = backgroundColor;
		SkullColor = skullColor;
		SkullsPerSide = skullsPerSide;
	}
}
