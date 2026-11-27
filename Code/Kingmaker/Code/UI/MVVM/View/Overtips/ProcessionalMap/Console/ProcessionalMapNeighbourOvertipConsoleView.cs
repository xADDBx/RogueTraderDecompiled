using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;
using Kingmaker.Globalmap.ProcessionalMap;
using Owlcat.Runtime.UI.ConsoleTools;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap.Console;

public class ProcessionalMapNeighbourOvertipConsoleView : BaseOvertipView<ProcessionalMapNeighbourOvertipVM>, IFloatConsoleNavigationEntity, IConsoleNavigationEntity, IConsoleEntity
{
	[Tooltip("Screen-space nudge so the marker floats below the node instead of centering on it. Same mechanism as the PC node overtip — negative Y is down in anchoredPosition.")]
	[SerializeField]
	private float m_VerticalOffset = -40f;

	protected override bool CheckVisibility => base.ViewModel.IsTravelAvailable.Value;

	[CanBeNull]
	public IProcessionalMapNodeModel GetNode()
	{
		return base.ViewModel?.Node;
	}

	public void Travel()
	{
		base.ViewModel?.Travel();
	}

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		PositionCorrectionFromView = new Vector2(0f, m_VerticalOffset);
		SetFocus(value: false);
	}

	protected override void DestroyViewImplementation()
	{
		SetFocus(value: false);
		base.DestroyViewImplementation();
	}

	public void SetFocus(bool value)
	{
		base.ViewModel?.SetConsoleFocus(value);
	}

	public bool IsValid()
	{
		if (base.ViewModel != null)
		{
			return base.ViewModel.IsTravelAvailable.Value;
		}
		return false;
	}

	public Vector2 GetPosition()
	{
		return ProcessionalOvertipsConsoleView.GetNavigationPosition(base.ViewModel.Position.Value);
	}

	public List<IFloatConsoleNavigationEntity> GetNeighbours()
	{
		return null;
	}
}
