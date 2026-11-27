using System;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Parts;
using Owlcat.Runtime.UI.MVVM;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.Party;

public class UnitPortraitPartVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IEntitySubscriber, IUnitPortraitChangedHandler<EntitySubscriber>, IUnitPortraitChangedHandler, ISubscriber<IBaseUnitEntity>, ISubscriber, IEventTag<IUnitPortraitChangedHandler, EntitySubscriber>, IChangeAppearanceCloseHandler
{
	public readonly ReactiveProperty<Sprite> Portrait = new ReactiveProperty<Sprite>(null);

	public readonly ReactiveProperty<bool> IsDead = new ReactiveProperty<bool>();

	public readonly ReactiveProperty<bool> IsCrippled = new ReactiveProperty<bool>();

	private EntityRef<BaseUnitEntity> m_Unit;

	private IDisposable m_Subscription;

	public IEntity GetSubscribingEntity()
	{
		return m_Unit.Entity;
	}

	public UnitPortraitPartVM()
	{
		AddDisposable(MainThreadDispatcher.InfrequentUpdateAsObservable().Subscribe(delegate
		{
			UpdateFields();
		}));
	}

	protected override void DisposeImplementation()
	{
		m_Subscription?.Dispose();
		m_Subscription = null;
	}

	private void UpdateFields()
	{
		if (!LoadingProcess.Instance.IsLoadingInProcess && m_Unit.Entity != null)
		{
			bool isFinallyDead = m_Unit.Entity.LifeState.IsFinallyDead;
			bool value = (bool)m_Unit.Entity.GetOptional<UnitPartDeathDoor>() && !isFinallyDead;
			IsDead.Value = isFinallyDead;
			IsCrippled.Value = value;
		}
	}

	private void UpdatePortrait()
	{
		Portrait.Value = m_Unit.Entity?.Portrait.SmallPortrait;
	}

	public void SetUnitData(BaseUnitEntity unit)
	{
		m_Subscription?.Dispose();
		m_Subscription = null;
		m_Unit = unit;
		if (unit != null)
		{
			m_Subscription = EventBus.Subscribe(this);
		}
		UpdatePortrait();
		UpdateFields();
	}

	public void HandlePortraitChanged()
	{
		UpdatePortrait();
	}

	public void HandleCloseChangeAppearance()
	{
		UpdatePortrait();
	}
}
