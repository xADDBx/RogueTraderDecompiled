using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Localization;
using Kingmaker.Networking.Serialization;
using Kingmaker.StateHasher.Hashers;
using Newtonsoft.Json;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

public class ProcessionalMapState : IHashable
{
	[JsonProperty]
	public EntityRef<ProcessionalMapObjectEntity> CurrentMapObject;

	[JsonProperty]
	public BlueprintProcessionalMapObject PendingMoveTarget;

	[JsonProperty]
	public readonly Dictionary<BlueprintProcessionalMapObject, TimeSpan> TravelAutosaveRealTimes = new Dictionary<BlueprintProcessionalMapObject, TimeSpan>();

	[JsonProperty]
	public BlueprintProcessionalMapObject LastTravelAutosaveFrom;

	[JsonProperty]
	public BlueprintProcessionalMapObject LastTravelAutosaveTo;

	[JsonProperty]
	private readonly Dictionary<BlueprintProcessionalMapObject, string> m_NameOverrideKeys = new Dictionary<BlueprintProcessionalMapObject, string>();

	private static readonly Dictionary<string, LocalizedString> _NameStringsByKey = new Dictionary<string, LocalizedString>();

	[JsonProperty]
	[GameStateIgnore("Localized text: the value depends on each client's language and must not enter the coop desync hash")]
	private readonly Dictionary<BlueprintProcessionalMapObject, string> m_NameOverrides = new Dictionary<BlueprintProcessionalMapObject, string>();

	[JsonProperty]
	private readonly Dictionary<BlueprintProcessionalMapObject, ProcessionalMapObjectContent> m_ContentOverrides = new Dictionary<BlueprintProcessionalMapObject, ProcessionalMapObjectContent>();

	[JsonProperty]
	private readonly List<string> m_RevealedRoutes = new List<string>();

	[JsonProperty]
	[GameStateIgnore("Which end a route line is drawn from: presentation only, never read by the simulation.")]
	private readonly List<string> m_PendingRouteDraws = new List<string>();

	private const char RouteKeySeparator = '|';

	public bool IsRouteRevealed([CanBeNull] BlueprintProcessionalMapObject a, [CanBeNull] BlueprintProcessionalMapObject b)
	{
		return IsRouteRevealed(RouteKey(a, b));
	}

	public bool IsRouteRevealed([CanBeNull] string routeKey)
	{
		if (routeKey != null)
		{
			return m_RevealedRoutes.Contains(routeKey);
		}
		return false;
	}

	public bool RevealRoute([CanBeNull] BlueprintProcessionalMapObject a, [CanBeNull] BlueprintProcessionalMapObject b)
	{
		string text = RouteKey(a, b);
		if (text == null || m_RevealedRoutes.Contains(text))
		{
			return false;
		}
		m_RevealedRoutes.Add(text);
		return true;
	}

	public void AddPendingRouteDraw([CanBeNull] BlueprintProcessionalMapObject from, [CanBeNull] BlueprintProcessionalMapObject to)
	{
		if (from != null && to != null && from != to)
		{
			string item = $"{from.AssetGuid}{'|'}{to.AssetGuid}";
			if (!m_PendingRouteDraws.Contains(item))
			{
				m_PendingRouteDraws.Add(item);
			}
		}
	}

	public bool TryTakePendingRouteDraw([CanBeNull] BlueprintProcessionalMapObject a, [CanBeNull] BlueprintProcessionalMapObject b, out bool fromB)
	{
		fromB = false;
		if (a == null || b == null || a == b || m_PendingRouteDraws.Count == 0)
		{
			return false;
		}
		if (m_PendingRouteDraws.Remove($"{a.AssetGuid}{'|'}{b.AssetGuid}"))
		{
			return true;
		}
		fromB = m_PendingRouteDraws.Remove($"{b.AssetGuid}{'|'}{a.AssetGuid}");
		return fromB;
	}

	[CanBeNull]
	public static string RouteKey([CanBeNull] BlueprintProcessionalMapObject a, [CanBeNull] BlueprintProcessionalMapObject b)
	{
		if (a == null || b == null || a == b)
		{
			return null;
		}
		string assetGuid = a.AssetGuid;
		string assetGuid2 = b.AssetGuid;
		if (string.CompareOrdinal(assetGuid, assetGuid2) > 0)
		{
			return $"{assetGuid2}{'|'}{assetGuid}";
		}
		return $"{assetGuid}{'|'}{assetGuid2}";
	}

	[CanBeNull]
	public string GetNameOverride([CanBeNull] BlueprintProcessionalMapObject mapObject)
	{
		if (mapObject == null)
		{
			return null;
		}
		if (LocalizationManager.Instance.CurrentPack != null && m_NameOverrideKeys.TryGetValue(mapObject, out var value) && !string.IsNullOrEmpty(value))
		{
			if (!_NameStringsByKey.TryGetValue(value, out var value2))
			{
				value2 = new LocalizedString
				{
					Key = value
				};
				_NameStringsByKey[value] = value2;
			}
			string text = value2.Text;
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		if (!m_NameOverrides.TryGetValue(mapObject, out var value3) || string.IsNullOrEmpty(value3))
		{
			return null;
		}
		return value3;
	}

	public void SetNameOverride([CanBeNull] BlueprintProcessionalMapObject mapObject, [CanBeNull] LocalizedString name)
	{
		if (mapObject == null)
		{
			return;
		}
		string value = name?.Text;
		if (string.IsNullOrEmpty(value))
		{
			m_NameOverrideKeys.Remove(mapObject);
			m_NameOverrides.Remove(mapObject);
			return;
		}
		m_NameOverrides[mapObject] = value;
		string value2 = LocalizedString.Dereference(name)?.Key;
		if (string.IsNullOrEmpty(value2))
		{
			m_NameOverrideKeys.Remove(mapObject);
		}
		else
		{
			m_NameOverrideKeys[mapObject] = value2;
		}
	}

	public ProcessionalMapObjectContent? GetContentOverride([CanBeNull] BlueprintProcessionalMapObject mapObject)
	{
		if (mapObject == null || !m_ContentOverrides.TryGetValue(mapObject, out var value))
		{
			return null;
		}
		return value;
	}

	public void SetContentOverride([CanBeNull] BlueprintProcessionalMapObject mapObject, ProcessionalMapObjectContent? content)
	{
		if (mapObject != null)
		{
			if (content.HasValue)
			{
				m_ContentOverrides[mapObject] = content.Value;
			}
			else
			{
				m_ContentOverrides.Remove(mapObject);
			}
		}
	}

	public virtual Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		EntityRef<ProcessionalMapObjectEntity> obj = CurrentMapObject;
		Hash128 val = StructHasher<EntityRef<ProcessionalMapObjectEntity>>.GetHash128(ref obj);
		result.Append(ref val);
		Hash128 val2 = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(PendingMoveTarget);
		result.Append(ref val2);
		Dictionary<BlueprintProcessionalMapObject, TimeSpan> travelAutosaveRealTimes = TravelAutosaveRealTimes;
		if (travelAutosaveRealTimes != null)
		{
			int val3 = 0;
			foreach (KeyValuePair<BlueprintProcessionalMapObject, TimeSpan> item in travelAutosaveRealTimes)
			{
				Hash128 hash = default(Hash128);
				Hash128 val4 = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(item.Key);
				hash.Append(ref val4);
				TimeSpan obj2 = item.Value;
				Hash128 val5 = UnmanagedHasher<TimeSpan>.GetHash128(ref obj2);
				hash.Append(ref val5);
				val3 ^= hash.GetHashCode();
			}
			result.Append(ref val3);
		}
		Hash128 val6 = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(LastTravelAutosaveFrom);
		result.Append(ref val6);
		Hash128 val7 = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(LastTravelAutosaveTo);
		result.Append(ref val7);
		Dictionary<BlueprintProcessionalMapObject, string> nameOverrideKeys = m_NameOverrideKeys;
		if (nameOverrideKeys != null)
		{
			int val8 = 0;
			foreach (KeyValuePair<BlueprintProcessionalMapObject, string> item2 in nameOverrideKeys)
			{
				Hash128 hash2 = default(Hash128);
				Hash128 val9 = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(item2.Key);
				hash2.Append(ref val9);
				Hash128 val10 = StringHasher.GetHash128(item2.Value);
				hash2.Append(ref val10);
				val8 ^= hash2.GetHashCode();
			}
			result.Append(ref val8);
		}
		Dictionary<BlueprintProcessionalMapObject, ProcessionalMapObjectContent> contentOverrides = m_ContentOverrides;
		if (contentOverrides != null)
		{
			int val11 = 0;
			foreach (KeyValuePair<BlueprintProcessionalMapObject, ProcessionalMapObjectContent> item3 in contentOverrides)
			{
				Hash128 hash3 = default(Hash128);
				Hash128 val12 = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(item3.Key);
				hash3.Append(ref val12);
				ProcessionalMapObjectContent obj3 = item3.Value;
				Hash128 val13 = UnmanagedHasher<ProcessionalMapObjectContent>.GetHash128(ref obj3);
				hash3.Append(ref val13);
				val11 ^= hash3.GetHashCode();
			}
			result.Append(ref val11);
		}
		List<string> revealedRoutes = m_RevealedRoutes;
		if (revealedRoutes != null)
		{
			for (int i = 0; i < revealedRoutes.Count; i++)
			{
				Hash128 val14 = StringHasher.GetHash128(revealedRoutes[i]);
				result.Append(ref val14);
			}
		}
		return result;
	}
}
