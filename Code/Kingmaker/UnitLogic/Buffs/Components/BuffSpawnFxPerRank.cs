using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.Particles;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.Buffs.Components;

[KDB("Визуал, зависящий от количества стаков бафа. Пока баф висит, горит Base Fx. На каждый стак горит свой элемент Rank Fx: первый стак — первый элемент, второй — второй и т.д. Стаков больше, чем элементов, — лишние стаки ничего не добавляют. При потере стака его FX гаснет и на его месте проигрывается Rank End Fx, при снятии бафа целиком — Rank End Fx на каждом ещё горящем стаке и Base End Fx. Работает вместе с Fx On Start бафа, не заменяя его.")]
[AllowedOn(typeof(BlueprintBuff))]
[ComponentName("Buffs/BuffSpawnFxPerRank")]
[TypeId("2b51f740d92725546b9c5a2383fdd2c1")]
public class BuffSpawnFxPerRank : UnitBuffComponentDelegate, IUnitBuffHandler<EntitySubscriber>, IEventTag<IUnitBuffHandler, EntitySubscriber>, IUnitBuffHandler, ISubscriber<IBaseUnitEntity>, ISubscriber, IEntitySubscriber, IHashable
{
	private sealed class ComponentData : IEntityFactComponentTransientData
	{
		public readonly List<GameObject> RankObjects = new List<GameObject>();

		public GameObject BaseObject;

		public bool IsSpawned;
	}

	private const string RankEndAnchorName = "_END";

	[KDB("FX, который горит всё время, пока висит баф. Необязательное. Если внутри есть объект \"_END\", при снятии бафа на нём тоже проигрывается Rank End Fx.")]
	public PrefabLink BaseFx;

	[KDB("Разовый FX при снятии бафа целиком. Необязательное.")]
	public PrefabLink BaseEndFx;

	[KDB("FX по стакам: элемент N горит, пока у бафа больше N стаков (счёт с нуля).")]
	public PrefabLink[] RankFx = Array.Empty<PrefabLink>();

	[KDB("Разовый FX при потере стака и на каждом горящем стаке при снятии бафа. Спавнится на объекте \"_END\" внутри погасшего Rank Fx, если такой есть, иначе в его корне.")]
	public PrefabLink RankEndFx;

	protected override void OnActivate()
	{
		if (!base.Fact.IsReapplying)
		{
			SyncFx(playRankEndFx: false);
		}
	}

	protected override void OnDeactivate()
	{
		if (base.Fact.IsReapplying)
		{
			return;
		}
		ComponentData componentData = RequestTransientData<ComponentData>();
		if (componentData.IsSpawned && base.Owner.View != null)
		{
			foreach (GameObject rankObject in componentData.RankObjects)
			{
				if (rankObject != null)
				{
					SpawnRankEndFx(rankObject.transform);
				}
			}
			Transform transform = ((componentData.BaseObject != null) ? componentData.BaseObject.transform.FindRecursive("_END") : null);
			if (transform != null)
			{
				FxHelper.SpawnFxOnPoint(RankEndFx?.Load(), transform.position, transform.rotation);
			}
			FxHelper.SpawnFxOnEntity(BaseEndFx?.Load(), base.Owner.View);
		}
		DestroyAll();
	}

	protected override void OnViewDidAttach()
	{
		SyncFx(playRankEndFx: false);
	}

	protected override void OnViewWillDetach()
	{
		DestroyAll();
	}

	public void HandleBuffRankIncreased(Buff buff)
	{
		if (buff == base.Buff)
		{
			SyncFx(playRankEndFx: false);
		}
	}

	public void HandleBuffRankDecreased(Buff buff)
	{
		if (buff == base.Buff)
		{
			SyncFx(playRankEndFx: true);
		}
	}

	public void HandleBuffDidAdded(Buff buff)
	{
	}

	public void HandleBuffDidRemoved(Buff buff)
	{
	}

	public void HandleBuffIsSuppressedChanged(Buff buff)
	{
	}

	private void SyncFx(bool playRankEndFx)
	{
		UnitEntityView view = base.Owner.View;
		if (view == null)
		{
			return;
		}
		Buff buff = base.Buff;
		if (buff == null || !buff.IsActive)
		{
			return;
		}
		ComponentData componentData = RequestTransientData<ComponentData>();
		if (!componentData.IsSpawned)
		{
			componentData.BaseObject = FxHelper.SpawnFxOnEntity(BaseFx?.Load(), view);
			componentData.IsSpawned = true;
		}
		int num = Math.Min(buff.Rank, RankFx.Length);
		while (componentData.RankObjects.Count < num)
		{
			GameObject prefab = RankFx[componentData.RankObjects.Count]?.Load();
			componentData.RankObjects.Add(FxHelper.SpawnFxOnEntity(prefab, view));
		}
		while (componentData.RankObjects.Count > num)
		{
			int index = componentData.RankObjects.Count - 1;
			GameObject gameObject = componentData.RankObjects[index];
			componentData.RankObjects.RemoveAt(index);
			if (gameObject != null)
			{
				if (playRankEndFx)
				{
					SpawnRankEndFx(gameObject.transform);
				}
				FxHelper.Destroy(gameObject);
			}
		}
	}

	private void SpawnRankEndFx(Transform rankFx)
	{
		Transform transform = rankFx.FindRecursive("_END");
		if (transform == null)
		{
			transform = rankFx;
		}
		FxHelper.SpawnFxOnPoint(RankEndFx?.Load(), transform.position, transform.rotation);
	}

	private void DestroyAll()
	{
		ComponentData componentData = RequestTransientData<ComponentData>();
		if (componentData.BaseObject != null)
		{
			FxHelper.Destroy(componentData.BaseObject);
		}
		foreach (GameObject rankObject in componentData.RankObjects)
		{
			if (rankObject != null)
			{
				FxHelper.Destroy(rankObject);
			}
		}
		componentData.BaseObject = null;
		componentData.RankObjects.Clear();
		componentData.IsSpawned = false;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
