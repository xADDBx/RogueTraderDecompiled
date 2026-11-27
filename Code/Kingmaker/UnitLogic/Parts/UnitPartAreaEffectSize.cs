using System.Collections.Generic;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility.DotNetExtensions;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public class UnitPartAreaEffectSize : UnitPart, IHashable
{
	private readonly List<(EntityFactComponent Runtime, IncreaseAreaEffectSize Component)> m_Entries = new List<(EntityFactComponent, IncreaseAreaEffectSize)>();

	public void Add(IncreaseAreaEffectSize component)
	{
		m_Entries.Add((component.Runtime, component));
		RefreshAreas();
	}

	public void Remove(IncreaseAreaEffectSize component)
	{
		m_Entries.Remove((component.Runtime, component));
		RefreshAreas();
		RemoveSelfIfEmpty();
	}

	public int GetRadiusBonus(BlueprintAbilityAreaEffect blueprint)
	{
		int num = 0;
		foreach (var entry in m_Entries)
		{
			using (entry.Runtime.RequestEventContext())
			{
				num += entry.Component.GetRadiusBonus(blueprint);
			}
		}
		return num;
	}

	public void ApplyTo(AreaEffectEntity area)
	{
		if (area == null || area.Context?.MaybeCaster != base.Owner)
		{
			return;
		}
		int radiusBonus = GetRadiusBonus(area.Blueprint);
		if (radiusBonus != 0)
		{
			AoEPattern pattern = area.Blueprint.Pattern;
			if (pattern != null && pattern.IsCustom)
			{
				PFLog.Default.Error("IncreaseAreaEffectSize: area effect '" + area.Blueprint.name + "' uses a Custom pattern — radius bonus " + $"{radiusBonus} is ignored. Use a radius-parameterized pattern (Circle/Cone/Ray/Sector).");
				return;
			}
		}
		area.SetRadiusBonus(radiusBonus);
	}

	private void RefreshAreas()
	{
		foreach (AreaEffectEntity areaEffect in Game.Instance.State.AreaEffects)
		{
			ApplyTo(areaEffect);
		}
	}

	private void RemoveSelfIfEmpty()
	{
		if (m_Entries.Empty())
		{
			RemoveSelf();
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
