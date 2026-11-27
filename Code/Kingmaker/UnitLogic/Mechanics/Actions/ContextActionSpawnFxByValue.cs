using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.Visual.Particles;
using UnityEngine;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("5973b2e61f8dd22468484701334d09c7")]
[KDB("Играет один FX из таблицы — тот, который выбран по числу из Key. То же, что ContextActionSpawnFx, только префаб не один, а по одному на каждое значение: вместо лесенки Conditional со сравнениями получается одна таблица. FX разовый и ничего не запоминает; если нужен FX, который живёт на арии и переключается каналами — это ContextActionSetAreaEffectFxSlot.")]
public class ContextActionSpawnFxByValue : ContextAction, IResourcesHolder
{
	[KDB("Число, по которому выбирается префаб из таблицы. Если запись одна, она играет при любом значении и Key заполнять не надо.")]
	public ContextValue Key;

	[KDB("Префаб на каждое значение Key. Порядок не важен: берётся запись с наибольшим Threshold, который не больше Key; если такой нет — самая маленькая. Если в найденной записи префаб не выставлен, экшн ничего не играет и пишет ошибку в консоль: префаб соседней записи не подставляется. Пустой список не играет ничего.")]
	public FxByValueTable.Entry[] Entries = Array.Empty<FxByValueTable.Entry>();

	public override string GetCaption()
	{
		string arg = Key?.ToString() ?? "0";
		FxByValueTable.Entry[] entries = Entries;
		return $"Spawn FX by {arg} ({((entries != null) ? entries.Length : 0)} variant(s))";
	}

	protected override void RunAction()
	{
		if (base.Context.DisableFx)
		{
			return;
		}
		int num = Key?.Calculate(base.Context) ?? 0;
		FxByValueTable.Entry entry = FxByValueTable.GetEntry(Entries, num);
		if (entry == null)
		{
			return;
		}
		if (!entry.HasFx)
		{
			PFLog.Default.Error(string.Format("{0} ({1}): the entry for Key {2} (threshold ", "ContextActionSpawnFxByValue", name, num) + $"{entry.Threshold}) has no FX prefab, so nothing plays.");
			return;
		}
		GameObject gameObject = entry.Fx.Load();
		if (!(gameObject == null))
		{
			if (base.Target.Entity != null)
			{
				FxHelper.SpawnFxOnEntity(gameObject, base.Target.Entity.View);
			}
			else
			{
				FxHelper.SpawnFxOnPoint(gameObject, base.Target.Point);
			}
		}
	}
}
