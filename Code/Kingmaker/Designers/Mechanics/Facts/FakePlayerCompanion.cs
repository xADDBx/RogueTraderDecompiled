using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[KDB("Помечает юнита как фейкового компаньона для расчета вундов (хп) по формуле для персонажа игрока (по уровню и Toughness) вне зависимости от текущей фракции.")]
[AllowedOn(typeof(BlueprintUnit))]
[ComponentName("Unit/FakePlayerCompanion")]
[TypeId("1a774be2c905dd244a272d332234c318")]
public class FakePlayerCompanion : UnitFactComponentDelegate, IHashable
{
	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
