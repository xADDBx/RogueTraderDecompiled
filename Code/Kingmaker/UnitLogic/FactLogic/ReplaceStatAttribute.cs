using System;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.UnitLogic.Progression.Features;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[Serializable]
[AllowedOn(typeof(BlueprintFeature))]
[AllowedOn(typeof(BlueprintBuff))]
[AllowMultipleComponents]
[TypeId("abc6ff48520749c0b4d161484dd6486f")]
[KDB("Подменяет сам стат (атрибут) - вместо оригинального стата будет подставляться новый атрибут. В качествеоригинального стата здесь можно задавать только атрибуты. Если это будет производный стат (скиллы, сейвы, хитпоинты), то вылетит ошибка. В случае производных статов надо использовать компонент ReplaceBaseStatValue, который подменяет базовый стат (атрибут), от которого скалируется производный.")]
public class ReplaceStatAttribute : ReplaceStat, IHashable
{
	protected override void OnActivateOrPostLoad()
	{
		StatType statType = ReplaceStat.GetStat(m_NewAttribute);
		if (m_OnlyIfHigher)
		{
			statType = (((int)base.Owner.GetStatOptional(base.PreviousAttributeToCompareStat) > (int)base.Owner.GetStatOptional(statType)) ? base.PreviousAttributeToCompareStat : statType);
		}
		if (m_OriginalStat != statType || m_OnlyIfHigher)
		{
			PartStatsContainer required = base.Owner.GetRequired<PartStatsContainer>();
			if (required.OverridenStats.ContainsKey(m_OriginalStat))
			{
				required.RemoveStatOverride(m_OriginalStat, this);
				PFLog.Default.Log($"ReplaceStatAttribute: re-overriding stat {m_OriginalStat} to {statType}");
			}
			required.AddStatOverride(m_OriginalStat, statType, this, base.Fact);
			required.GetStatRaw(m_OriginalStat)?.UpdateValue();
		}
	}

	protected override void OnDeactivate()
	{
		StatType stat = ReplaceStat.GetStat(m_NewAttribute);
		if (m_OriginalStat != stat)
		{
			PartStatsContainer required = base.Owner.GetRequired<PartStatsContainer>();
			required.RemoveStatOverride(m_OriginalStat, this);
			required.GetStatRaw(m_OriginalStat)?.UpdateValue();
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
