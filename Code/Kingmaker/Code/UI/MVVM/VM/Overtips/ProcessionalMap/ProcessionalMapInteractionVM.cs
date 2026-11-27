using System;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.GameCommands;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UI.Common;
using Owlcat.Runtime.UI.MVVM;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;

public class ProcessionalMapInteractionVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable
{
	public readonly ProcessionalMapInteractionType Type;

	public readonly BoolReactiveProperty IsAvailable = new BoolReactiveProperty();

	public readonly BoolReactiveProperty IsInteractable = new BoolReactiveProperty();

	private readonly IProcessionalMapNodeModel m_Node;

	private readonly IProcessionalMapInteractionModel m_Interaction;

	private readonly int m_Index;

	private readonly Action m_OnRun;

	public ProcessionalMapInteractionVM(IProcessionalMapNodeModel node, int index, IProcessionalMapInteractionModel interaction, Action onRun)
	{
		m_Node = node;
		m_Index = index;
		m_Interaction = interaction;
		m_OnRun = onRun;
		Type = interaction.Type;
		RefreshAvailability();
	}

	protected override void DisposeImplementation()
	{
	}

	public void RefreshAvailability()
	{
		IsAvailable.Value = m_Node.IsInteractionAvailable(m_Interaction);
		IsInteractable.Value = IsAvailable.Value && m_Node.IsInteractionInteractable(m_Interaction);
	}

	public void Run()
	{
		if (!IsInteractable.Value)
		{
			return;
		}
		if (Type == ProcessionalMapInteractionType.Scan)
		{
			EventBus.RaiseEvent(delegate(IProcessionalScanScreenHandler h)
			{
				h.HandleOpenScan();
			});
		}
		else if (UINetUtility.IsControlMainCharacterWithWarning())
		{
			ProcessionalMapObjectEntity currentMapObject = Game.Instance.ProcessionalMapController.CurrentMapObject;
			if (currentMapObject != null)
			{
				Game.Instance.GameCommandQueue.RunProcessionalMapObjectInteraction(currentMapObject, m_Index);
			}
		}
		m_OnRun?.Invoke();
	}

	public static string GetName(ProcessionalMapInteractionType type)
	{
		return type switch
		{
			ProcessionalMapInteractionType.Land => UIStrings.Instance.Overtips.Land.Text, 
			ProcessionalMapInteractionType.Scan => UIStrings.Instance.Overtips.Scan.Text, 
			ProcessionalMapInteractionType.ToWarp => UIStrings.Instance.Overtips.ToWarp.Text, 
			ProcessionalMapInteractionType.Repair => UIStrings.Instance.Overtips.Repair.Text, 
			_ => type.ToString(), 
		};
	}
}
