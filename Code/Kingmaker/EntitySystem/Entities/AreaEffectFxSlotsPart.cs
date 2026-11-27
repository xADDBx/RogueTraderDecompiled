using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Enums;
using Kingmaker.ResourceLinks;
using Kingmaker.View.MapObjects;
using Newtonsoft.Json;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.EntitySystem.Entities;

public class AreaEffectFxSlotsPart : EntityPart<AreaEffectEntity>, IHashable
{
	public class Entry : IHashable
	{
		[JsonProperty]
		public readonly AreaEffectFxSlot Slot;

		[JsonProperty]
		public string AssetId;

		private PrefabLink m_Link;

		[CanBeNull]
		public PrefabLink Link
		{
			get
			{
				if (string.IsNullOrEmpty(AssetId))
				{
					return null;
				}
				if (m_Link == null || m_Link.AssetId != AssetId)
				{
					m_Link = new PrefabLink
					{
						AssetId = AssetId
					};
				}
				return m_Link;
			}
		}

		[JsonConstructor]
		private Entry()
		{
		}

		public Entry(AreaEffectFxSlot slot, [CanBeNull] string assetId)
		{
			Slot = slot;
			AssetId = assetId;
		}

		public virtual Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			AreaEffectFxSlot val = Slot;
			result.Append(ref val);
			result.Append(AssetId);
			return result;
		}
	}

	[JsonProperty]
	private readonly List<Entry> m_Entries = new List<Entry>();

	public bool Set(AreaEffectFxSlot slot, [CanBeNull] string assetId)
	{
		string text = (string.IsNullOrEmpty(assetId) ? null : assetId);
		for (int j = 0; j < m_Entries.Count; j++)
		{
			Entry entry = m_Entries[j];
			if (entry.Slot == slot)
			{
				if (entry.AssetId == text)
				{
					return false;
				}
				entry.AssetId = text;
				return true;
			}
		}
		int num = m_Entries.FindIndex((Entry i) => i.Slot > slot);
		m_Entries.Insert((num < 0) ? m_Entries.Count : num, new Entry(slot, text));
		return true;
	}

	public bool Has(AreaEffectFxSlot slot)
	{
		foreach (Entry entry in m_Entries)
		{
			if (entry.Slot == slot)
			{
				return true;
			}
		}
		return false;
	}

	public void ApplyTo([NotNull] AreaEffectView view)
	{
		foreach (Entry entry in m_Entries)
		{
			view.ApplyFxSlot(entry.Slot, entry.Link);
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		List<Entry> entries = m_Entries;
		if (entries != null)
		{
			for (int i = 0; i < entries.Count; i++)
			{
				Hash128 val2 = ClassHasher<Entry>.GetHash128(entries[i]);
				result.Append(ref val2);
			}
		}
		return result;
	}
}
