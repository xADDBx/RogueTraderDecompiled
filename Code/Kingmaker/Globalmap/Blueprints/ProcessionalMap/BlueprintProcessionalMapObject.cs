using System;
using System.Collections.Generic;
using Kingmaker.BarkBanters;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.Globalmap.Interaction;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.UnitLogic.Mechanics.Blueprints;
using Kingmaker.Utility.DotNetExtensions;
using UnityEngine;

namespace Kingmaker.Globalmap.Blueprints.ProcessionalMap;

[TypeId("6b273b395042ad14cb18da8b684887c0")]
public class BlueprintProcessionalMapObject : BlueprintMechanicEntityFact
{
	[Serializable]
	public new class Reference : BlueprintReference<BlueprintProcessionalMapObject>
	{
	}

	public List<ProcessionalMapObjectVisitTrigger> VisitTriggers = new List<ProcessionalMapObjectVisitTrigger>();

	public List<ProcessionalMapObjectInteraction> Interactions = new List<ProcessionalMapObjectInteraction>();

	[Tooltip("What the scan screen shows in place of the player's own ship, and where it puts the point-of-interest buttons. Empty means the player ship and the default slot layout.")]
	[SerializeField]
	private BlueprintProcessionalScanObject.Reference m_ScanObject;

	[Tooltip("Banters to pick from when this map object is scanned. One playable banter is drawn by weight, the same way a scanned planet does it. Empty means the scan says nothing.")]
	[SerializeField]
	private BlueprintBarkBanterList.Reference m_BarkBanterList;

	[Tooltip("Areas that belong to this map object on top of the ones its ground operation points lead to — e.g. the area a Land interaction teleports the party to. A map object whose connected areas hit an active quest objective's Areas shows a quest mark.")]
	[SerializeField]
	private List<BlueprintAreaReference> m_AdditionalConnectedAreas = new List<BlueprintAreaReference>();

	[Tooltip("Danger level shown on the node tooltip: a coloured word under the name and a description line. None shows nothing. SetProcessionalMapObjectDangerLevel changes it at runtime.")]
	[SerializeField]
	private ProcessionalMapDangerLevel m_DangerLevel;

	[Tooltip("Rarity of this map object: Common, Content or Story.")]
	[SerializeField]
	private ProcessionalMapObjectRarity m_Rarity;

	[Tooltip("What this map object holds: Loot, Dialogue, Dangerous or Empty — exactly one. SetProcessionalMapObjectContent changes it at runtime.")]
	[SerializeField]
	private ProcessionalMapObjectContent m_Content;

	[Tooltip("Write an autosave before the ship flies here, unless the map object's current danger level is Safe. Loading it puts the ship back on the departure map object.")]
	[SerializeField]
	private bool m_AutosaveBeforeTravel;

	public BlueprintProcessionalScanObject ScanObject => m_ScanObject?.Get();

	public BlueprintBarkBanterList BarkBanterList => m_BarkBanterList?.Get();

	public ProcessionalMapDangerLevel DangerLevel => m_DangerLevel;

	public ProcessionalMapObjectRarity Rarity => m_Rarity;

	public ProcessionalMapObjectContent Content => m_Content;

	public bool AutosaveBeforeTravel => m_AutosaveBeforeTravel;

	public IEnumerable<BlueprintArea> ConnectedAreas
	{
		get
		{
			foreach (BasePointOfInterestComponent component in this.GetComponents<BasePointOfInterestComponent>())
			{
				BlueprintPointOfInterest pointBlueprint = component.PointBlueprint;
				if (pointBlueprint is BlueprintPointOfInterestGroundOperation groundOperation)
				{
					BlueprintArea blueprintArea = groundOperation.AreaEnterPoint?.Area;
					if (blueprintArea != null)
					{
						yield return blueprintArea;
					}
					BlueprintArea additionalArea = groundOperation.AdditionalArea;
					if (additionalArea != null)
					{
						yield return additionalArea;
					}
				}
			}
			foreach (BlueprintAreaReference item in m_AdditionalConnectedAreas.EmptyIfNull())
			{
				BlueprintArea blueprintArea2 = item?.Get();
				if (blueprintArea2 != null)
				{
					yield return blueprintArea2;
				}
			}
		}
	}
}
