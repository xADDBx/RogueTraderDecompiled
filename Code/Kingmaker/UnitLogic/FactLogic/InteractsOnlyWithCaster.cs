using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Parts;
using Owlcat.Runtime.Core.Utility.EditorAttributes;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[AllowedOn(typeof(BlueprintBuff))]
[TypeId("2297c9296c3a8be4b80ccd58bd9ec137")]
[ClassInfoBox("Only the caster of this buff may interact with its owner, and the owner may interact with nobody else — the restriction is symmetric. Everyone else is refused, as if the owner were untargetable for them alone. This does not hide the owner: visibility is a separate layer. If the caster cannot be resolved, nobody may interact with the owner.")]
public class InteractsOnlyWithCaster : UnitBuffComponentDelegate, IHashable
{
	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<UnitPartInteractsOnlyWith>().AddEntry(base.Fact, this);
	}

	protected override void OnDeactivate()
	{
		base.Owner.GetOptional<UnitPartInteractsOnlyWith>()?.RemoveEntry(base.Fact, this);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
