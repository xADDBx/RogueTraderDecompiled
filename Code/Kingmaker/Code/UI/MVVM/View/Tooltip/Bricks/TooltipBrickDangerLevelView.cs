using Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.Tooltip.Bricks;

public class TooltipBrickDangerLevelView : TooltipBaseBrickView<TooltipBrickDangerLevelVM>
{
	[Tooltip("Horizontal gradient behind the level name, tinted by the level's background colour.")]
	[SerializeField]
	private Image m_Background;

	[SerializeField]
	private TextMeshProUGUI m_Title;

	[Tooltip("Skulls left of the name, innermost first. The first SkullsPerSide of them are shown.")]
	[SerializeField]
	private Image[] m_LeftSkulls;

	[Tooltip("Skulls right of the name, innermost first. The first SkullsPerSide of them are shown.")]
	[SerializeField]
	private Image[] m_RightSkulls;

	[SerializeField]
	private float m_DefaultFontSize = 22f;

	[SerializeField]
	private float m_DefaultConsoleFontSize = 22f;

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		m_Title.text = base.ViewModel.Title;
		float num = (Game.Instance.IsControllerMouse ? m_DefaultFontSize : m_DefaultConsoleFontSize);
		m_Title.fontSize = num * FontMultiplier;
		m_Background.color = base.ViewModel.BackgroundColor;
		ApplySkulls(m_LeftSkulls);
		ApplySkulls(m_RightSkulls);
	}

	private void ApplySkulls(Image[] skulls)
	{
		for (int i = 0; i < skulls.Length; i++)
		{
			skulls[i].gameObject.SetActive(i < base.ViewModel.SkullsPerSide);
			skulls[i].color = base.ViewModel.SkullColor;
		}
	}
}
