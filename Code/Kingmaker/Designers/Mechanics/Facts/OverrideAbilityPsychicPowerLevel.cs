using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Enums;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[KDB("Пока факт (бафф) активен, меняет эффективный уровень Psychic Power у абилок носителя на заданный. Влияет на всё, что зависит от уровня: разрыв завесы, шанс психических феноменов и перил, чеки и тултипы. Уровень можно как повысить (Minor → Major), так и понизить (Major → Minor).")]
[AllowedOn(typeof(BlueprintUnitFact))]
[TypeId("47f357bd59053284780e5669d932a9c7")]
public class OverrideAbilityPsychicPowerLevel : UnitFactComponentDelegate, IHashable
{
	[KDB("Уровень Psychic Power, который выставляется подходящим абилкам (Minor или Major).")]
	public PsychicPower TargetLevel;

	[KDB("Фильтр по конкретным абилкам. Если и этот список, и список групп пусты — оверрайд действует на все пси-силы носителя.")]
	[SerializeField]
	private BlueprintAbilityReference[] m_Abilities;

	[KDB("Фильтр по группам абилок. Если и этот список, и список абилок пусты — оверрайд действует на все пси-силы носителя.")]
	[SerializeField]
	private BlueprintAbilityGroupReference[] m_Groups;

	public ReferenceArrayProxy<BlueprintAbility> Abilities
	{
		get
		{
			BlueprintReference<BlueprintAbility>[] abilities = m_Abilities;
			return abilities;
		}
	}

	public ReferenceArrayProxy<BlueprintAbilityGroup> Groups
	{
		get
		{
			BlueprintReference<BlueprintAbilityGroup>[] groups = m_Groups;
			return groups;
		}
	}

	public bool Applies(AbilityData ability)
	{
		if (ability?.Blueprint == null || !ability.Blueprint.IsPsykerAbility)
		{
			return false;
		}
		bool flag = Abilities.Length == 0;
		bool flag2 = Groups.Length == 0;
		if (flag && flag2)
		{
			return true;
		}
		if (!flag && Abilities.Contains(ability.Blueprint))
		{
			return true;
		}
		if (!flag2)
		{
			foreach (BlueprintAbilityGroup group in Groups)
			{
				if (ability.AbilityGroups.Contains(group))
				{
					return true;
				}
			}
		}
		return false;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
