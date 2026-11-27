using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Properties.BaseGetter;
using Kingmaker.UnitLogic.Abilities.Components.AreaEffects;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[TypeId("db760bc00db15b549a28739de856a782")]
[KDB("Эффективный радиус в клетках той арии, в чьём списке экшнов идёт вычисление: радиус блюпринта плюс бонусы к размеру. Вне арии возвращает 0.")]
public class AreaEffectEffectiveRadiusGetter : PropertyGetter
{
	protected override int GetBaseValue()
	{
		return (ContextData<AreaEffectContextData>.Current?.Entity?.CurrentEffectivePatternRadius).GetValueOrDefault();
	}

	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Area Effect Effective Radius";
	}
}
