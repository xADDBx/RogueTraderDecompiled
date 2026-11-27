using System;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[AllowMultipleComponents]
[AllowedOn(typeof(BlueprintUnitFact))]
[TypeId("173d5cfc752901347bb66452ed2138a3")]
[KDB("Аддитивно меняет радиус персистентного AreaEffect-а, заспавненного носителем фичи. Бонус знаковый (может быть отрицательным) и применяется ДИНАМИЧЕСКИ: уже заспавненная ария растёт/уменьшается прямо в рантайме (например, вместе с завесой); работает и для новых арий. Бонусы нескольких таких компонентов суммируются. Действует только на radius-паттерны (Circle/Cone/Ray/Sector); для Custom-паттерна игнорируется.")]
public class IncreaseAreaEffectSize : UnitFactComponentDelegate, IHashable
{
	[KDB("Условие-гейт. Пока оно выполнено — компонент добавляет Bonus к радиусу; пересчитывается на RecalculateSelf.")]
	public RestrictionCalculator Restriction = new RestrictionCalculator();

	[KDB("Знаковая аддитивная добавка к радиусу (может быть отрицательной). Суммируется с бонусами других компонентов IncreaseAreaEffectSize на носителе.")]
	public ContextValue Bonus;

	[SerializeField]
	[KDB("AreaEffect-ы, на радиус которых распространяется бонус.")]
	private BlueprintAbilityAreaEffectReference[] m_AreaEffects = Array.Empty<BlueprintAbilityAreaEffectReference>();

	public ReferenceArrayProxy<BlueprintAbilityAreaEffect> AreaEffects
	{
		get
		{
			BlueprintReference<BlueprintAbilityAreaEffect>[] areaEffects = m_AreaEffects;
			return areaEffects;
		}
	}

	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<UnitPartAreaEffectSize>().Add(this);
	}

	protected override void OnDeactivate()
	{
		base.Owner.GetOptional<UnitPartAreaEffectSize>()?.Remove(this);
	}

	public int GetRadiusBonus(BlueprintAbilityAreaEffect blueprint)
	{
		if (Bonus == null || !AreaEffects.Contains(blueprint) || !Restriction.IsPassed(base.Fact))
		{
			return 0;
		}
		return Bonus.Calculate(base.Context);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
