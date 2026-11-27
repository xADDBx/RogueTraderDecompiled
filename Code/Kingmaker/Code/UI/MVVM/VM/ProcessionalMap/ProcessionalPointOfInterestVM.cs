using System;
using System.Collections.Generic;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.WarningNotification;
using Kingmaker.GameCommands;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.Globalmap.Interaction;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UI.Common;
using Kingmaker.UI.Sound;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;

public class ProcessionalPointOfInterestVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable
{
	public readonly ReactiveProperty<string> Name = new ReactiveProperty<string>();

	public readonly ReactiveProperty<Sprite> Icon = new ReactiveProperty<Sprite>();

	public readonly ReactiveProperty<bool> IsExplored = new ReactiveProperty<bool>();

	public readonly ReactiveProperty<bool> IsVisible = new ReactiveProperty<bool>();

	public readonly ReactiveProperty<bool> IsInteractable = new ReactiveProperty<bool>();

	public readonly ReactiveProperty<BlueprintPointOfInterest> Blueprint = new ReactiveProperty<BlueprintPointOfInterest>();

	public readonly ReactiveProperty<bool> IsQuest = new ReactiveProperty<bool>();

	public readonly ReactiveProperty<string> QuestObjectiveName = new ReactiveProperty<string>();

	private readonly BasePointOfInterest m_Point;

	private readonly ProcessionalMapObjectEntity m_MapObject;

	public ProcessionalPointOfInterestVM(BasePointOfInterest point, ProcessionalMapObjectEntity mapObject)
	{
		m_Point = point;
		m_MapObject = mapObject;
		Blueprint.Value = point.Blueprint;
		Name.Value = point.Blueprint?.Name;
		Icon.Value = point.Blueprint?.Icon;
		IsExplored.Value = point.Status == BasePointOfInterest.ExplorationStatus.Explored;
		IsVisible.Value = point.IsVisible();
		IsInteractable.Value = point.IsInteractable();
		CheckQuests(point.Blueprint as BlueprintPointOfInterestGroundOperation);
	}

	protected override void DisposeImplementation()
	{
	}

	public void Interact()
	{
		if (!IsInteractable.Value)
		{
			EventBus.RaiseEvent(delegate(IWarningNotificationUIHandler h)
			{
				h.HandleWarning(UIStrings.Instance.ExplorationTexts.ExploNotInteractable, addToLog: true, WarningNotificationFormat.Attention);
			});
		}
		else if (IsExplored.Value)
		{
			EventBus.RaiseEvent(delegate(IWarningNotificationUIHandler h)
			{
				h.HandleWarning(UIStrings.Instance.ExplorationTexts.ExploAlreadyExplored);
			});
		}
		else if (UINetUtility.IsControlMainCharacterWithWarning())
		{
			PlayInteractionSound();
			Game.Instance.GameCommandQueue.InteractProcessionalPointOfInterest(m_MapObject, m_Point.Blueprint);
		}
	}

	private void CheckQuests(BlueprintPointOfInterestGroundOperation groundOperation)
	{
		if (groundOperation != null)
		{
			List<string> questsStringList = UIUtilitySpaceQuests.GetQuestsStringList(UIUtilitySpaceQuests.GetQuestsForGroundOperation(groundOperation), null);
			IsQuest.Value = questsStringList.Count > 0;
			QuestObjectiveName.Value = string.Join(Environment.NewLine, questsStringList);
		}
	}

	private void PlayInteractionSound()
	{
		BlueprintUISound sounds = UISounds.Instance.Sounds;
		BlueprintPointOfInterest value = Blueprint.Value;
		if (!(value is BlueprintPointOfInterestBookEvent))
		{
			if (!(value is BlueprintPointOfInterestLoot))
			{
				if (value is BlueprintPointOfInterestActions blueprintPointOfInterestActions)
				{
					blueprintPointOfInterestActions.InteractSound?.Play();
				}
			}
			else
			{
				sounds.SpaceExploration.GetLoot.Play();
			}
		}
		else
		{
			sounds.SpaceExploration.DialogEvent.Play();
		}
	}
}
