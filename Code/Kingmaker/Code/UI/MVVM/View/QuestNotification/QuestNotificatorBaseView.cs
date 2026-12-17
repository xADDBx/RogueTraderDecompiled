using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Code.UI.MVVM.VM.QuestNotification;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UI.Common;
using Kingmaker.UI.Common.Animations;
using Kingmaker.UI.Models;
using Kingmaker.UI.Sound;
using Kingmaker.Utility.GameConst;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UniRx;
using TMPro;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.QuestNotification;

public class QuestNotificatorBaseView : ViewBase<QuestNotificatorVM>
{
	private readonly Queue<Action> m_QuestNotificationsQueue = new Queue<Action>();

	private readonly Queue<Action> m_ObjectiveNotificationsQueue = new Queue<Action>();

	[SerializeField]
	private TextMeshProUGUI m_Title;

	[SerializeField]
	private QuestNotificationQuestView m_QuestView;

	private QuestNotificationQuestVM m_CurrentQuest;

	[SerializeField]
	private QuestNotificationObjectivesView m_ObjectiveView;

	[SerializeField]
	private QuestNotificationAddendumView m_AddendumView;

	private QuestNotificationEntityVM m_CurrentObjective;

	private IDisposable m_HideTimer;

	private bool m_IsTickPosted;

	[SerializeField]
	private WindowAnimator m_Animator;

	private static float NotificationTime => UIConsts.QuestNotificationTime / (float)((!Game.Instance.TurnController.TurnBasedModeActive) ? 1 : 2);

	private bool HasQuestNotifications => m_QuestNotificationsQueue.Any();

	private bool HasObjectiveNotifications => m_ObjectiveNotificationsQueue.Any();

	private bool IsShowingNotification
	{
		get
		{
			if (base.ViewModel.IsShowUp.Value && base.gameObject.activeInHierarchy)
			{
				if (m_CurrentObjective == null)
				{
					QuestNotificationQuestVM currentQuest = m_CurrentQuest;
					if (currentQuest == null)
					{
						return false;
					}
					return currentQuest.State == QuestNotificationState.New;
				}
				return true;
			}
			return false;
		}
	}

	public void Initialize()
	{
		m_Animator.Initialize();
		m_QuestView.Initialize();
		m_ObjectiveView.Initialize();
		m_AddendumView.Initialize();
		Hide();
	}

	protected override void BindViewImplementation()
	{
		AddDisposable(base.ViewModel.QuestEntities.ObserveAdd().Subscribe(delegate(CollectionAddEvent<QuestNotificationQuestVM> q)
		{
			DelayedInvoker.InvokeInFrames(delegate
			{
				AddQuestShowEvent(q.Value);
			}, 1);
		}));
		AddDisposable(base.ViewModel.ObjectiveEntities.ObserveAdd().Subscribe(delegate(CollectionAddEvent<QuestNotificationEntityVM> q)
		{
			DelayedInvoker.InvokeInFrames(delegate
			{
				AddObjectiveShowEvent(q.Value);
			}, 1);
		}));
		AddDisposable(ObservableExtensions.Subscribe(base.ViewModel.ForceCloseCommand, delegate
		{
			CheckJournalButtons();
		}));
		AddDisposable(base.ViewModel.IsShowUp.Subscribe(delegate(bool value)
		{
			if (!value)
			{
				base.gameObject.SetActive(value: false);
			}
			else
			{
				UISounds.Instance.Sounds.Journal.NewQuest.Play();
			}
		}));
		AddDisposable(ObservableExtensions.Subscribe(base.ViewModel.ClearCommand, delegate
		{
			m_QuestNotificationsQueue.Clear();
			m_ObjectiveNotificationsQueue.Clear();
		}));
	}

	protected override void DestroyViewImplementation()
	{
		Hide();
	}

	protected void OpenJournal()
	{
		if (Game.Instance.CurrentMode != GameModeType.GameOver)
		{
			if (m_CurrentQuest?.Quest != null || m_CurrentObjective?.Quest != null)
			{
				JournalHelper.ChangeCurrentQuest(m_CurrentQuest?.Quest ?? m_CurrentObjective?.Quest);
			}
			EventBus.RaiseEvent(delegate(INewServiceWindowUIHandler h)
			{
				h.HandleOpenJournal();
			});
		}
		Hide();
	}

	protected void Close()
	{
		Hide();
	}

	protected virtual void CheckJournalButtons()
	{
	}

	protected bool CheckActiveToJournalButtons()
	{
		bool num = RootUIContext.Instance.FullScreenUIType == FullScreenUIType.Journal;
		bool flag = Game.Instance.CurrentMode == GameModeType.Cutscene;
		bool flag2 = Game.Instance.CurrentMode == GameModeType.Dialog;
		if (!num && !flag)
		{
			return !flag2;
		}
		return false;
	}

	private void AddQuestShowEvent(QuestNotificationQuestVM quest)
	{
		m_QuestNotificationsQueue.Enqueue(delegate
		{
			QuestNotificationsAction(quest);
		});
		Tick();
	}

	private void QuestNotificationsAction(QuestNotificationQuestVM quest)
	{
		quest.SetCurrentQuest();
		QuestNotificationQuestVM currentQuest = m_CurrentQuest;
		m_CurrentQuest = quest;
		base.gameObject.SetActive(quest.Quest != null);
		m_Title.gameObject.SetActive(value: true);
		m_Title.text = quest.Title;
		m_ObjectiveView.Bind(null);
		m_AddendumView.Bind(null);
		m_QuestView.Bind(quest);
		if (currentQuest != null && currentQuest != quest)
		{
			base.ViewModel.HandleQuestShowed(currentQuest);
		}
		UISounds.Instance.Sounds.Journal.NewQuest.Play();
	}

	private void AddObjectiveShowEvent(QuestNotificationEntityVM objective)
	{
		if (!string.IsNullOrWhiteSpace((!objective.IsAddendum) ? objective.Title : objective.Description) && !objective.IsErrandObjective && objective.Quest.Blueprint.Group != QuestGroupId.Rumours)
		{
			QuestType type = objective.Quest.Blueprint.Type;
			if (type != QuestType.Rumour && type != QuestType.RumourAboutUs)
			{
				m_ObjectiveNotificationsQueue.Enqueue(delegate
				{
					ObjectiveNotificationsAction(objective);
				});
				PostTick();
				return;
			}
		}
		base.ViewModel.HandleObjectiveShowed(objective);
	}

	private void ObjectiveNotificationsAction(QuestNotificationEntityVM objective)
	{
		objective.SetCurrentQuest();
		QuestNotificationEntityVM currentObjective = m_CurrentObjective;
		m_CurrentObjective = objective;
		if (m_CurrentQuest != null && m_CurrentQuest.Quest != objective.Quest)
		{
			base.ViewModel.HandleQuestShowed(m_CurrentQuest);
			m_CurrentQuest = null;
			m_QuestView.Bind(objective.QuestHeader);
		}
		m_Title.gameObject.SetActive(value: true);
		m_Title.text = objective.QuestName;
		m_AddendumView.Bind(objective.IsAddendum ? objective : null);
		m_ObjectiveView.Bind(objective.IsAddendum ? null : objective);
		if (currentObjective != null && currentObjective != objective)
		{
			base.ViewModel.HandleObjectiveShowed(currentObjective);
		}
	}

	public void Tick()
	{
		if (!base.ViewModel.ForbiddenQuestNotification && !IsShowingNotification && (HasQuestNotifications || HasObjectiveNotifications))
		{
			ShowNextNotification();
		}
		if (HasQuestNotifications || HasObjectiveNotifications)
		{
			PostTick();
		}
	}

	private void PostTick()
	{
		if (!m_IsTickPosted)
		{
			m_IsTickPosted = true;
			MainThreadDispatcher.Post(delegate
			{
				m_IsTickPosted = false;
				Tick();
			}, null);
		}
	}

	protected virtual void ShowNextNotification()
	{
		CheckJournalButtons();
		base.ViewModel.IsShowUp.Value = true;
		m_HideTimer?.Dispose();
		m_Animator.AppearAnimation(delegate
		{
			m_HideTimer = DelayedInvoker.InvokeInTime(Hide, NotificationTime);
		});
		if (HasQuestNotifications)
		{
			m_QuestNotificationsQueue.Dequeue()();
		}
		else if (HasObjectiveNotifications)
		{
			m_ObjectiveNotificationsQueue.Dequeue()();
		}
	}

	protected virtual void Hide()
	{
		m_HideTimer?.Dispose();
		m_HideTimer = null;
		bool activeInHierarchy = m_Animator.gameObject.activeInHierarchy;
		m_Animator.DisappearAnimation(OnHidden);
		if (!activeInHierarchy)
		{
			OnHidden();
		}
	}

	private void OnHidden()
	{
		m_Title.gameObject.SetActive(value: false);
		if (base.ViewModel != null)
		{
			if (m_CurrentQuest != null)
			{
				base.ViewModel.HandleQuestShowed(m_CurrentQuest);
				m_CurrentQuest = null;
			}
			if (m_CurrentObjective != null)
			{
				base.ViewModel.HandleObjectiveShowed(m_CurrentObjective);
				m_CurrentObjective = null;
			}
			if (!HasObjectiveNotifications || !HasQuestNotifications)
			{
				base.ViewModel.IsShowUp.Value = false;
			}
		}
	}
}
