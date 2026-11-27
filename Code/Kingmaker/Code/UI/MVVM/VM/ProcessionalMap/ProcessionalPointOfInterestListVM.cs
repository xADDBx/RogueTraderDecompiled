using System;
using JetBrains.Annotations;
using Kingmaker.Globalmap.Blueprints.ProcessionalMap;
using Kingmaker.Globalmap.Interaction;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Utility;
using UniRx;

namespace Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;

public class ProcessionalPointOfInterestListVM : BaseDisposable, IViewModel, IBaseDisposable, IDisposable, IExplorationHandler, ISubscriber, IEtudesUpdateHandler
{
	public const int MaxPoints = 4;

	public readonly AutoDisposingReactiveCollection<ProcessionalPointOfInterestVM> Points = new AutoDisposingReactiveCollection<ProcessionalPointOfInterestVM>();

	public readonly ReactiveCommand UpdatePoints = new ReactiveCommand();

	public readonly BoolReactiveProperty IsShown = new BoolReactiveProperty(initialValue: false);

	private readonly ProcessionalMapObjectEntity m_MapObject;

	[CanBeNull]
	private BlueprintProcessionalScanObject m_PreviewScanObject;

	[CanBeNull]
	public BlueprintProcessionalScanObject ScanObject
	{
		get
		{
			if (!IsPreview)
			{
				return m_MapObject?.ScanObject;
			}
			return m_PreviewScanObject;
		}
	}

	public bool IsPreview { get; private set; }

	public ProcessionalPointOfInterestListVM(ProcessionalMapObjectEntity mapObject)
	{
		m_MapObject = mapObject;
		AddDisposable(EventBus.Subscribe(this));
		Rebuild();
	}

	protected override void DisposeImplementation()
	{
		Points.Clear();
	}

	public void Show()
	{
		Rebuild();
		IsShown.Value = true;
	}

	public void HandlePointOfInterestInteracted(BasePointOfInterest pointOfInterest)
	{
		if (!IsPreview)
		{
			Rebuild();
		}
	}

	public void OnEtudesUpdate()
	{
		if (!IsPreview)
		{
			Rebuild();
		}
	}

	private void Rebuild()
	{
		Points.Clear();
		if (m_MapObject == null || !m_MapObject.IsScanned)
		{
			UpdatePoints.Execute();
			return;
		}
		foreach (BasePointOfInterest pointOfInterest in m_MapObject.PointOfInterests)
		{
			if (pointOfInterest.IsVisible())
			{
				if (Points.Count >= 4)
				{
					PFLog.UI.Warning($"Processional map object '{m_MapObject.UniqueId}' has more than {4} " + "visible points of interest; the rest are not shown");
					break;
				}
				Points.Add(new ProcessionalPointOfInterestVM(pointOfInterest, m_MapObject));
			}
		}
		UpdatePoints.Execute();
	}
}
