using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.Attributes;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[Serializable]
[KDB("Пока висит эта фича, добавляет и/или убирает флаги (StayOnDeath, HiddenInUi и т.д.) у баффов перечисленных блюпринтов на владельце фичи. Порядок получения баффа и фичи не важен: флаги применяются и к уже висящим баффам, и к полученным позже. Снятие фичи возвращает флаги к дефолтам блюпринта — дефолтные флаги самого баффа при этом не теряются. Несколько фич с одинаковым эффектом складываются (снятие одной не ломает вторую); при конфликте добавления и убирания одного флага убирание побеждает. Логику применяет UnitPartBuffFlagsOverride.")]
[ComponentName("Override buff flags")]
[AllowedOn(typeof(BlueprintUnitFact))]
[TypeId("3232adbbd5b048349b1f8b6d7193cc56")]
public class OverrideBuffFlags : UnitFactComponentDelegate, IHashable
{
	[KDB("Баффы, флаги которых модифицируются, пока висит фича. Действует только на баффы владельца фичи.")]
	[SerializeField]
	private BlueprintBuffReference[] m_Buffs = new BlueprintBuffReference[0];

	[KDB("Флаги, которые добавляются перечисленным баффам. NeedsNoVisual добавлять бессмысленно — в рантайме этот флаг никем не читается.")]
	[EnumFlagsAsButtons]
	public BlueprintBuff.Flags AddFlags;

	[KDB("Флаги, которые убираются у перечисленных баффов. При конфликте с AddFlags (в этой или другой фиче) убирание побеждает.")]
	[EnumFlagsAsButtons]
	public BlueprintBuff.Flags RemoveFlags;

	public ReferenceArrayProxy<BlueprintBuff> Buffs
	{
		get
		{
			BlueprintReference<BlueprintBuff>[] buffs = m_Buffs;
			return buffs;
		}
	}

	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<UnitPartBuffFlagsOverride>().Register(Buffs, AddFlags, RemoveFlags);
	}

	protected override void OnDeactivate()
	{
		UnitPartBuffFlagsOverride optional = base.Owner.GetOptional<UnitPartBuffFlagsOverride>();
		if (optional == null)
		{
			PFLog.Default.Error("UnitPartBuffFlagsOverride is missing");
		}
		else
		{
			optional.Unregister(Buffs, AddFlags, RemoveFlags);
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
