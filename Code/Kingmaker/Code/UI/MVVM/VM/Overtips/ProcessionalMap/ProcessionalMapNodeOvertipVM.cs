using System.Collections.Generic;
using Kingmaker.GameModes;
using Kingmaker.Globalmap.Interaction;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;

public class ProcessionalMapNodeOvertipVM : OvertipEntityVM, IProcessionalMapCurrentNodeHandler, ISubscriber, IExplorationHandler, IEtudesUpdateHandler
{
	public readonly ReactiveCollection<ProcessionalMapInteractionVM> Interactions = new ReactiveCollection<ProcessionalMapInteractionVM>();

	public readonly BoolReactiveProperty IsVisible = new BoolReactiveProperty();

	private Vector3 m_LastKnownPosition;

	private IProcessionalMapNodeModel m_Node;

	private int m_LastShipHitPoints = -1;

	private readonly ProcessionalMapFocusDecalState m_FocusDecal = new ProcessionalMapFocusDecalState();

	internal static bool MapIsInteractive
	{
		get
		{
			if (Game.HasInstance && Game.Instance.IsModeActive(GameModeType.ProcessionalMap))
			{
				if (!(Game.Instance.CurrentMode == GameModeType.ProcessionalMap))
				{
					return Game.Instance.CurrentMode == GameModeType.Pause;
				}
				return true;
			}
			return false;
		}
	}

	public ProcessionalMapNodeOvertipVM()
	{
		AddDisposable(EventBus.Subscribe(this));
	}

	protected override void DisposeImplementation()
	{
		ClearInteractions();
		m_FocusDecal.Clear();
	}

	public void SetConsoleFocus(bool value)
	{
		m_FocusDecal.SetFocused(value);
		m_FocusDecal.Refresh(m_Node, IsVisible.Value);
	}

	protected override Vector3 GetEntityPosition()
	{
		return m_LastKnownPosition;
	}

	protected override void OnUpdateHandler()
	{
		IProcessionalMapModel current = ProcessionalMapModel.Current;
		IProcessionalMapNodeModel processionalMapNodeModel = current?.CurrentNode;
		if (processionalMapNodeModel != m_Node)
		{
			m_Node = processionalMapNodeModel;
			RebuildInteractions();
		}
		if (processionalMapNodeModel == null)
		{
			IsVisible.Value = false;
			m_FocusDecal.Refresh(null, navigable: false);
			return;
		}
		RefreshOnShipHealthChange();
		m_LastKnownPosition = processionalMapNodeModel.Position;
		base.OnUpdateHandler();
		IsVisible.Value = MapIsInteractive && !current.IsTravelling && HasAvailableInteraction();
		m_FocusDecal.Refresh(processionalMapNodeModel, IsVisible.Value);
	}

	public void HandleProcessionalMapCurrentNodeChanged()
	{
		m_Node = ProcessionalMapModel.Current?.CurrentNode;
		RebuildInteractions();
	}

	public void HandlePointOfInterestInteracted(BasePointOfInterest pointOfInterest)
	{
		RefreshInteractions();
	}

	public void OnEtudesUpdate()
	{
		RefreshInteractions();
	}

	private void RefreshOnShipHealthChange()
	{
		int num = Game.Instance.Player?.PlayerShip?.Health?.HitPointsLeft ?? (-1);
		if (num != m_LastShipHitPoints)
		{
			m_LastShipHitPoints = num;
			RefreshInteractions();
		}
	}

	private bool HasAvailableInteraction()
	{
		foreach (ProcessionalMapInteractionVM interaction in Interactions)
		{
			if (interaction.IsAvailable.Value)
			{
				return true;
			}
		}
		return false;
	}

	private void RebuildInteractions()
	{
		ClearInteractions();
		IReadOnlyList<IProcessionalMapInteractionModel> readOnlyList = m_Node?.Interactions;
		if (readOnlyList == null)
		{
			return;
		}
		for (int i = 0; i < readOnlyList.Count; i++)
		{
			IProcessionalMapInteractionModel processionalMapInteractionModel = readOnlyList[i];
			if (processionalMapInteractionModel != null)
			{
				Interactions.Add(new ProcessionalMapInteractionVM(m_Node, i, processionalMapInteractionModel, RefreshInteractions));
			}
		}
	}

	private void ClearInteractions()
	{
		foreach (ProcessionalMapInteractionVM interaction in Interactions)
		{
			interaction.Dispose();
		}
		Interactions.Clear();
	}

	private void RefreshInteractions()
	{
		foreach (ProcessionalMapInteractionVM interaction in Interactions)
		{
			interaction.RefreshAvailability();
		}
	}
}
