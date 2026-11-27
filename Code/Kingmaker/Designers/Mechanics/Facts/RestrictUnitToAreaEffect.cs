using System;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Parts;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[Serializable]
[AllowedOn(typeof(BlueprintUnitFact))]
[ComponentName("Restrict unit to area effect")]
[TypeId("4c3a3f12f546b934c97b4dfd9db720ea")]
public class RestrictUnitToAreaEffect : UnitFactComponentDelegate, IHashable
{
	[KDB("В бою владелец не может уйти за пределы указанной зоны: путь строится только по её клеткам, и ИИ не рассматривает клетки снаружи. Юнит размером 2x2 должен помещаться в зону целиком, поэтому зоне нужен запас в кольцо клеток. Таргетинг наружу не ограничивается.")]
	[SerializeField]
	private BlueprintAbilityAreaEffectReference m_AreaEffect;

	[CanBeNull]
	public BlueprintAbilityAreaEffectReference AreaEffect => m_AreaEffect;

	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<UnitPartRestrictedToArea>().Register(base.Fact, this);
	}

	protected override void OnDeactivate()
	{
		base.Owner.GetOptional<UnitPartRestrictedToArea>()?.Unregister(base.Fact, this);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
