using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.QA;
using Kingmaker.UI.Models.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Facts;
using Kingmaker.UnitLogic.Progression.Features;
using Kingmaker.Utility.DotNetExtensions;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Parts;

public class UnitPartAbilityOverrides : BaseUnitPart, IHiddenUnitFacts, IEntityGainFactHandler<EntitySubscriber>, IEntityGainFactHandler, ISubscriber<IMechanicEntity>, ISubscriber, IEventTag<IEntityGainFactHandler, EntitySubscriber>, IEntityLostFactHandler<EntitySubscriber>, IEntityLostFactHandler, IEventTag<IEntityLostFactHandler, EntitySubscriber>, IHashable
{
	private class OverrideEntry
	{
		public readonly BlueprintAbility From;

		public readonly BlueprintAbility To;

		public readonly UnitFact Fact;

		public readonly BlueprintComponent Component;

		public bool Applied;

		public bool ForceInactive;

		public OverrideEntry(BlueprintAbility from, BlueprintAbility to, UnitFact fact, BlueprintComponent component)
		{
			From = from;
			To = to;
			Fact = fact;
			Component = component;
		}
	}

	private readonly List<OverrideEntry> m_Entries = new List<OverrideEntry>();

	private readonly HashSet<BlueprintFact> m_HiddenFacts = new HashSet<BlueprintFact>();

	private readonly List<OverrideEntry> m_ScratchActive = new List<OverrideEntry>();

	private readonly List<OverrideEntry> m_ScratchPending = new List<OverrideEntry>();

	private bool m_RegisteredInHiddenPart;

	private bool m_Recomputing;

	private bool m_Dirty;

	public BlueprintRace ReplaceRace => null;

	public HashSet<BlueprintFact> Facts => m_HiddenFacts;

	public void Add(BlueprintAbility abilityToOverride, BlueprintAbility overrideWith, UnitFact source, BlueprintComponent sourceComponent)
	{
		if (abilityToOverride == null || overrideWith == null || abilityToOverride == overrideWith)
		{
			PFLog.Default.ErrorWithReport($"UnitPartAbilityOverrides.Add: invalid override {abilityToOverride} -> {overrideWith} ({source})");
		}
		else if (FindEntry(source, sourceComponent) == null)
		{
			m_Entries.Add(new OverrideEntry(abilityToOverride, overrideWith, source, sourceComponent));
			Recompute();
		}
	}

	public void Remove(UnitFact source, BlueprintComponent sourceComponent)
	{
		OverrideEntry overrideEntry = FindEntry(source, sourceComponent);
		if (overrideEntry != null)
		{
			overrideEntry.ForceInactive = true;
			Recompute();
			m_Entries.Remove(overrideEntry);
			if (m_Entries.Empty())
			{
				RemoveSelf();
			}
		}
	}

	public void HandleEntityGainFact(EntityFact fact)
	{
		OnFactChanged(fact);
	}

	public void HandleEntityLostFact(EntityFact fact)
	{
		OnFactChanged(fact);
	}

	private void OnFactChanged(EntityFact fact)
	{
		if (!(fact.Blueprint is BlueprintAbility blueprintAbility))
		{
			return;
		}
		foreach (OverrideEntry entry in m_Entries)
		{
			if (entry.From == blueprintAbility || entry.To == blueprintAbility)
			{
				Recompute();
				break;
			}
		}
	}

	[CanBeNull]
	private OverrideEntry FindEntry(UnitFact source, BlueprintComponent sourceComponent)
	{
		return m_Entries.FirstItem((OverrideEntry entry) => entry.Fact == source && entry.Component == sourceComponent);
	}

	private void Recompute()
	{
		if (m_Recomputing)
		{
			m_Dirty = true;
			return;
		}
		m_Recomputing = true;
		try
		{
			do
			{
				m_Dirty = false;
				RecomputeInternal();
			}
			while (m_Dirty);
		}
		finally
		{
			m_Recomputing = false;
		}
	}

	private void RecomputeInternal()
	{
		List<OverrideEntry> scratchActive = m_ScratchActive;
		scratchActive.Clear();
		bool flag = true;
		while (flag)
		{
			flag = false;
			foreach (OverrideEntry entry in m_Entries)
			{
				if (!entry.ForceInactive && !scratchActive.Contains(entry) && IsFromPresent(entry, scratchActive))
				{
					scratchActive.Add(entry);
					flag = true;
				}
			}
		}
		RevertObsolete(scratchActive);
		ApplyActive(scratchActive);
		scratchActive.Clear();
	}

	private bool IsFromPresent(OverrideEntry entry, List<OverrideEntry> active)
	{
		if (!active.HasItem((OverrideEntry other) => other != entry && other.To == entry.From))
		{
			return IsPresentNatively(entry.From);
		}
		return true;
	}

	private bool IsPresentNatively(BlueprintAbility blueprint)
	{
		Ability ability = base.Owner.Abilities.GetAbility(blueprint);
		if (ability != null)
		{
			return !m_Entries.HasItem((OverrideEntry entry) => entry.To == blueprint && ability.IsFrom(entry.Fact, entry.Component));
		}
		return false;
	}

	private void RevertObsolete(List<OverrideEntry> active)
	{
		List<OverrideEntry> scratchPending = m_ScratchPending;
		scratchPending.Clear();
		foreach (OverrideEntry entry in m_Entries)
		{
			if (entry.Applied && !active.Contains(entry))
			{
				scratchPending.Add(entry);
			}
		}
		DrainInChainOrder(scratchPending, revert: true);
	}

	private void ApplyActive(List<OverrideEntry> active)
	{
		List<OverrideEntry> scratchPending = m_ScratchPending;
		scratchPending.Clear();
		foreach (OverrideEntry item in active)
		{
			if (!item.Applied)
			{
				scratchPending.Add(item);
			}
		}
		DrainInChainOrder(scratchPending, revert: false);
	}

	private void DrainInChainOrder(List<OverrideEntry> pending, bool revert)
	{
		while (pending.Count > 0)
		{
			OverrideEntry overrideEntry = pending.FirstItem((OverrideEntry entry) => !pending.HasItem((OverrideEntry other) => other != entry && ((!revert) ? (other.To == entry.From) : (other.From == entry.To))));
			if (overrideEntry == null)
			{
				PFLog.Default.ErrorWithReport($"UnitPartAbilityOverrides: cyclic override chain on {base.Owner}");
				overrideEntry = pending[0];
			}
			pending.Remove(overrideEntry);
			if (revert)
			{
				RevertEntry(overrideEntry);
			}
			else
			{
				ApplyEntry(overrideEntry);
			}
		}
	}

	private void ApplyEntry(OverrideEntry entry)
	{
		entry.Applied = true;
		m_HiddenFacts.Add(entry.From);
		UpdateHiddenRegistration();
		base.Owner.GetOrCreate<UnitPartForbiddenAbilities>().AddEntry(entry.From, entry.Fact);
		Ability ability = base.Owner.Abilities.GetAbility(entry.From);
		if (base.Owner.Facts.FindBySource(entry.To, entry.Fact, entry.Component) == null)
		{
			MechanicEntityFact fact = entry.To.CreateFact(null, base.Owner, null);
			base.Owner.Facts.Add(fact)?.AddSource(entry.Fact, entry.Component);
		}
		base.Owner.GetAbilityCooldownsOptional()?.TransferAbilityCooldown(entry.From, entry.To);
		Ability ability2 = base.Owner.Abilities.GetAbility(entry.To);
		base.Owner.GetOptional<PartUnitUISettings>()?.ReplaceAbilityInSlot(ability, ability2);
	}

	private void RevertEntry(OverrideEntry entry)
	{
		entry.Applied = false;
		if (!m_Entries.HasItem((OverrideEntry other) => other.Applied && other.From == entry.From))
		{
			m_HiddenFacts.Remove(entry.From);
		}
		UpdateHiddenRegistration();
		base.Owner.GetOptional<UnitPartForbiddenAbilities>()?.RemoveEntry(entry.Fact, entry.From);
		Ability ability = base.Owner.Abilities.GetAbility(entry.To);
		Ability ability2 = base.Owner.Abilities.GetAbility(entry.From);
		base.Owner.GetOptional<PartUnitUISettings>()?.ReplaceAbilityInSlot(ability, ability2);
		base.Owner.GetAbilityCooldownsOptional()?.TransferAbilityCooldown(entry.To, entry.From);
		EntityFact entityFact = base.Owner.Facts.FindBySource(entry.To, entry.Fact, entry.Component);
		if (entityFact != null)
		{
			base.Owner.Facts.Remove(entityFact);
		}
	}

	private void UpdateHiddenRegistration()
	{
		bool flag = m_HiddenFacts.Count > 0;
		if (flag != m_RegisteredInHiddenPart)
		{
			if (flag)
			{
				base.Owner.GetOrCreate<UnitPartHiddenFacts>().Add(this);
			}
			else
			{
				base.Owner.GetOptional<UnitPartHiddenFacts>()?.Remove(this);
			}
			m_RegisteredInHiddenPart = flag;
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
