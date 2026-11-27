using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[KDB("В фазе расстановки отряд нельзя ставить на клетки внутри зоны, пока зона активна. Клетки за зоной остаются доступны для расстановки. Юнит, начавший бой внутри зоны, может в ней остаться. Действует и на юнитов, которым разрешено вставать рядом с врагами. Зона с OnceOnly выключается после первого вошедшего в неё юнита и перестаёт запрещать.")]
[AllowedOn(typeof(BlueprintScriptZone))]
[TypeId("744caa567ce0db04f9794210b8dbdfea")]
public class ScriptZoneNoDeployment : EntityFactComponentDelegate, IHashable
{
	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
