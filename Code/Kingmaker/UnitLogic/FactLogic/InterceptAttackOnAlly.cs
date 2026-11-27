using System;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[Serializable]
[ComponentName("Intercept attack on ally")]
[AllowedOn(typeof(BlueprintBuff))]
[TypeId("9084f88aa8ab0ad4eb8d18db905dec36")]
[KDB("Владелец перехватывает атаки врагов по союзникам: подбегает и принимает удар на себя. Одиночная атака перенаправляется на владельца. При АоЕ-атаке владелец вбегает в клетку ближайшего союзника в зоне поражения и выталкивает его за её пределы, а удар достаётся владельцу; за одну атаку спасается один союзник. АоЕ-удар атакой возможности или overwatch не перехватывается.")]
public class InterceptAttackOnAlly : UnitFactComponentDelegate, IHashable
{
	private const int DefaultRangeInCells = 3;

	[KDB("Какие атаки перехватываются (контекст — атакующий и его абилка). Пустой Restriction пропускает любые.")]
	public RestrictionCalculator Restriction = new RestrictionCalculator();

	[KDB("Каких союзников защищает владелец (контекст — союзник).")]
	public RestrictionCalculator AllyRestriction = new RestrictionCalculator();

	[KDB("Дистанция до союзника в клетках, по прямой и без учёта стен: путь до него может оказаться длиннее.")]
	public ContextValue RangeInCells = 3;

	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<UnitPartInterceptAttackOnAlly>().Register(base.Fact, this);
	}

	protected override void OnDeactivate()
	{
		base.Owner.GetOptional<UnitPartInterceptAttackOnAlly>()?.Unregister(base.Fact, this);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
