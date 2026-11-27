using System.Collections.Generic;
using Kingmaker.Code.UI.MVVM.View.ActionBar.Console;
using Kingmaker.UI.Common;
using Owlcat.Runtime.UI.ConsoleTools;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Tooltips;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.SurfaceCombat.MomentumAndVeil.Console;

public class SurfaceMomentumConsoleView : SurfaceMomentumView, IConsoleNavigationEntity, IConsoleEntity, IHasTooltipTemplate
{
	[Header("Console")]
	[SerializeField]
	private OwlcatMultiButton m_Button;

	public void SetFocus(bool value)
	{
		m_Button.SetFocus(value);
		m_SurfaceMomentumEntityView.HighlightHeroicAct(value);
		m_SurfaceMomentumEntityView.HighlightDesperateMeasure(value);
	}

	public bool IsValid()
	{
		return m_Button.IsValid();
	}

	public TooltipBaseTemplate TooltipTemplate()
	{
		return base.ViewModel.MomentumEntityVM?.Value?.Tooltip?.Value;
	}

	public List<List<IConsoleNavigationEntity>> GetSlotRowsTopToBottom()
	{
		List<List<IConsoleNavigationEntity>> rowsBottomToTop = GetRowsBottomToTop(m_HeroicActWidgetList);
		List<List<IConsoleNavigationEntity>> rowsBottomToTop2 = GetRowsBottomToTop(m_DesperateMeasureWidgetList);
		RectTransform rectTransform = (RectTransform)m_HeroicActWidgetList.Container;
		RectTransform rectTransform2 = (RectTransform)m_DesperateMeasureWidgetList.Container;
		float num = rectTransform2.rect.height * rectTransform2.lossyScale.y / 2f;
		float num2 = rectTransform.position.y - rectTransform2.position.y;
		List<List<IConsoleNavigationEntity>> list = new List<List<IConsoleNavigationEntity>>();
		if (Mathf.Abs(num2) < num)
		{
			bool num3 = rectTransform.position.x < rectTransform2.position.x;
			List<List<IConsoleNavigationEntity>> list2 = (num3 ? rowsBottomToTop : rowsBottomToTop2);
			List<List<IConsoleNavigationEntity>> list3 = (num3 ? rowsBottomToTop2 : rowsBottomToTop);
			for (int num4 = Mathf.Max(list2.Count, list3.Count) - 1; num4 >= 0; num4--)
			{
				List<IConsoleNavigationEntity> list4 = new List<IConsoleNavigationEntity>();
				if (num4 < list2.Count)
				{
					list4.AddRange(list2[num4]);
				}
				if (num4 < list3.Count)
				{
					list4.AddRange(list3[num4]);
				}
				list.Add(list4);
			}
			return list;
		}
		List<List<IConsoleNavigationEntity>> list5 = ((num2 > 0f) ? rowsBottomToTop : rowsBottomToTop2);
		List<List<IConsoleNavigationEntity>> list6 = ((num2 > 0f) ? rowsBottomToTop2 : rowsBottomToTop);
		for (int num5 = list5.Count - 1; num5 >= 0; num5--)
		{
			list.Add(list5[num5]);
		}
		for (int num6 = list6.Count - 1; num6 >= 0; num6--)
		{
			list.Add(list6[num6]);
		}
		return list;
	}

	private static List<List<IConsoleNavigationEntity>> GetRowsBottomToTop(WidgetListMVVM list)
	{
		GridLayoutGroup component = list.Container.GetComponent<GridLayoutGroup>();
		int num = ((component != null && component.constraint == GridLayoutGroup.Constraint.FixedColumnCount) ? component.constraintCount : int.MaxValue);
		List<List<IConsoleNavigationEntity>> list2 = new List<List<IConsoleNavigationEntity>>();
		List<IConsoleNavigationEntity> visibleNavigationEntities = SurfaceMomentumView.GetVisibleNavigationEntities(list);
		for (int i = 0; i < visibleNavigationEntities.Count; i++)
		{
			if (i % num == 0)
			{
				list2.Add(new List<IConsoleNavigationEntity>());
			}
			list2[list2.Count - 1].Add(visibleNavigationEntities[i]);
		}
		return list2;
	}

	public void OnFocusEntity(IConsoleEntity entity)
	{
		SurfaceActionBarSlotAbilityConsoleView surfaceActionBarSlotAbilityConsoleView = entity as SurfaceActionBarSlotAbilityConsoleView;
		bool flag = surfaceActionBarSlotAbilityConsoleView != null && surfaceActionBarSlotAbilityConsoleView.IsHeroicAct;
		bool flag2 = surfaceActionBarSlotAbilityConsoleView != null && surfaceActionBarSlotAbilityConsoleView.IsDesperateMeasure;
		m_SurfaceMomentumEntityView.HighlightHeroicAct(flag || m_Button.IsFocus);
		m_SurfaceMomentumEntityView.HighlightDesperateMeasure(flag2 || m_Button.IsFocus);
	}
}
