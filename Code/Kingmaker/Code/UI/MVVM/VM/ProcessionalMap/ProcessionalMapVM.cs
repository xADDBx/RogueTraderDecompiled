using System;
using Kingmaker.Code.UI.MVVM.VM.QuestNotification;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Owlcat.Runtime.UI.MVVM;

namespace Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;

public class ProcessionalMapVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable
{
	public readonly ProcessionalMapStaticPartVM StaticPartVM;

	public readonly ProcessionalMapDynamicPartVM DynamicPartVM;

	public bool IsInQuestNotification => QuestNotificatorVM.Instance?.IsShowUp.Value ?? false;

	public ProcessionalMapVM()
	{
		AddDisposable(StaticPartVM = new ProcessionalMapStaticPartVM());
		AddDisposable(DynamicPartVM = new ProcessionalMapDynamicPartVM());
	}

	protected override void DisposeImplementation()
	{
	}

	public void OpenJournal()
	{
		EventBus.RaiseEvent(delegate(INewServiceWindowUIHandler h)
		{
			h.HandleOpenJournal();
		});
	}

	public void QuestNotificationForceClose()
	{
		QuestNotificatorVM.Instance.ForceClose();
	}
}
