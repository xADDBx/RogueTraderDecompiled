using Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.UI.Common;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.Tooltip.Bricks;

public class TooltipBrickAbilityEntryView : ViewBase<TooltipBrickAbilityEntryVM>, IWidgetView
{
	[SerializeField]
	private Image m_Icon;

	[SerializeField]
	private TextMeshProUGUI m_AbilityName;

	[SerializeField]
	private OwlcatMultiButton m_Button;

	private AccessibilityTextHelper m_TextHelper;

	private SimpleConsoleNavigationEntity m_NavigationEntity;

	public SimpleConsoleNavigationEntity NavigationEntity => m_NavigationEntity;

	public MonoBehaviour MonoBehaviour => this;

	protected override void BindViewImplementation()
	{
		if (m_TextHelper == null)
		{
			m_TextHelper = new AccessibilityTextHelper(m_AbilityName);
		}
		m_Icon.sprite = base.ViewModel.Icon;
		m_AbilityName.text = base.ViewModel.Name;
		AddDisposable(this.SetTooltip(base.ViewModel.Tooltip));
		m_NavigationEntity = new SimpleConsoleNavigationEntity(m_Button, base.ViewModel.Tooltip);
		m_TextHelper.UpdateTextSize();
	}

	protected override void DestroyViewImplementation()
	{
		m_TextHelper.Dispose();
	}

	public void BindWidgetVM(IViewModel vm)
	{
		Bind(vm as TooltipBrickAbilityEntryVM);
	}

	public bool CheckType(IViewModel viewModel)
	{
		return viewModel is TooltipBrickAbilityEntryVM;
	}
}
