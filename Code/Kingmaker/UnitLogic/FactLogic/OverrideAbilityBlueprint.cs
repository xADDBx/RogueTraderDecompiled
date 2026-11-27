using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.UnitLogic.Progression.Features;
using Owlcat.QA.Validation;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[Serializable]
[KDB("Пока висит эта фича, подменяет одну абилку на другую: заданная абилка (AbilityToOverride) скрывается и запрещается к касту, а вместо неё выдаётся другая (OverrideWith) на той же позиции в панели быстрого доступа, с переносом остатка кулдауна. Подмена активна только пока у юнита есть исходная абилка: при её потере или снятии фичи заменяющая абилка убирается, а исходная возвращается. Позиция в панели сохраняется автоматически — дополнительная настройка блюпринтов не нужна. Подмены на разных фичах выстраиваются в цепочки (A1→A2→A3) независимо от порядка получения фич — логику применяет UnitPartAbilityOverrides.")]
[ComponentName("Override ability blueprint")]
[AllowedOn(typeof(BlueprintFeature))]
[TypeId("9449875ed4c2a1643a5499ba8cbe2977")]
public class OverrideAbilityBlueprint : UnitFactComponentDelegate, IHashable
{
	[KDB("Исходная абилка, которую нужно подменить. Подмена срабатывает, только пока эта абилка есть у юнита.")]
	[SerializeField]
	[ValidateNotNull]
	private BlueprintAbilityReference m_AbilityToOverride;

	[KDB("Абилка, которая выдаётся взамен исходной на время действия фичи.")]
	[SerializeField]
	[ValidateNotNull]
	private BlueprintAbilityReference m_OverrideWith;

	public BlueprintAbility AbilityToOverride => m_AbilityToOverride;

	public BlueprintAbility OverrideWith => m_OverrideWith;

	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<UnitPartAbilityOverrides>().Add(AbilityToOverride, OverrideWith, base.Fact, this);
	}

	protected override void OnDeactivate()
	{
		base.Owner.GetOptional<UnitPartAbilityOverrides>()?.Remove(base.Fact, this);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
