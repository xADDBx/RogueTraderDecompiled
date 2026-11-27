using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Mechanics.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.Sound;
using Kingmaker.UnitLogic.Enums;
using Owlcat.QA.Validation;
using Owlcat.Runtime.Core.Utility;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.AreaLogic.Etudes;

[TypeId("f86b544fc58a22d4d9731cb978a4c9dc")]
public class EtudeBracketMusicCueEvents : EtudeBracketTrigger, IMusicUserCueHandler, ISubscriber, IUnitLifeStateChanged, ISubscriber<IAbstractUnitEntity>, IPartyCombatHandler, IHashable
{
	[Serializable]
	public class Entry
	{
		[ValidateNotNull]
		[SerializeReference]
		public MechanicEntityEvaluator Target;

		public AkEventReference Start;

		public AkEventReference Stop;

		[Tooltip("Post Stop on this target when the party enters combat.")]
		public bool StopInCombat;
	}

	[Tooltip("Wwise music user cue name. Empty reacts to every cue.")]
	public string CueName;

	[Tooltip("On the cue Start is posted on every conscious target. Stop is posted on a target that dies or falls unconscious, and on all targets when the etude ends.")]
	public Entry[] Entries;

	protected override void OnExit()
	{
		if (Entries == null)
		{
			return;
		}
		Entry[] entries = Entries;
		foreach (Entry entry in entries)
		{
			if (TryGetTarget(entry, out var target))
			{
				Post(entry.Stop, target);
			}
		}
	}

	public void HandleMusicUserCue(string cueName)
	{
		if (Entries == null || (!string.IsNullOrEmpty(CueName) && CueName != cueName))
		{
			return;
		}
		Entry[] entries = Entries;
		foreach (Entry entry in entries)
		{
			if (TryGetTarget(entry, out var target) && !target.IsDeadOrUnconscious)
			{
				Post(entry.Start, target);
			}
		}
	}

	public void HandleUnitLifeStateChanged(UnitLifeState prevLifeState)
	{
		AbstractUnitEntity abstractUnitEntity = EventInvokerExtensions.AbstractUnitEntity;
		if (Entries == null || abstractUnitEntity == null || !abstractUnitEntity.IsDeadOrUnconscious)
		{
			return;
		}
		Entry[] entries = Entries;
		foreach (Entry entry in entries)
		{
			if (TryGetTarget(entry, out var target) && target == abstractUnitEntity)
			{
				Post(entry.Stop, target);
			}
		}
	}

	public void HandlePartyCombatStateChanged(bool inCombat)
	{
		if (Entries == null || !inCombat)
		{
			return;
		}
		Entry[] entries = Entries;
		foreach (Entry entry in entries)
		{
			if (entry != null && entry.StopInCombat && TryGetTarget(entry, out var target))
			{
				Post(entry.Stop, target);
			}
		}
	}

	private static bool TryGetTarget(Entry entry, out MechanicEntity target)
	{
		target = null;
		if (entry?.Target != null && entry.Target.TryGetValue(out target))
		{
			return target != null;
		}
		return false;
	}

	private static void Post(AkEventReference soundEvent, MechanicEntity target)
	{
		GameObject gameObject = target.View.Or(null)?.gameObject;
		if (soundEvent != null && !(gameObject == null))
		{
			if (gameObject.GetComponent<AudioObject>() == null)
			{
				gameObject.AddComponent<AudioObject>();
			}
			soundEvent.Post(gameObject);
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
