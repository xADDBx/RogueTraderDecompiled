using System;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.UnitLogic.Progression.Features;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[Serializable]
[AllowedOn(typeof(BlueprintFeature))]
[AllowMultipleComponents]
[TypeId("547decea8a90414eb6dedb6ac9053ec9")]
[KDB("Подменяет атрибут, от которого скалируется производный стат (скиллы, сейвы, хитпоинты). При этом ранги самого производного стата сохраняются. Если оригинальный стат здесь - это атрибут, то компонент ничего не делает. В таком случае надо использовать компонент ReplaceStatAttribute.")]
public class ReplaceBaseStatValue : ReplaceStat, IHashable
{
	protected override void OnActivateOrPostLoad()
	{
		if (m_OriginalStat.IsAttribute())
		{
			return;
		}
		PartStatsContainer required = base.Owner.GetRequired<PartStatsContainer>();
		StatType baseStatType = required.Container.GetBaseStatType(m_OriginalStat);
		StatType statType = ReplaceStat.GetStat(m_NewAttribute);
		if (m_OnlyIfHigher)
		{
			statType = (((int)base.Owner.GetStatOptional(base.PreviousAttributeToCompareStat) > (int)base.Owner.GetStatOptional(statType)) ? base.PreviousAttributeToCompareStat : statType);
		}
		if (baseStatType.IsAttribute() && (baseStatType != statType || m_OnlyIfHigher))
		{
			if (required.OverridenBaseStat.ContainsKey(m_OriginalStat))
			{
				required.RemoveBaseStatOverride(m_OriginalStat, this);
				PFLog.Default.Log($"ReplaceBaseStatValue: overriding base stat of {m_OriginalStat} to {statType}");
			}
			required.AddBaseStatOverride(m_OriginalStat, statType, this, base.Fact);
			base.Owner.GetStatOptional(m_OriginalStat)?.UpdateValue();
		}
	}

	protected override void OnDeactivate()
	{
		if (!m_OriginalStat.IsAttribute())
		{
			base.Owner.GetRequired<PartStatsContainer>().RemoveBaseStatOverride(m_OriginalStat, this);
			base.Owner.GetStatOptional(m_OriginalStat)?.UpdateValue();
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
