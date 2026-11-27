using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Components.AreaEffects;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("40a936e37b39e224c9bce13b746e4eaf")]
[KDB("Ставит в один FX-канал арии префаб, выбранный по числу из Key. Работает только внутри списков экшнов арии (например AreaEffectLifecycleTrigger) — ей нужна ария из контекста. Каналы независимы друг от друга и переключаются по отдельности; состояние каналов хранится на арии и попадает в сейв.")]
public class ContextActionSetAreaEffectFxSlot : ContextAction, IResourcesHolder
{
	[KDB("Канал, в который ставится префаб. Default — тот же канал, что занимает поле Fx самой арии. Каналы играют одновременно.")]
	public AreaEffectFxSlot Slot;

	[KDB("Число, по которому выбирается префаб из таблицы. Если запись одна, она играет при любом значении и Key заполнять не надо.")]
	public ContextValue Key;

	[KDB("Префаб на каждое значение Key. Порядок не важен: берётся запись с наибольшим Threshold, который не больше Key; если такой нет — самая маленькая. Если в найденной записи префаб не выставлен, экшн не трогает канал и пишет ошибку в консоль: префаб соседней записи не подставляется. Пустой список очищает канал.")]
	public FxByValueTable.Entry[] Entries = Array.Empty<FxByValueTable.Entry>();

	public override string GetCaption()
	{
		object arg = Slot;
		string arg2 = Key?.ToString() ?? "0";
		FxByValueTable.Entry[] entries = Entries;
		return $"Set area effect FX slot {arg} by {arg2} ({((entries != null) ? entries.Length : 0)} variant(s))";
	}

	protected override void RunAction()
	{
		AreaEffectEntity areaEffectEntity = ContextData<AreaEffectContextData>.Current?.Entity;
		if (areaEffectEntity == null)
		{
			PFLog.Default.Error("ContextActionSetAreaEffectFxSlot (" + name + "): no area effect in the context. This action only works inside an area effect's action list.");
			return;
		}
		int num = Key?.Calculate(base.Context) ?? 0;
		FxByValueTable.Entry entry = FxByValueTable.GetEntry(Entries, num);
		if (entry != null && !entry.HasFx)
		{
			PFLog.Default.Error(string.Format("{0} ({1}): the entry for Key {2} (threshold ", "ContextActionSetAreaEffectFxSlot", name, num) + $"{entry.Threshold}) has no FX prefab, so slot {Slot} is left as it is.");
			return;
		}
		PrefabLink prefabLink = entry?.Fx;
		string text = (string.IsNullOrEmpty(prefabLink?.AssetId) ? null : prefabLink.AssetId);
		AreaEffectFxSlotsPart areaEffectFxSlotsPart = areaEffectEntity.GetOptional<AreaEffectFxSlotsPart>();
		if (areaEffectFxSlotsPart == null)
		{
			if (text == null && Slot != 0)
			{
				return;
			}
			areaEffectFxSlotsPart = areaEffectEntity.GetOrCreate<AreaEffectFxSlotsPart>();
		}
		areaEffectFxSlotsPart.Set(Slot, text);
		if (areaEffectEntity.View != null)
		{
			areaEffectEntity.View.ApplyFxSlot(Slot, prefabLink);
		}
	}
}
