using System.Collections.Generic;
using System.Linq;
using Kingmaker.Code.UI.MVVM.View.InfoWindow.Console;
using Kingmaker.Code.UI.MVVM.View.Tooltip.Bricks;
using Owlcat.Runtime.UI.ConsoleTools;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.Utility;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.Tooltip.Console.Bricks;

public class TooltipBrickAbilitiesListConsoleView : TooltipBrickAbilitiesListView, IConsoleTooltipBrick
{
	private GridConsoleNavigationBehaviour m_NavigationBehaviour;

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		AddDisposable(m_NavigationBehaviour = new GridConsoleNavigationBehaviour());
	}

	private void CreateNavigation()
	{
		m_NavigationBehaviour.Clear();
		if (m_WidgetList.Entries != null)
		{
			List<SimpleConsoleNavigationEntity> list = (from entry in m_WidgetList.Entries
				select (entry as TooltipBrickAbilityEntryView)?.NavigationEntity into entity
				where entity != null
				select entity).ToList();
			int columnsCount = base.ColumnsCount;
			for (int i = 0; i < list.Count; i += columnsCount)
			{
				m_NavigationBehaviour.AddRow(list.GetRange(i, Mathf.Min(columnsCount, list.Count - i)));
			}
		}
	}

	public IConsoleEntity GetConsoleEntity()
	{
		CreateNavigation();
		return m_NavigationBehaviour;
	}

	bool IConsoleTooltipBrick.get_IsBinded()
	{
		return base.IsBinded;
	}
}
