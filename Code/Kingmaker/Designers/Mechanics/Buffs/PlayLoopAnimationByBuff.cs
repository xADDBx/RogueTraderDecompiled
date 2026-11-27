using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Visual.Animation.Actions;
using Kingmaker.Visual.Animation.Kingmaker;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using Owlcat.Runtime.Core.Utility;
using StateHasher.Core;
using UnityEngine;
using UnityEngine.Scripting;

namespace Kingmaker.Designers.Mechanics.Buffs;

[TypeId("ccdeb99837c64fb79ebc26eb36f2f47b")]
public class PlayLoopAnimationByBuff : UnitBuffComponentDelegate, IUnitCommandStartHandler, ISubscriber<IMechanicEntity>, ISubscriber, IHashable
{
	[Preserve]
	private class LoopComponentRuntime : UnitBuffComponentRuntime, IHashable
	{
		public override Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			Hash128 val = base.GetHash128();
			result.Append(ref val);
			return result;
		}
	}

	public WarhammerBuffLoopAction BuffLoopAction;

	[Tooltip("Анимация, которая проигрывается один раз при снятии баффа (не связана с loop-анимацией)")]
	[SerializeField]
	private UnitAnimationAction m_DeactivationAction;

	[Tooltip("Если включено, deactivation-анимация доиграет до конца и не будет прервана другими анимациями")]
	[SerializeField]
	private bool m_DeactivationActionUninterruptible;

	[SerializeField]
	private BlueprintBuffReference m_SuppressionBuff;

	[Tooltip("Если включено, loop-анимация НЕ запускается автоматически при активации баффа/присоединении вью — ею полностью управляет внешний код через TrySetAction/TryResetAction/TryRequeueAction (например, реконсилятор овервотча, гасящий позу в укрытии).")]
	[SerializeField]
	private bool m_ExternallyDriven;

	public BlueprintBuff SuppressionBuff => m_SuppressionBuff?.Get();

	public override EntityFactComponent CreateRuntimeFactComponent()
	{
		return new LoopComponentRuntime();
	}

	protected override void OnActivateOrPostLoad()
	{
		if (!m_ExternallyDriven)
		{
			TrySetAction(ObjectExtensions.Or(base.Owner.View, null)?.AnimationManager);
		}
		base.OnActivateOrPostLoad();
	}

	protected override void OnDeactivate()
	{
		UnitAnimationManager animationManager = ObjectExtensions.Or(base.Owner.View, null)?.AnimationManager;
		TryResetAction(animationManager);
		TryPlayDeactivationAction(animationManager);
		base.OnDeactivate();
	}

	protected override void OnViewDidAttach()
	{
		if (!m_ExternallyDriven)
		{
			TrySetAction(ObjectExtensions.Or(base.Owner.View, null)?.AnimationManager);
		}
		base.OnViewDidAttach();
	}

	protected override void OnViewWillDetach()
	{
		TryResetAction(ObjectExtensions.Or(base.Owner.View, null)?.AnimationManager);
		base.OnViewWillDetach();
	}

	public void TrySetAction(UnitAnimationManager animationManager, bool skipEnter = false)
	{
		if (animationManager != null && BuffLoopAction != null)
		{
			if (animationManager.HasLiveBuffLoopAction)
			{
				PFLog.Animations.Error(base.Fact.Blueprint, $"Trying to start BuffLoopAction {BuffLoopAction} before removing the previous one. This is not properly supported!");
			}
			UnitAnimationActionHandle unitAnimationActionHandle = (UnitAnimationActionHandle)animationManager.CreateHandle(BuffLoopAction);
			unitAnimationActionHandle.SkipEnterAnimation = skipEnter;
			animationManager.BuffLoopAction = unitAnimationActionHandle;
			animationManager.Execute(unitAnimationActionHandle);
		}
	}

	public void TryRequeueAction(UnitAnimationManager animationManager, bool skipEnter = false)
	{
		if (!(BuffLoopAction == null))
		{
			BuffLoopAction.ExecutionMode = ExecutionMode.Sequenced;
			TrySetAction(animationManager, skipEnter);
		}
	}

	public void TryResetAction(UnitAnimationManager animationManager)
	{
		if (BuffLoopAction != null && animationManager != null && animationManager.BuffLoopAction != null)
		{
			if (animationManager.BuffLoopAction.Action is WarhammerBuffLoopAction warhammerBuffLoopAction)
			{
				warhammerBuffLoopAction.SwitchToExit(animationManager.BuffLoopAction);
			}
			else
			{
				animationManager.BuffLoopAction.Release();
			}
		}
	}

	private void TryPlayDeactivationAction(UnitAnimationManager animationManager)
	{
		if (!(animationManager == null) && !(m_DeactivationAction == null))
		{
			AnimationActionHandle animationActionHandle = animationManager.CreateHandle(m_DeactivationAction);
			animationActionHandle.IsExclusive = m_DeactivationActionUninterruptible;
			animationManager.Execute(animationActionHandle);
		}
	}

	public static void ResetLoopActions(Entity owner, UnitAnimationManager animationManager)
	{
		owner.Facts.GetAll((EntityFact ef) => ef.GetComponent<PlayLoopAnimationByBuff>() != null).ForEach(delegate(EntityFact ef)
		{
			ef.CallComponents(delegate(PlayLoopAnimationByBuff playLoop)
			{
				playLoop.TryResetAction(animationManager);
			});
		});
	}

	public static void RestoreLoopAction(Entity owner, UnitAnimationManager animationManager)
	{
		owner.Facts.GetAll((EntityFact ef) => ef.GetComponent<PlayLoopAnimationByBuff>() != null).FirstOrDefault()?.CallComponents(delegate(PlayLoopAnimationByBuff playLoop)
		{
			playLoop.TrySetAction(animationManager, skipEnter: true);
		});
	}

	public void HandleUnitCommandDidStart(AbstractUnitCommand command)
	{
		if (command.Executor == base.Owner && SuppressionBuff != null)
		{
			BuffDuration duration = new BuffDuration(null, BuffEndCondition.TurnStartOrCombatEnd);
			base.Owner.Buffs.Add(SuppressionBuff, duration);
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
