using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Visual.CharacterSystem;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Buffs.Components;

[AllowedOn(typeof(BlueprintBuff))]
[TypeId("50d42cdbebbf61e48a823e3b27c2ddf9")]
[KDB("Пока баф висит, юнит раздет до белья: тело, голова, причёска, бельё и аугменты (включая лорную руку компаньона). Снятие бафа одевает юнита обратно. Переживает загрузку сейва и смену части зоны. Не действует на печёных юнитов (полиморф) и на юнитов с механодендритами (Паскаль).")]
public class UnclotheVisual : UnitBuffComponentDelegate, IHashable
{
	private const string LogTag = "UnclotheVisual";

	protected override void OnActivate()
	{
		if (!base.IsReapplying)
		{
			Unclothe();
		}
	}

	protected override void OnDeactivate()
	{
		if (!base.IsReapplying && base.Owner.View != null && UnitUnclotheUtility.TryGetUnclotheAvatar(base.Owner, "UnclotheVisual", out var avatar))
		{
			UnitUnclotheUtility.Clothe(base.Owner, avatar, "UnclotheVisual");
		}
	}

	protected override void OnViewDidAttach()
	{
		base.OnViewDidAttach();
		Unclothe();
	}

	private void Unclothe()
	{
		if (base.Owner.View != null && UnitUnclotheUtility.TryGetUnclotheAvatar(base.Owner, "UnclotheVisual", out var avatar))
		{
			UnitUnclotheUtility.Unclothe(base.Owner, avatar, "UnclotheVisual");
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
