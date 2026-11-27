using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Parts;
using Owlcat.QA.Validation;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[AllowedOn(typeof(BlueprintUnitFact))]
[AllowMultipleComponents]
[TypeId("77e1fd7938294067ac728652d4cac6a7")]
public class PassThroughMarkedUnits : UnitFactComponentDelegate, IHashable
{
	[SerializeField]
	[ValidateNotNull]
	[KDB("Владелец может перемещаться через юнитов с указанным фактом, но не может останавливаться в них.")]
	private BlueprintUnitFactReference _mark;

	public BlueprintUnitFact Mark => _mark?.Get();

	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<UnitPartPassThroughMarkedUnits>().RegisterMark(Mark);
	}

	protected override void OnDeactivate()
	{
		base.Owner.GetOptional<UnitPartPassThroughMarkedUnits>()?.UnregisterMark(Mark);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
