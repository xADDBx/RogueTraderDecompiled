using Kingmaker.Code.UI.MVVM.VM.Tooltip.Bricks;
using Kingmaker.UI.Common;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.Tooltip.Bricks;

public class TooltipBrickAbilitiesListView : TooltipBaseBrickView<TooltipBrickAbilitiesListVM>
{
	[SerializeField]
	private TooltipBrickAbilityEntryView m_AbilityViewPrefab;

	[SerializeField]
	protected WidgetListMVVM m_WidgetList;

	protected int ColumnsCount
	{
		get
		{
			GridLayoutGroup gridLayoutGroup = ((m_WidgetList.Container == null) ? null : m_WidgetList.Container.GetComponent<GridLayoutGroup>());
			if (!(gridLayoutGroup != null) || gridLayoutGroup.constraint != GridLayoutGroup.Constraint.FixedColumnCount)
			{
				return 1;
			}
			return Mathf.Max(1, gridLayoutGroup.constraintCount);
		}
	}

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		DrawAbilities();
	}

	protected override void DestroyViewImplementation()
	{
		base.DestroyViewImplementation();
		m_WidgetList.Clear();
	}

	private void DrawAbilities()
	{
		m_WidgetList.Clear();
		m_WidgetList.DrawEntries(base.ViewModel.Abilities.ToArray(), m_AbilityViewPrefab);
	}
}
