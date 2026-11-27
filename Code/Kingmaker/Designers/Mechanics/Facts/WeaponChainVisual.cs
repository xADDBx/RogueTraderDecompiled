using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Enums;
using Kingmaker.UnitLogic;
using Kingmaker.View;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[AllowMultipleComponents]
[AllowedOn(typeof(BlueprintUnitFact))]
[TypeId("b9b8e4174259ab148885da5a04f5d2be")]
[KDB("Показывает цепь на оружии владельца, пока оружие в руке. Цепь появляется только на префабах оружия, в которые заранее вложен префаб цепи. Классификации — на каком оружии показывать цепь. Если в обеих руках оружие подходящей классификации, цепь показывается только в основной руке — пока у владельца нет компонента с включённым AllowBothHands.")]
public class WeaponChainVisual : UnitFactComponentDelegate, IHashable
{
	[SerializeField]
	private WeaponClassification[] m_Classifications = new WeaponClassification[0];

	[Tooltip("Show the chain in both hands when both weapons match")]
	public bool AllowBothHands;

	public bool Matches(WeaponClassification classification)
	{
		WeaponClassification[] classifications = m_Classifications;
		for (int i = 0; i < classifications.Length; i++)
		{
			if (classifications[i] == classification)
			{
				return true;
			}
		}
		return false;
	}

	protected override void OnActivate()
	{
		UpdateOwnerWeaponChains();
	}

	protected override void OnDeactivate()
	{
		UpdateOwnerWeaponChains();
	}

	private void UpdateOwnerWeaponChains()
	{
		UnitEntityView view = base.Owner.View;
		if (view != null)
		{
			view.HandsEquipment?.UpdateWeaponChains();
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
