using System;
using Kingmaker.ElementsSystem;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[Serializable]
public class ProcessionalMapObjectInteraction : IProcessionalMapInteractionModel
{
	[Tooltip("What kind of button this is: Land, Scan, ToWarp or Repair. ToWarp and Repair work like Land — the Actions below decide what happens.")]
	public ProcessionalMapInteractionType Type;

	[Tooltip("Optional ConditionsHolder blueprint. Empty or passing check shows the button.")]
	public ConditionsReference ShowConditions;

	[Tooltip("Optional ConditionsHolder blueprint. Empty or passing check makes the shown button usable; a failing check keeps it visible but inactive (grayed out, does nothing on click).")]
	public ConditionsReference InteractableConditions;

	[Tooltip("ActionsHolder blueprint to run when the interaction is used.")]
	public ActionsReference Actions;

	public bool IsAvailable => (ShowConditions?.Get())?.Check() ?? true;

	public bool IsInteractable => (InteractableConditions?.Get())?.Check() ?? true;

	ProcessionalMapInteractionType IProcessionalMapInteractionModel.Type => Type;
}
