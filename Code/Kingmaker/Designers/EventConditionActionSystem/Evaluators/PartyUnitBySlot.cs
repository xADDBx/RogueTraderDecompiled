using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Evaluators;

[ComponentName("Evaluators/PartyUnitBySlot")]
[AllowMultipleComponents]
[TypeId("6e8b9ffaba42399419c79f9b70e4209c")]
public class PartyUnitBySlot : AbstractUnitEvaluator
{
	[Tooltip("0 — главный персонаж, 1..N — остальные члены активной партии по порядку (без петов)")]
	[Min(0f)]
	public int Slot;

	protected override AbstractUnitEntity GetAbstractUnitEntityInternal()
	{
		Player player = Game.Instance.Player;
		BaseUnitEntity mainCharacterEntity = player.MainCharacterEntity;
		if (Slot == 0)
		{
			return mainCharacterEntity;
		}
		int num = 0;
		foreach (BaseUnitEntity item in player.Party)
		{
			if (item != mainCharacterEntity && ++num == Slot)
			{
				return item;
			}
		}
		return null;
	}

	public override string GetCaption()
	{
		if (Slot != 0)
		{
			return $"Party slot {Slot}";
		}
		return "Party slot 0 (main character)";
	}
}
