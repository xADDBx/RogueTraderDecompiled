using System.Collections.Generic;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Augments;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.StateHasher.Hashers;
using Newtonsoft.Json;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[AllowedOn(typeof(BlueprintUnitFact))]
[KDB("Снимает с юнита все аугменты, кроме дефолтных. В слоты, где аугмент был установлен, встают дефолтные аугменты. Когда факт снимается, юнит получает свои аугменты обратно в те же слоты (Overdrive абилка сбрасывается).")]
[TypeId("4b3ca5a730d214642b64bffe04a8e2c0")]
public class RemoveAllAugments : UnitFactComponentDelegate, IHashable
{
	public class Data : IEntityFactComponentSavableData, IHashable
	{
		[JsonProperty]
		public List<Entry> Augments = new List<Entry>();

		public override Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			Hash128 val = base.GetHash128();
			result.Append(ref val);
			List<Entry> augments = Augments;
			if (augments != null)
			{
				for (int i = 0; i < augments.Count; i++)
				{
					Hash128 val2 = ClassHasher<Entry>.GetHash128(augments[i]);
					result.Append(ref val2);
				}
			}
			return result;
		}
	}

	public class Entry : IHashable
	{
		[JsonProperty]
		public BlueprintAugmentSlot Slot;

		[JsonProperty]
		public BlueprintItemAugment Augment;

		public virtual Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			Hash128 val = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(Slot);
			result.Append(ref val);
			Hash128 val2 = Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(Augment);
			result.Append(ref val2);
			return result;
		}
	}

	protected override void OnFactAttached()
	{
		base.OnFactAttached();
		UnitAugments unitAugments = base.Owner.GetBodyOptional()?.Augments;
		if (unitAugments == null)
		{
			return;
		}
		Data data = base.Fact.RequestSavableData<Data>(this);
		using (ContextData<ItemsCollection.SuppressEvents>.Request())
		{
			foreach (AugmentSlot value in unitAugments.Slots.Values)
			{
				if (value.HasItem && !value.IsDefaultAugmentEquipped)
				{
					data.Augments.Add(new Entry
					{
						Slot = value.Blueprint,
						Augment = value.ItemBlueprint
					});
				}
			}
			foreach (Entry augment in data.Augments)
			{
				UnequipAugment(unitAugments.Slots[augment.Slot]);
			}
		}
	}

	protected override void OnFactDetached()
	{
		base.OnFactDetached();
		UnitAugments unitAugments = base.Owner.GetBodyOptional()?.Augments;
		if (unitAugments == null)
		{
			return;
		}
		foreach (Entry augment in base.Fact.RequestSavableData<Data>(this).Augments)
		{
			if (augment.Augment != null && augment.Slot != null && unitAugments.Slots.TryGetValue(augment.Slot, out var value))
			{
				value.InsertItem(augment.Augment.CreateEntity(), force: true);
			}
		}
	}

	private static void UnequipAugment(AugmentSlot slot)
	{
		ItemEntity maybeItem = slot.MaybeItem;
		if (maybeItem != null)
		{
			maybeItem.OnWillUnequip();
			maybeItem.Dispose();
			maybeItem.Collection?.Extract(maybeItem);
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
