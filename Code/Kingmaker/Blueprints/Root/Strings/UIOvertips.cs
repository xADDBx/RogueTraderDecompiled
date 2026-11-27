using System;
using Kingmaker.Localization;
using Owlcat.Runtime.Core.Utility.EditorAttributes;
using UnityEngine;

namespace Kingmaker.Blueprints.Root.Strings;

[Serializable]
public class UIOvertips
{
	public LocalizedString RequiredResourceCount;

	public LocalizedString HasResourceCount;

	public LocalizedString NeedUnknownKey;

	[Header("Processional Map — Action Names")]
	[InfoBox("Name of the Land action on the Processional Map home node. Two surfaces, one name: the gamepad hint label (ProcessionalMapNodeOvertipConsoleView.m_LandHint) and the mouse hover hint of the PC overtip button (ProcessionalMapInteractionButtonPCView).")]
	public LocalizedString Land;

	[InfoBox("Name of the Scan action on the Processional Map home node — gamepad hint label (ProcessionalMapNodeOvertipConsoleView.m_ScanHint) and PC overtip button hover hint (ProcessionalMapInteractionButtonPCView). Distinct from GlobalMap.Scan/ScanForRoutes (Sector Map — different screen, different meaning, do not reuse).")]
	public LocalizedString Scan;

	[InfoBox("Name of the ToWarp action on the Processional Map home node — gamepad hint label (ProcessionalMapNodeOvertipConsoleView.m_LandHint, relabelled for ToWarp) and PC overtip button hover hint. Shared with the Koronus Expanse area name.")]
	public LocalizedString ToWarp;

	[InfoBox("Name of the Repair action on the Processional Map home node — gamepad hint label (ProcessionalMapNodeOvertipConsoleView.m_RepairHint) and PC overtip button hover hint. Shared with the ship repair point-of-interest name (PGM_POI_ShipyardRepair_name).")]
	public LocalizedString Repair;

	[InfoBox("Gamepad hint label for travelling to a focused neighbour node on the Processional Map (ProcessionalOvertipsConsoleView.m_TravelHint). Distinct from GlobalMap.Travel (Sector Map — different screen, different meaning, do not reuse).")]
	public LocalizedString Travel;
}
