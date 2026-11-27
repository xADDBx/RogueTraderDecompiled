using Owlcat.Runtime.UI.Tooltips;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;

public class TooltipBrickDangerLevel : ITooltipBrick
{
	private readonly string m_Title;

	private readonly Color m_BackgroundColor;

	private readonly Color m_SkullColor;

	private readonly int m_SkullsPerSide;

	public TooltipBrickDangerLevel(string title, Color backgroundColor, Color skullColor, int skullsPerSide)
	{
		m_Title = title;
		m_BackgroundColor = backgroundColor;
		m_SkullColor = skullColor;
		m_SkullsPerSide = skullsPerSide;
	}

	public TooltipBaseBrickVM GetVM()
	{
		return new TooltipBrickDangerLevelVM(m_Title, m_BackgroundColor, m_SkullColor, m_SkullsPerSide);
	}
}
