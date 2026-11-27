using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.AreaLogic.Etudes;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UniRx;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.EtudeCounter;

public class EtudeCounterVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IEtudeCounterHandler, ISubscriber, IEtudeCounterSystemHandler
{
	private const string AdditionalValuePlaceholder = "{0}";

	public readonly StringReactiveProperty Label = new StringReactiveProperty();

	public readonly BoolReactiveProperty ShowSubLabel = new BoolReactiveProperty();

	public readonly StringReactiveProperty SubLabel = new StringReactiveProperty();

	public readonly BoolReactiveProperty ShowAdditionalLabel = new BoolReactiveProperty();

	public readonly StringReactiveProperty AdditionalLabel = new StringReactiveProperty();

	public readonly StringReactiveProperty Counter = new StringReactiveProperty();

	public readonly FloatReactiveProperty Progress = new FloatReactiveProperty(0f);

	public readonly BoolReactiveProperty ShowProgress = new BoolReactiveProperty();

	public readonly BoolReactiveProperty ShowCounter = new BoolReactiveProperty();

	public readonly BoolReactiveProperty IsShowing = new BoolReactiveProperty();

	public readonly ReactiveCommand CounterChanged = new ReactiveCommand();

	public readonly ReactiveCommand ProgressChanged = new ReactiveCommand();

	public readonly BoolReactiveProperty IsSystemFailEnabled = new BoolReactiveProperty();

	public readonly BoolReactiveProperty IsSystemSuccessEnabled = new BoolReactiveProperty();

	public BoolReactiveProperty IsExtraTextShowed = new BoolReactiveProperty();

	public ReactiveCommand<bool> ShowExtraText = new ReactiveCommand<bool>();

	private readonly Dictionary<string, EtudeShowCounterUIStruct> m_Configs = new Dictionary<string, EtudeShowCounterUIStruct>();

	public EtudeCounterVM()
	{
		AddDisposable(EventBus.Subscribe(this));
		IsExtraTextShowed.Value = true;
		AddDisposable(MainThreadDispatcher.InfrequentUpdateAsObservable().Subscribe(UpdateValues));
		EventBus.RaiseEvent(delegate(IEtudeCounterResyncHandler h)
		{
			h.HandleEtudeCounterResync();
		});
	}

	protected override void DisposeImplementation()
	{
	}

	void IEtudeCounterHandler.ShowEtudeCounter(EtudeShowCounterUIStruct counterUIStruct)
	{
		m_Configs[counterUIStruct.Id] = counterUIStruct;
	}

	void IEtudeCounterHandler.HideEtudeCounter(string id)
	{
		m_Configs.Remove(id);
	}

	public void ToggleExtraText()
	{
		if (IsExtraTextShowed.Value)
		{
			IsExtraTextShowed.Value = false;
			ShowExtraText.Execute(parameter: false);
		}
		else
		{
			IsExtraTextShowed.Value = true;
			ShowExtraText.Execute(parameter: true);
		}
	}

	private void UpdateValues()
	{
		if (m_Configs.Empty() || Game.Instance.CurrentMode == GameModeType.Cutscene || Game.Instance.TurnController.IsPreparationTurn)
		{
			IsShowing.Value = false;
			return;
		}
		EtudeShowCounterUIStruct uiStruct = m_Configs.Values.First();
		Label.Value = uiStruct.Label;
		ShowSubLabel.Value = uiStruct.ShowSubLabel;
		SubLabel.Value = uiStruct.SubLabel;
		UpdateAdditionalLabel(uiStruct);
		if (uiStruct.Type.HasFlag(EtudeUICounterTypes.Slider) || uiStruct.Type.HasFlag(EtudeUICounterTypes.Label))
		{
			int num = uiStruct.ValueGetter?.Invoke() ?? 0;
			int num2 = uiStruct.TargetValueGetter?.Invoke() ?? 0;
			ShowCounter.Value = uiStruct.Type.HasFlag(EtudeUICounterTypes.Label);
			ShowProgress.Value = uiStruct.Type.HasFlag(EtudeUICounterTypes.Slider) && (float)num2 > 0f;
			if (ShowCounter.Value)
			{
				Counter.Value = ((num2 > 0) ? $"{num}/{num2}" : $"{num}");
				CounterChanged.Execute();
			}
			else if (ShowProgress.Value)
			{
				Progress.Value = (float)num / (float)num2;
				ProgressChanged.Execute();
			}
		}
		else
		{
			ShowProgress.Value = false;
			ShowCounter.Value = false;
		}
		IsShowing.Value = true;
	}

	private void UpdateAdditionalLabel(EtudeShowCounterUIStruct uiStruct)
	{
		ShowAdditionalLabel.Value = uiStruct.ShowAdditionalLabel && !string.IsNullOrEmpty(uiStruct.AdditionalLabel);
		if (ShowAdditionalLabel.Value)
		{
			int num = uiStruct.AdditionalValueGetter?.Invoke() ?? 0;
			AdditionalLabel.Value = uiStruct.AdditionalLabel.Replace("{0}", num.ToString());
		}
	}

	public void ShowEtudeCounterSystem(EtudeUICounterSystemTypes type)
	{
		switch (type)
		{
		case EtudeUICounterSystemTypes.Fail:
			IsSystemFailEnabled.Value = true;
			break;
		case EtudeUICounterSystemTypes.Success:
			IsSystemSuccessEnabled.Value = true;
			break;
		}
	}

	public void HideEtudeCounterSystem(EtudeUICounterSystemTypes type)
	{
		switch (type)
		{
		case EtudeUICounterSystemTypes.Fail:
			IsSystemFailEnabled.Value = false;
			break;
		case EtudeUICounterSystemTypes.Success:
			IsSystemSuccessEnabled.Value = false;
			break;
		}
	}
}
