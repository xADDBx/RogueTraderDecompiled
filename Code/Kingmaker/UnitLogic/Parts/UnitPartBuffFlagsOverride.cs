using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Kingmaker.Utility.DotNetExtensions;
using StateHasher.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Parts;

public class UnitPartBuffFlagsOverride : BaseUnitPart, IHashable
{
	private static readonly BlueprintBuff.Flags[] _AllFlags = EnumUtils.GetValues<BlueprintBuff.Flags>().ToArray();

	private readonly MultiSet<(BlueprintBuff Buff, BlueprintBuff.Flags Flag)> m_Added = new MultiSet<(BlueprintBuff, BlueprintBuff.Flags)>();

	private readonly MultiSet<(BlueprintBuff Buff, BlueprintBuff.Flags Flag)> m_Removed = new MultiSet<(BlueprintBuff, BlueprintBuff.Flags)>();

	public void Register(ReferenceArrayProxy<BlueprintBuff> buffs, BlueprintBuff.Flags add, BlueprintBuff.Flags remove)
	{
		ApplyChange(buffs, add, remove, register: true);
	}

	public void Unregister(ReferenceArrayProxy<BlueprintBuff> buffs, BlueprintBuff.Flags add, BlueprintBuff.Flags remove)
	{
		ApplyChange(buffs, add, remove, register: false);
		TryRemovePart();
	}

	public BlueprintBuff.Flags GetEffectiveFlags(BlueprintBuff bp)
	{
		BlueprintBuff.Flags flags = bp.FlagsMask;
		BlueprintBuff.Flags[] allFlags = _AllFlags;
		foreach (BlueprintBuff.Flags flags2 in allFlags)
		{
			if (m_Added.Contains((bp, flags2)))
			{
				flags |= flags2;
			}
			if (m_Removed.Contains((bp, flags2)))
			{
				flags &= ~flags2;
			}
		}
		return flags;
	}

	private void ApplyChange(ReferenceArrayProxy<BlueprintBuff> buffs, BlueprintBuff.Flags add, BlueprintBuff.Flags remove, bool register)
	{
		Dictionary<Buff, BlueprintBuff.Flags> value;
		using (CollectionPool<Dictionary<Buff, BlueprintBuff.Flags>, KeyValuePair<Buff, BlueprintBuff.Flags>>.Get(out value))
		{
			foreach (Buff buff in base.Owner.Buffs)
			{
				value[buff] = GetEffectiveFlags(buff.Blueprint);
			}
			foreach (BlueprintBuff item in buffs)
			{
				if (item == null)
				{
					continue;
				}
				BlueprintBuff.Flags[] allFlags = _AllFlags;
				foreach (BlueprintBuff.Flags flags in allFlags)
				{
					if ((add & flags) != 0)
					{
						Mutate(m_Added, item, flags, register);
					}
					if ((remove & flags) != 0)
					{
						Mutate(m_Removed, item, flags, register);
					}
				}
			}
			RaiseFlagsChanged(value);
		}
	}

	private void RaiseFlagsChanged(Dictionary<Buff, BlueprintBuff.Flags> effectiveBefore)
	{
		foreach (Buff buff in base.Owner.Buffs)
		{
			if (effectiveBefore.TryGetValue(buff, out var value) && value != GetEffectiveFlags(buff.Blueprint))
			{
				EventBus.RaiseEvent((IBaseUnitEntity)base.Owner, (Action<IUnitBuffFlagsChangedHandler>)delegate(IUnitBuffFlagsChangedHandler h)
				{
					h.HandleBuffFlagsChanged(buff);
				}, isCheckRuntime: true);
			}
		}
	}

	private void TryRemovePart()
	{
		if (!m_Added.Any() && !m_Removed.Any())
		{
			base.Owner.Remove<UnitPartBuffFlagsOverride>();
		}
	}

	private static void Mutate(MultiSet<(BlueprintBuff, BlueprintBuff.Flags)> set, BlueprintBuff bp, BlueprintBuff.Flags flag, bool register)
	{
		if (register)
		{
			set.Add((bp, flag));
		}
		else
		{
			set.Remove((bp, flag));
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
