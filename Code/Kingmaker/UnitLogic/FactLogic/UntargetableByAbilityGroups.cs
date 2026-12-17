using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics.Blueprints;
using Kingmaker.UnitLogic.Mechanics.Facts;
using Kingmaker.UnitLogic.Parts;
using Owlcat.Runtime.Core.Utility.EditorAttributes;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[AllowedOn(typeof(BlueprintMechanicEntityFact))]
[TypeId("d59328e9352b61c4abcd28f52e62c82e")]
[ClassInfoBox("Entity is untargetable by single target abilities having one of blocked ability groups. Works on any fact of any entity, destructible objects included")]
public class UntargetableByAbilityGroups : MechanicEntityFactComponentDelegate, IHashable
{
	[SerializeField]
	private List<BlueprintAbilityGroupReference> m_BlockedGroups;

	[SerializeField]
	[Tooltip("If true, immunity will apply to all abilities, except those in Groups.")]
	private bool m_InvertCondition;

	protected override void OnActivateOrPostLoad()
	{
		base.Owner.GetOrCreate<PartUntargetableByAbilityGroups>().Register(base.Fact, this);
	}

	protected override void OnDeactivate()
	{
		base.Owner.GetOptional<PartUntargetableByAbilityGroups>()?.Unregister(base.Fact, this);
	}

	public bool IsBlocked(IEnumerable<BlueprintAbilityGroup> groups)
	{
		return UnitBuffUntargetableByAbilityGroups.IsBlocked(m_BlockedGroups, m_InvertCondition, groups);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
