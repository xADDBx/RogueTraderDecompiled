using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Properties.BaseGetter;

namespace Kingmaker.EntitySystem.Properties.Getters;

[Serializable]
[KDB("Геттер: возвращает 1, если надетое в основной руке оружие держится двумя руками, иначе 0 — пригоден как булев\r\nфлаг в формулах. Читает РАНТАЙМ-состояние надетого оружия (HoldInTwoHands), а не оружие сработавшей абилки,\r\nпоэтому флаг резолвится и для не-оружейных абилок. Нет надетого оружия → 0 (одноручное).")]
[TypeId("9f98cb34570177d4688379e9518cd658")]
public class EquippedWeaponIsTwoHandedGetter : MechanicEntityPropertyGetter
{
	protected override string GetInnerCaption(bool useLineBreaks)
	{
		return "Equipped weapon is two-handed (1/0)";
	}

	protected override int GetBaseValue()
	{
		if (!(base.CurrentEntity?.GetPrimaryHandWeapon()?.HoldInTwoHands).GetValueOrDefault())
		{
			return 0;
		}
		return 1;
	}
}
