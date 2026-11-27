using System;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Progression.Features;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[Serializable]
[AllowedOn(typeof(BlueprintFeature))]
[KDB("Юниты с этим компонентом ходят подряд одним блоком. Место блока в очереди задаёт юнит с самой высокой инициативой среди них.")]
[TypeId("f7d4a6a42a061d74a9818f1ce15c7dfc")]
public class InitiativeBlock : UnitFactComponentDelegate, IHashable
{
	[KDB("Делает порядок внутри блока случайным. Без галочки - по убыванию инициативы.")]
	public bool RandomizeOrder;

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
