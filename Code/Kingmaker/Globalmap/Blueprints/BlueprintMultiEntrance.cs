using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Localization;
using Kingmaker.Utility.Attributes;
using UnityEngine;

namespace Kingmaker.Globalmap.Blueprints;

[TypeId("fab4f1e3830ee8842ab3b77782add352")]
public class BlueprintMultiEntrance : BlueprintScriptableObject
{
	public enum BlueprintMultiEntranceMap
	{
		Footfall,
		Voidship,
		DLC1Voidship
	}

	[Serializable]
	public class Reference : BlueprintReference<BlueprintMultiEntrance>
	{
	}

	public BlueprintMultiEntranceMap Map;

	public LocalizedString Name;

	[SerializeField]
	private BlueprintMultiEntranceEntryReference[] m_Entries = new BlueprintMultiEntranceEntryReference[0];

	public bool NeedKoronusEntry;

	[ShowIf("NeedKoronusEntry")]
	public ActionsReference OnGlobalMap;

	[ShowIf("NeedKoronusEntry")]
	public LocalizedString KoronusEntryName;

	[SerializeField]
	[ShowIf("NeedKoronusEntry")]
	[Tooltip("If field is not empty, Koronus entry is available only when conditions are met")]
	private ConditionsChecker m_KoronusEntryCondition;

	public ReferenceArrayProxy<BlueprintMultiEntranceEntry> Entries
	{
		get
		{
			BlueprintReference<BlueprintMultiEntranceEntry>[] entries = m_Entries;
			return entries;
		}
	}

	public bool IsKoronusEntryAvailable
	{
		get
		{
			if (m_KoronusEntryCondition != null && m_KoronusEntryCondition.HasConditions)
			{
				return m_KoronusEntryCondition.Check();
			}
			return true;
		}
	}

	public BlueprintMultiEntranceEntry[] GetVisibleEntries()
	{
		return Entries.Where((BlueprintMultiEntranceEntry e) => e.IsVisible).ToArray();
	}
}
