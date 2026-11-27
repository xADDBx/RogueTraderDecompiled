using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using UnityEngine;

namespace Kingmaker.Blueprints.Root;

[Serializable]
public class PsyonicTrailHelper
{
	public enum TrailAbilitiesFilter
	{
		All,
		Positive,
		Negative
	}

	public List<BlueprintBuffReference> PsyonicTrails;

	public BlueprintBuffReference InTrailBuff;

	public BlueprintAbilityReference MiraculistInnatePositiveAbility;

	public BlueprintAbilityReference MiraculistInnateNegativeAbility;

	public BlueprintAbilityReference MiraculistInnateAbilityTutorial;

	[Header("Pyromancy Abilities")]
	public BlueprintBuffReference PyromancyTrail;

	public List<BlueprintAbilityReference> PyromancyPositiveAbilities;

	public List<BlueprintAbilityReference> PyromancyNegativeAbilities;

	[Header("Divine Abilities")]
	public BlueprintBuffReference DivineTrail;

	public List<BlueprintAbilityReference> DivinePositiveAbilities;

	public List<BlueprintAbilityReference> DivineNegativeAbilities;

	[Header("Sanctic Abilities")]
	public BlueprintBuffReference SancticTrail;

	public List<BlueprintAbilityReference> SancticPositiveAbilities;

	public List<BlueprintAbilityReference> SancticNegativeAbilities;

	[Header("Warp Abilities")]
	public BlueprintBuffReference WarpTrail;

	public List<BlueprintAbilityReference> WarpPositiveAbilities;

	public List<BlueprintAbilityReference> WarpNegativeAbilities;

	public BlueprintBuff GetCasterTrail(MechanicEntity caster)
	{
		if (caster == null || PsyonicTrails == null)
		{
			return null;
		}
		return PsyonicTrails.Select((BlueprintBuffReference t) => t.Get()).FirstOrDefault((BlueprintBuff t) => t != null && caster.Buffs?.Get(t) != null);
	}

	public List<BlueprintAbility> GetAbilitiesList(BlueprintBuff trailBuff, TrailAbilitiesFilter filter)
	{
		if (trailBuff == null)
		{
			return null;
		}
		if (trailBuff.AssetGuidThreadSafe == PyromancyTrail?.Get()?.AssetGuidThreadSafe)
		{
			return CollectAbilities(PyromancyPositiveAbilities, PyromancyNegativeAbilities, filter);
		}
		if (trailBuff.AssetGuidThreadSafe == DivineTrail?.Get()?.AssetGuidThreadSafe)
		{
			return CollectAbilities(DivinePositiveAbilities, DivineNegativeAbilities, filter);
		}
		if (trailBuff.AssetGuidThreadSafe == SancticTrail?.Get()?.AssetGuidThreadSafe)
		{
			return CollectAbilities(SancticPositiveAbilities, SancticNegativeAbilities, filter);
		}
		if (trailBuff.AssetGuidThreadSafe == WarpTrail?.Get()?.AssetGuidThreadSafe)
		{
			return CollectAbilities(WarpPositiveAbilities, WarpNegativeAbilities, filter);
		}
		return null;
	}

	public bool TryGetTrailAbilitiesFilter(BlueprintAbility ability, out TrailAbilitiesFilter filter)
	{
		filter = TrailAbilitiesFilter.All;
		if (ability == null)
		{
			return false;
		}
		if (ability == MiraculistInnatePositiveAbility?.Get())
		{
			filter = TrailAbilitiesFilter.Positive;
			return true;
		}
		if (ability == MiraculistInnateNegativeAbility?.Get() || ability == MiraculistInnateAbilityTutorial?.Get())
		{
			filter = TrailAbilitiesFilter.Negative;
			return true;
		}
		return false;
	}

	private static List<BlueprintAbility> CollectAbilities(List<BlueprintAbilityReference> positive, List<BlueprintAbilityReference> negative, TrailAbilitiesFilter filter)
	{
		List<BlueprintAbility> list = new List<BlueprintAbility>();
		if (filter != TrailAbilitiesFilter.Negative)
		{
			AddAbilities(list, positive);
		}
		if (filter != TrailAbilitiesFilter.Positive)
		{
			AddAbilities(list, negative);
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return list;
	}

	private static void AddAbilities(List<BlueprintAbility> result, List<BlueprintAbilityReference> references)
	{
		if (references == null)
		{
			return;
		}
		foreach (BlueprintAbilityReference reference in references)
		{
			BlueprintAbility blueprintAbility = reference?.Get();
			if (blueprintAbility != null)
			{
				result.Add(blueprintAbility);
			}
		}
	}
}
