using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Templates;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Progression.Features;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Tooltips;
using Owlcat.Runtime.UniRx;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.BossHPBar;

public class BossHPBarVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IBossHPBarHandler, ISubscriber
{
	public readonly StringReactiveProperty BossName = new StringReactiveProperty();

	public readonly StringReactiveProperty HPLabel = new StringReactiveProperty();

	public readonly FloatReactiveProperty Progress = new FloatReactiveProperty(0f);

	public readonly BoolReactiveProperty IsShowing = new BoolReactiveProperty();

	public readonly BoolReactiveProperty HasThresholdMark = new BoolReactiveProperty();

	public readonly FloatReactiveProperty ThresholdProgress = new FloatReactiveProperty(0f);

	public readonly ReactiveProperty<TooltipBaseTemplate> ThresholdTooltip = new ReactiveProperty<TooltipBaseTemplate>();

	private readonly Dictionary<string, ShowBossHPBarUIStruct> m_Configs = new Dictionary<string, ShowBossHPBarUIStruct>();

	private readonly Dictionary<string, TooltipBaseTemplate> m_ThresholdTooltips = new Dictionary<string, TooltipBaseTemplate>();

	public BossHPBarVM()
	{
		AddDisposable(EventBus.Subscribe(this));
		AddDisposable(MainThreadDispatcher.InfrequentUpdateAsObservable().Subscribe(UpdateValues));
		EventBus.RaiseEvent(delegate(IBossHPBarResyncHandler h)
		{
			h.HandleBossHPBarResync();
		});
	}

	protected override void DisposeImplementation()
	{
	}

	void IBossHPBarHandler.ShowBossHPBar(ShowBossHPBarUIStruct bossHPBarUIStruct)
	{
		m_Configs[bossHPBarUIStruct.Id] = bossHPBarUIStruct;
		m_ThresholdTooltips[bossHPBarUIStruct.Id] = CreateThresholdTooltip(bossHPBarUIStruct);
	}

	void IBossHPBarHandler.HideBossHPBar(string id)
	{
		m_Configs.Remove(id);
		m_ThresholdTooltips.Remove(id);
	}

	private static TooltipBaseTemplate CreateThresholdTooltip(ShowBossHPBarUIStruct uiStruct)
	{
		BlueprintFeature thresholdFeature = uiStruct.ThresholdFeature;
		if (!uiStruct.ShowThresholdMark || thresholdFeature == null)
		{
			return null;
		}
		Feature feature = uiStruct.Boss?.Facts.Get<Feature>(thresholdFeature);
		if (feature == null)
		{
			return new TooltipTemplateFeature(thresholdFeature, withVariants: false, uiStruct.Boss);
		}
		return new TooltipTemplateFeature(feature);
	}

	private void UpdateValues()
	{
		if (m_Configs.Empty() || Game.Instance.CurrentMode == GameModeType.Cutscene || Game.Instance.TurnController.IsPreparationTurn || !Game.Instance.TurnController.InCombat)
		{
			IsShowing.Value = false;
			HasThresholdMark.Value = false;
			return;
		}
		ShowBossHPBarUIStruct uiStruct = m_Configs.Values.First();
		BossName.Value = uiStruct.BossName;
		int num = uiStruct.CurrentHPGetter?.Invoke() ?? 0;
		int num2 = uiStruct.MaxHPGetter?.Invoke() ?? 0;
		Progress.Value = ((num2 > 0) ? ((float)num / (float)num2) : 0f);
		HPLabel.Value = ((num2 > 0) ? $"{num}/{num2}" : $"{num}");
		UpdateThreshold(uiStruct, num2);
		IsShowing.Value = true;
	}

	private void UpdateThreshold(ShowBossHPBarUIStruct uiStruct, int maxHP)
	{
		int num = (uiStruct.ShowThresholdMark ? (uiStruct.NextThresholdHPGetter?.Invoke() ?? 0) : 0);
		bool flag = num > 0 && maxHP > 0;
		if (flag)
		{
			ThresholdProgress.Value = (float)num / (float)maxHP;
			ThresholdTooltip.Value = (m_ThresholdTooltips.TryGetValue(uiStruct.Id, out var value) ? value : null);
		}
		HasThresholdMark.Value = flag;
	}
}
