using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic.Enums;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[KDB("Геттер: возвращает 1, если у выбранной цели есть указанное состояние (UnitCondition, напр. Prone), иначе 0 —\r\nпригоден как булев флаг в формулах. Цель выбирается через поле Target (по умолчанию текущая цель).")]
[TypeId("0370a648a6801644e8f4ffaa6d3e7189")]
public class TargetHasUnitConditionGetter : MechanicEntityPropertyGetter, PropertyContextAccessor.IOptionalTargetByType, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase
{
	[KDB("Состояние (UnitCondition), наличие которого проверяется у цели (напр. Prone, Stunned).")]
	public UnitCondition Condition;

	[KDB("Какую цель проверять (по умолчанию текущая цель действия).")]
	public PropertyTargetType Target = PropertyTargetType.CurrentTarget;

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return $"{Target.ToShortString()} has condition {Condition}";
	}

	protected override int GetBaseValue()
	{
		MechanicEntity obj = this.GetTargetByType(Target) as MechanicEntity;
		if (obj == null || !obj.HasCondition(Condition))
		{
			return 0;
		}
		return 1;
	}
}
