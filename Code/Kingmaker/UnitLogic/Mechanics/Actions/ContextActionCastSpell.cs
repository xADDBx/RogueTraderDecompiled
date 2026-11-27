using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility.Attributes;
using UnityEngine;
using UnityEngine.Serialization;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("2f9cfff2340b8c344ab4fd92c2eb61f2")]
public class ContextActionCastSpell : ContextAction
{
	[SerializeField]
	[FormerlySerializedAs("Spell")]
	private BlueprintAbilityReference m_Spell;

	public bool OverrideDC;

	[ShowIf("OverrideDC")]
	public ContextValue DC;

	public bool OverrideSpellLevel;

	[ShowIf("OverrideSpellLevel")]
	public ContextValue SpellLevel;

	public bool CastByTarget;

	[Tooltip("Enables animation for casting and initiates full UseAbility command instead of simply triggering cast rule")]
	public bool UseFullAbilityCastCycle;

	[Tooltip("Cast as forced: skips the ability's own availability (cooldown, momentum, action points, InCombatOnly and every other caster restriction) and the validity of the target. Works on both paths - the direct cast rule and the full cast cycle. The full cycle still refuses a Dead target (unless the ability has CanCastToDeadTarget or targets a point), an item ability out of charges, and a caster who is prone or cannot act. With UseFullAbilityCastCycle the cast falls back to the direct rule when the caster is dead or unconscious (its command queue is not executed)")]
	public bool CastAsForced;

	public BlueprintAbility Spell => m_Spell?.Get();

	public override string GetCaption()
	{
		return $"Cast spell {Spell}" + (OverrideDC ? $" DC: {DC}" : "") + (OverrideSpellLevel ? $" SL: {SpellLevel}" : "");
	}

	protected override void RunAction()
	{
		MechanicEntity mechanicEntity = (CastByTarget ? base.Target.Entity : base.Context.MaybeCaster);
		if (mechanicEntity == null)
		{
			Element.LogError(this, "Caster is missing");
			return;
		}
		AbilityData abilityData = mechanicEntity.Facts.Get<Ability>(Spell)?.Data ?? new AbilityData(Spell, mechanicEntity);
		int? overrideDC = abilityData.OverrideDC;
		int? overrideSpellLevel = abilityData.OverrideSpellLevel;
		try
		{
			if (OverrideDC)
			{
				abilityData.OverrideDC = DC.Calculate(base.Context);
			}
			if (OverrideSpellLevel)
			{
				abilityData.OverrideSpellLevel = SpellLevel.Calculate(base.Context);
			}
			bool flag = CastAsForced && mechanicEntity.IsDeadOrUnconscious;
			if (UseFullAbilityCastCycle && !flag)
			{
				PartUnitCommands commandsOptional = mechanicEntity.GetCommandsOptional();
				if (commandsOptional != null)
				{
					UnitUseAbilityParams cmdParams = new UnitUseAbilityParams(abilityData, base.Target)
					{
						IgnoreCooldown = true,
						FreeAction = true,
						ForcedCast = CastAsForced
					};
					commandsOptional.AddToQueue(cmdParams);
					return;
				}
			}
			RulePerformAbility obj = new RulePerformAbility(abilityData, base.Target)
			{
				IgnoreCooldown = true,
				ForceFreeAction = true,
				IsCutscene = CastAsForced
			};
			Rulebook.Trigger(obj);
			obj.Context.RewindActionIndex();
		}
		finally
		{
			abilityData.OverrideDC = overrideDC;
			abilityData.OverrideSpellLevel = overrideSpellLevel;
		}
	}
}
