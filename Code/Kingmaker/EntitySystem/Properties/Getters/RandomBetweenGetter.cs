using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility.Random;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("83641c58a20a3c54ba13bb3fe32de680")]
public class RandomBetweenGetter : MechanicEntityPropertyGetter, PropertyContextAccessor.IOptionalMechanicContext, PropertyContextAccessor.IOptional, PropertyContextAccessor.IBase
{
	public ContextValue Min;

	public ContextValue Max;

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return $"Random({Min}, {Max})";
	}

	protected override int GetBaseValue()
	{
		MechanicsContext mechanicsContext = this.GetMechanicContext();
		if (!Min.IsValueSimple || !Max.IsValueSimple)
		{
			if (mechanicsContext == null)
			{
				mechanicsContext = base.CurrentEntity.MainFact.MaybeContext;
			}
			if (mechanicsContext == null)
			{
				throw new Exception("Context is missing");
			}
		}
		int num = Min.Calculate(mechanicsContext);
		int num2 = Max.Calculate(mechanicsContext);
		if (num > num2)
		{
			int num3 = num2;
			int num4 = num;
			num = num3;
			num2 = num4;
		}
		return PFStatefulRandom.BaseGetter.Range(num, num2 + 1);
	}
}
