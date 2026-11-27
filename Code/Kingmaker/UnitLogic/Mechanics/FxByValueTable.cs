using System;
using JetBrains.Annotations;
using Kingmaker.ElementsSystem;
using Kingmaker.ResourceLinks;

namespace Kingmaker.UnitLogic.Mechanics;

public static class FxByValueTable
{
	[Serializable]
	public class Entry
	{
		[KDB("Значение Key, начиная с которого играет этот префаб.")]
		public int Threshold;

		[KDB("Префаб FX для этого значения.")]
		public PrefabLink Fx;

		public bool HasFx
		{
			get
			{
				if (Fx != null)
				{
					return !string.IsNullOrEmpty(Fx.AssetId);
				}
				return false;
			}
		}
	}

	[CanBeNull]
	public static Entry GetEntry([CanBeNull] Entry[] entries, int value)
	{
		if (entries == null)
		{
			return null;
		}
		Entry entry = null;
		Entry entry2 = null;
		foreach (Entry entry3 in entries)
		{
			if (entry3 != null)
			{
				if (entry2 == null || entry3.Threshold < entry2.Threshold)
				{
					entry2 = entry3;
				}
				if (entry3.Threshold <= value && (entry == null || entry3.Threshold > entry.Threshold))
				{
					entry = entry3;
				}
			}
		}
		return entry ?? entry2;
	}
}
