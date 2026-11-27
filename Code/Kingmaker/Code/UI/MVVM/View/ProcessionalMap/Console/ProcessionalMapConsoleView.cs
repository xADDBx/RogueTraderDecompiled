using Kingmaker.AreaLogic.Cutscenes;
using Kingmaker.GameModes;
using Kingmaker.UI.Models;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UniRx;
using Rewired;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.Console;

public class ProcessionalMapConsoleView : ProcessionalMapBaseView
{
	[SerializeField]
	private ProcessionalMapStaticPartConsoleView m_StaticPartConsoleView;

	[SerializeField]
	private ProcessionalMapDynamicPartConsoleView m_DynamicPartConsoleView;

	private static bool GamePadConfirm
	{
		set
		{
			if (Game.Instance.ClickEventsController != null)
			{
				Game.Instance.ClickEventsController.GamePadConfirm = value;
			}
		}
	}

	private static bool GamePadDecline
	{
		set
		{
			if (Game.Instance.ClickEventsController != null)
			{
				Game.Instance.ClickEventsController.GamePadDecline = value;
			}
		}
	}

	public override void Initialize()
	{
		base.Initialize();
		m_StaticPartConsoleView.Initialize();
		m_DynamicPartConsoleView.Initialize();
	}

	protected override void BindViewImplementation()
	{
		m_StaticPartConsoleView.Bind(base.ViewModel.StaticPartVM);
		m_DynamicPartConsoleView.Bind(base.ViewModel.DynamicPartVM);
		base.BindViewImplementation();
	}

	protected override void CreateBaseInputImpl(InputLayer baseInputLayer)
	{
		m_StaticPartConsoleView.AddBaseInput(baseInputLayer);
		m_DynamicPartConsoleView.AddBaseInput(baseInputLayer);
		AddDisposable(baseInputLayer.AddButton(delegate
		{
			OnShowEscMenu();
		}, 16, InputActionEventType.ButtonJustReleased));
		AddDisposable(baseInputLayer.AddButton(delegate
		{
			DelayedQuestNotificationDecline();
		}, 9, InputActionEventType.ButtonJustPressed, enableDefaultSound: false));
		AddDisposable(baseInputLayer.AddButton(delegate
		{
			DelayedQuestNotificationJournal();
		}, 17));
		SubscribeToPointerConfirmClicks(baseInputLayer);
		SubscribeToPointerDeclineClicks(baseInputLayer);
	}

	private void SubscribeToPointerConfirmClicks(InputLayer inputLayer)
	{
		AddDisposable(inputLayer.AddButton(delegate
		{
			GamePadConfirm = true;
		}, 8));
		AddDisposable(inputLayer.AddButton(delegate
		{
			GamePadConfirm = false;
		}, 8, InputActionEventType.ButtonJustReleased));
		AddDisposable(inputLayer.AddButton(delegate
		{
			GamePadConfirm = false;
		}, 8, InputActionEventType.ButtonLongPressJustReleased));
	}

	private void SubscribeToPointerDeclineClicks(InputLayer inputLayer)
	{
		AddDisposable(inputLayer.AddButton(delegate
		{
			GamePadDecline = true;
		}, 9));
		AddDisposable(inputLayer.AddButton(delegate
		{
			GamePadDecline = false;
		}, 9, InputActionEventType.ButtonJustReleased));
		AddDisposable(inputLayer.AddButton(delegate
		{
			GamePadDecline = false;
		}, 9, InputActionEventType.ButtonLongPressJustReleased));
	}

	private void OnShowEscMenu()
	{
		if (!(Game.Instance.CurrentMode == GameModeType.GameOver))
		{
			m_StaticPartConsoleView.OnShowEscMenu();
		}
	}

	private void DelayedQuestNotificationDecline()
	{
		DelayedInvoker.InvokeInFrames(OnQuestNotificationDecline, 1);
	}

	private void DelayedQuestNotificationJournal()
	{
		DelayedInvoker.InvokeInFrames(OnQuestNotificationJournal, 1);
	}

	private void OnQuestNotificationDecline()
	{
		if (base.ViewModel.IsInQuestNotification)
		{
			base.ViewModel.QuestNotificationForceClose();
		}
	}

	private void OnQuestNotificationJournal()
	{
		bool flag = RootUIContext.Instance.FullScreenUIType == FullScreenUIType.Journal;
		bool active = CutsceneLock.Active;
		bool flag2 = Game.Instance.CurrentMode == GameModeType.Dialog;
		if (base.ViewModel.IsInQuestNotification && !flag && !active && !flag2)
		{
			base.ViewModel.OpenJournal();
		}
	}
}
