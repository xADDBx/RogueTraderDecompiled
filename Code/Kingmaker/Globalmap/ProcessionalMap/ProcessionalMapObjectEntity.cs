using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.BarkBanters;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Loot;
using Kingmaker.Designers.EventConditionActionSystem.ContextData;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.EntitySystem.Persistence.JsonUtility;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.Interaction;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.Random;
using Newtonsoft.Json;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

public class ProcessionalMapObjectEntity : MechanicEntity<BlueprintProcessionalMapObject>, IProcessionalMapNodeModel, IPointOfInterestLootOwner, IHashable
{
	[JsonProperty]
	public new bool IsRevealed;

	[JsonProperty]
	public bool IsVisited;

	[JsonProperty]
	public bool IsScanned;

	[JsonProperty]
	public List<BasePointOfInterest> PointOfInterests = new List<BasePointOfInterest>();

	[JsonProperty]
	public List<LootFromPointOfInterestHolder> LootHolder = new List<LootFromPointOfInterestHolder>();

	[JsonProperty]
	public bool IsHidden;

	[JsonProperty]
	public ProcessionalMapDangerLevel? DangerLevelOverride;

	[JsonProperty]
	public List<int> OnceTriggersRun = new List<int>();

	List<LootFromPointOfInterestHolder> IPointOfInterestLootOwner.LootHolder => LootHolder;

	public bool IsFullyExplored
	{
		get
		{
			if (IsScanned)
			{
				return PointOfInterests.All((BasePointOfInterest point) => point.Status == BasePointOfInterest.ExplorationStatus.Explored);
			}
			return false;
		}
	}

	public bool HasAvailablePointsOfInterest => PointOfInterests.Any((BasePointOfInterest point) => point.Status != BasePointOfInterest.ExplorationStatus.Explored && point.IsVisible());

	public bool IsVisibleOnMap
	{
		get
		{
			if (!IsHidden)
			{
				return IsRevealed;
			}
			return false;
		}
	}

	public ProcessionalMapDangerLevel DangerLevel => DangerLevelOverride ?? base.Blueprint?.DangerLevel ?? ProcessionalMapDangerLevel.None;

	public ProcessionalMapObjectContent Content => ContentOverride ?? base.Blueprint?.Content ?? ProcessionalMapObjectContent.Empty;

	private ProcessionalMapObjectContent? ContentOverride
	{
		get
		{
			if (!Game.HasInstance)
			{
				return null;
			}
			return Game.Instance.Player.ProcessionalMapState.GetContentOverride(base.Blueprint);
		}
	}

	public new ProcessionalMapObject View => (ProcessionalMapObject)base.View;

	public string DisplayName
	{
		get
		{
			string authoredName = AuthoredName;
			if (!string.IsNullOrEmpty(authoredName))
			{
				return authoredName;
			}
			if (!(View != null))
			{
				return base.UniqueId;
			}
			return View.name;
		}
	}

	public string AuthoredName
	{
		get
		{
			string text = NameOverride;
			if (text == null)
			{
				BlueprintProcessionalMapObject blueprint = base.Blueprint;
				if (blueprint == null)
				{
					return null;
				}
				text = blueprint.Name;
			}
			return text;
		}
	}

	[CanBeNull]
	private string NameOverride
	{
		get
		{
			if (!Game.HasInstance)
			{
				return null;
			}
			return Game.Instance.Player.ProcessionalMapState.GetNameOverride(base.Blueprint);
		}
	}

	[CanBeNull]
	public BlueprintProcessionalScanObject ScanObject => base.Blueprint?.ScanObject;

	string IProcessionalMapNodeModel.Name => DisplayName;

	Vector3 IProcessionalMapNodeModel.Position
	{
		get
		{
			if (!(View != null))
			{
				return Vector3.zero;
			}
			return View.Position;
		}
	}

	IReadOnlyList<IProcessionalMapInteractionModel> IProcessionalMapNodeModel.Interactions
	{
		get
		{
			IReadOnlyList<IProcessionalMapInteractionModel> readOnlyList = base.Blueprint?.Interactions;
			return readOnlyList ?? Array.Empty<ProcessionalMapObjectInteraction>();
		}
	}

	bool IProcessionalMapNodeModel.IsInteractionAvailable(IProcessionalMapInteractionModel interaction)
	{
		if (interaction is ProcessionalMapObjectInteraction interaction2)
		{
			return IsInteractionAvailable(interaction2);
		}
		return false;
	}

	bool IProcessionalMapNodeModel.IsInteractionInteractable(IProcessionalMapInteractionModel interaction)
	{
		if (interaction is ProcessionalMapObjectInteraction interaction2)
		{
			return IsInteractionInteractable(interaction2);
		}
		return false;
	}

	public bool IsInteractionAvailable([CanBeNull] ProcessionalMapObjectInteraction interaction)
	{
		if (interaction == null)
		{
			return false;
		}
		if (interaction.Type == ProcessionalMapInteractionType.Scan && !HasAvailablePointsOfInterest)
		{
			return false;
		}
		using (ContextData<MechanicEntityData>.Request().Setup(this))
		{
			return interaction.IsAvailable;
		}
	}

	public bool IsInteractionInteractable([CanBeNull] ProcessionalMapObjectInteraction interaction)
	{
		if (interaction == null)
		{
			return false;
		}
		using (ContextData<MechanicEntityData>.Request().Setup(this))
		{
			return interaction.IsInteractable;
		}
	}

	protected ProcessionalMapObjectEntity(JsonConstructorMark _)
		: base(_)
	{
	}

	public ProcessionalMapObjectEntity(string uniqueId, bool isInGame, BlueprintProcessionalMapObject blueprint)
		: base(uniqueId, isInGame, blueprint)
	{
	}

	public ProcessionalMapObjectEntity(ProcessionalMapObject view)
		: this(view.UniqueId, view.IsInGameBySettings, view.Blueprint)
	{
		IsRevealed = !view.HiddenAtStart;
		CreatePointsOfInterestFromBlueprint();
	}

	protected override IEntityViewBase CreateViewForData()
	{
		return null;
	}

	private void CreatePointsOfInterestFromBlueprint()
	{
		BlueprintProcessionalMapObject blueprint = base.Blueprint;
		if (blueprint == null)
		{
			return;
		}
		foreach (BasePointOfInterestComponent component in blueprint.GetComponents<BasePointOfInterestComponent>())
		{
			BlueprintPointOfInterest pointBlueprint = component.PointBlueprint;
			if (pointBlueprint != null && !PointOfInterests.Any((BasePointOfInterest point) => point.Blueprint == pointBlueprint))
			{
				BasePointOfInterest basePointOfInterest = BasePointOfInterest.CreatePointOfInterest(pointBlueprint);
				PointOfInterests.Add(basePointOfInterest);
				if (basePointOfInterest is PointOfInterestLoot pointOfInterestLoot)
				{
					AddLootHolder(pointOfInterestLoot, pointOfInterestLoot.Blueprint.ExplorationLoot);
				}
			}
		}
	}

	public void AddLootHolder(BasePointOfInterest point, List<LootEntry> lootCollection)
	{
		LootHolder.Add(new LootFromPointOfInterestHolder(lootCollection, this, point));
	}

	public void Scan()
	{
		if (IsScanned)
		{
			return;
		}
		IsScanned = true;
		foreach (BasePointOfInterest pointOfInterest in PointOfInterests)
		{
			if (pointOfInterest.Status == BasePointOfInterest.ExplorationStatus.NotExplored)
			{
				pointOfInterest.Status = BasePointOfInterest.ExplorationStatus.NeedInteraction;
			}
		}
	}

	public void PlayBarkBanter()
	{
		IEnumerable<BlueprintBarkBanter> enumerable = base.Blueprint.BarkBanterList?.GetBarkBanters();
		if (enumerable == null)
		{
			return;
		}
		BlueprintBarkBanter banter = enumerable.Where((BlueprintBarkBanter b) => b?.CanBePlayed() ?? false).ToList().WeightedRandom(PFStatefulRandom.GlobalMap);
		if (banter != null)
		{
			EventBus.RaiseEvent(delegate(IBarkBanterPlayedHandler h)
			{
				h.HandleBarkBanter(banter);
			});
		}
	}

	protected override void OnPostLoad()
	{
		base.OnPostLoad();
		foreach (LootFromPointOfInterestHolder item in LootHolder)
		{
			item.Items?.PostLoad();
		}
		CreatePointsOfInterestFromBlueprint();
	}

	protected override void OnPrePostLoad()
	{
		base.OnPrePostLoad();
		foreach (LootFromPointOfInterestHolder item in LootHolder)
		{
			item.Items?.PrePostLoad();
		}
	}

	protected override void OnDispose()
	{
		LootHolder.ForEach(delegate(LootFromPointOfInterestHolder lootHolder)
		{
			lootHolder.Dispose();
		});
		base.OnDispose();
	}

	public void Reveal()
	{
		if (!IsHidden)
		{
			bool isVisibleOnMap = IsVisibleOnMap;
			IsRevealed = true;
			ApplyStateToView();
			View?.RefreshConnectedRoutes();
			RaiseVisibilityChangedIfFlipped(isVisibleOnMap);
		}
	}

	public void Visit()
	{
		IsVisited = true;
		Reveal();
		View?.RefreshConnectedRoutes();
	}

	public void Hide()
	{
		SetState(true, null);
	}

	public void Unhide()
	{
		SetState(false, null);
	}

	public void SetState(bool? hidden, bool? revealed)
	{
		bool isVisibleOnMap = IsVisibleOnMap;
		if (hidden.HasValue)
		{
			IsHidden = hidden.Value;
		}
		if (revealed.HasValue)
		{
			IsRevealed = revealed.Value;
		}
		ApplyStateToView();
		if (hidden.HasValue || revealed.HasValue)
		{
			View?.RefreshConnectedRoutes();
		}
		RaiseVisibilityChangedIfFlipped(isVisibleOnMap);
	}

	public void SetDangerLevel(ProcessionalMapDangerLevel? level)
	{
		DangerLevelOverride = level;
		View?.RefreshVisual();
	}

	public void RefreshContent()
	{
		View?.RefreshVisual();
	}

	public void ResetToInitialState()
	{
		ProcessionalMapObject view = View;
		IsHidden = false;
		IsVisited = false;
		DangerLevelOverride = null;
		IsRevealed = view == null || !view.HiddenAtStart;
		IsScanned = false;
		foreach (BasePointOfInterest pointOfInterest in PointOfInterests)
		{
			pointOfInterest.Status = BasePointOfInterest.ExplorationStatus.NotExplored;
		}
		if (!(view == null))
		{
			view.SetRevealRegionsActive(revealed: false, visited: false);
			view.ApplyVisibility(IsVisibleOnMap);
			view.RefreshConnectedRoutes(resetCorridors: true);
		}
	}

	public void RefreshName()
	{
		ProcessionalMapObject view = View;
		if (view != null)
		{
			view.RefreshNameLabel();
		}
		EventBus.RaiseEvent(this, delegate(IProcessionalMapNodeNameHandler h)
		{
			h.HandleProcessionalMapNodeNameChanged();
		});
	}

	public void SetConsoleFocusState(bool state)
	{
		ProcessionalMapObject view = View;
		if (view != null)
		{
			view.SetConsoleFocusState(state);
		}
	}

	private void ApplyStateToView()
	{
		ProcessionalMapObject view = View;
		if (!(view == null))
		{
			view.ApplyVisibility(IsVisibleOnMap);
			view.ActivateRevealRegions(IsRevealed, IsVisited);
		}
	}

	private void RaiseVisibilityChangedIfFlipped(bool wasVisible)
	{
		if (wasVisible != IsVisibleOnMap)
		{
			EventBus.RaiseEvent(this, delegate(IProcessionalMapNodeVisibilityHandler h)
			{
				h.HandleProcessionalMapNodeVisibilityChanged();
			});
			if (IsVisibleOnMap)
			{
				View?.PlayAppearSound();
			}
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		result.Append(ref IsRevealed);
		result.Append(ref IsVisited);
		result.Append(ref IsScanned);
		List<BasePointOfInterest> pointOfInterests = PointOfInterests;
		if (pointOfInterests != null)
		{
			for (int i = 0; i < pointOfInterests.Count; i++)
			{
				Hash128 val2 = ClassHasher<BasePointOfInterest>.GetHash128(pointOfInterests[i]);
				result.Append(ref val2);
			}
		}
		List<LootFromPointOfInterestHolder> lootHolder = LootHolder;
		if (lootHolder != null)
		{
			for (int j = 0; j < lootHolder.Count; j++)
			{
				Hash128 val3 = ClassHasher<LootFromPointOfInterestHolder>.GetHash128(lootHolder[j]);
				result.Append(ref val3);
			}
		}
		result.Append(ref IsHidden);
		if (DangerLevelOverride.HasValue)
		{
			ProcessionalMapDangerLevel val4 = DangerLevelOverride.Value;
			result.Append(ref val4);
		}
		List<int> onceTriggersRun = OnceTriggersRun;
		if (onceTriggersRun != null)
		{
			for (int k = 0; k < onceTriggersRun.Count; k++)
			{
				int obj = onceTriggersRun[k];
				Hash128 val5 = UnmanagedHasher<int>.GetHash128(ref obj);
				result.Append(ref val5);
			}
		}
		return result;
	}
}
