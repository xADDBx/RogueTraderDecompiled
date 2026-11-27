using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.Visual.Animation.Kingmaker;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Buffs;

[TypeId("151c0db8bb630d045ade4bbc9932b176")]
public class OverrideLocoMotion : UnitBuffComponentDelegate, IHashable
{
	public UnitAnimationAction LocoMotion;

	protected override void OnActivate()
	{
		base.OnActivate();
		TryOverride();
	}

	protected override void OnPostLoad()
	{
		base.OnPostLoad();
		TryOverride();
	}

	protected override void OnDeactivate()
	{
		base.OnDeactivate();
		if (!base.IsReapplying)
		{
			UnitAnimationManager unitAnimationManager = base.Owner.View?.AnimationManager;
			if (unitAnimationManager != null)
			{
				unitAnimationManager.SuppressCombatMicroIdle = false;
				unitAnimationManager.ResetLocoMotion();
			}
		}
	}

	protected override void OnViewDidAttach()
	{
		base.OnViewDidAttach();
		TryOverride();
	}

	private void TryOverride()
	{
		UnitAnimationManager unitAnimationManager = base.Owner?.View?.AnimationManager;
		if (!(unitAnimationManager == null))
		{
			unitAnimationManager.SuppressCombatMicroIdle = true;
			if (unitAnimationManager.LocoMotionHandle?.Action != LocoMotion)
			{
				unitAnimationManager.ResetLocoMotion();
				unitAnimationManager.ChangeLocoMotion(LocoMotion);
			}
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
