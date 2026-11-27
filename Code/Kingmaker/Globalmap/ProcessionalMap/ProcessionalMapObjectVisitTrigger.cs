using System;
using Kingmaker.ElementsSystem;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[Serializable]
public class ProcessionalMapObjectVisitTrigger
{
	[Tooltip("Optional ConditionsHolder blueprint. Empty or passing check lets the actions run.")]
	public ConditionsReference Conditions;

	[Tooltip("ActionsHolder blueprint to run on arrival.")]
	public ActionsReference Actions;

	[Tooltip("Run at most once per map object. Survives save/load: fired indices are stored on the entity.")]
	public bool Once;
}
