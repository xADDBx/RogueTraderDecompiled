using System;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.Overtips.ProcessionalMap;
using Kingmaker.Code.UI.MVVM.VM.ProcessionalMap;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Templates;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.UI.Common;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.View;
using Owlcat.Runtime.UI.ConsoleTools;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.ConsoleTools.HintTool;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Utility;
using Rewired;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.Overtips.ProcessionalMap.Console;

public class ProcessionalOvertipsConsoleView : ViewBase<ProcessionalOvertipsVM>
{
	private const float FocusedNodeScreenAreaPercent = 35f;

	[SerializeField]
	private ProcessionalMapNodeOvertipConsoleView m_NodeOvertipView;

	[Header("Neighbours")]
	[SerializeField]
	private RectTransform m_NeighboursContainer;

	[SerializeField]
	private ProcessionalMapNeighbourOvertipConsoleView m_NeighbourOvertipView;

	[SerializeField]
	private FloatConsoleNavigationBehaviour.NavigationParameters m_NavigationParameters;

	[SerializeField]
	private ConsoleHint m_TravelHint;

	[Tooltip("Hint of the R3 toggle that shows the focused node's tooltip. Optional — the bind works without it.")]
	[SerializeField]
	private ConsoleHint m_ToggleTooltipHint;

	private readonly ReactiveCollection<ProcessionalMapNeighbourOvertipConsoleView> m_NeighbourViews = new ReactiveCollection<ProcessionalMapNeighbourOvertipConsoleView>();

	private readonly BoolReactiveProperty m_TravelAvailable = new BoolReactiveProperty();

	private readonly BoolReactiveProperty m_NavigationAvailable = new BoolReactiveProperty();

	private FloatConsoleNavigationBehaviour m_NavigationBehaviour;

	private readonly BoolReactiveProperty m_CanShowTooltip = new BoolReactiveProperty();

	private bool m_ShowTooltip;

	private ProcessionalMapObjectEntity m_TooltipNode;

	private int m_LastMapInputBlockedFrame = -1;

	private int m_ConfirmPressFrame = -1;

	private ProcessionalMapNeighbourOvertipConsoleView FocusedNeighbour => m_NavigationBehaviour?.Focus.Value as ProcessionalMapNeighbourOvertipConsoleView;

	private static bool IsMapInputBlocked => GamePad.Instance.Layers.Count > 0;

	protected override void BindViewImplementation()
	{
		m_NodeOvertipView.Bind(base.ViewModel.NodeOvertipVM);
		base.ViewModel.NeighbourOvertips.ForEach(AddNeighbourView);
		AddDisposable(base.ViewModel.NeighbourOvertips.ObserveAdd().Subscribe(delegate(CollectionAddEvent<ProcessionalMapNeighbourOvertipVM> value)
		{
			AddNeighbourView(value.Value);
		}));
		AddDisposable(base.ViewModel.NeighbourOvertips.ObserveReset().Subscribe(delegate
		{
			ClearNeighbourViews();
		}));
	}

	protected override void DestroyViewImplementation()
	{
		ClearNeighbourViews();
		m_NodeOvertipView.Unbind();
	}

	public IDisposable AddInput(InputLayer inputLayer)
	{
		return m_NodeOvertipView.AddInput(inputLayer, WasConfirmPressedOnMap);
	}

	public IDisposable AddNeighbourNavigationInput(InputLayer inputLayer)
	{
		CompositeDisposable compositeDisposable = new CompositeDisposable();
		m_NavigationBehaviour = new FloatConsoleNavigationBehaviour(m_NavigationParameters);
		compositeDisposable.Add(m_NavigationBehaviour);
		InputBindStruct inputBindStruct = new InputBindStruct(inputLayer);
		m_NavigationBehaviour.GetInputLayer(inputLayer, m_NavigationAvailable, leftStick: true, rightStick: false, inputBindStruct);
		compositeDisposable.Add(inputBindStruct);
		compositeDisposable.Add(m_NavigationBehaviour.Focus.Subscribe(OnFocusEntity));
		AddNavigationEntity(m_NodeOvertipView);
		m_NeighbourViews.ForEach(delegate(ProcessionalMapNeighbourOvertipConsoleView view)
		{
			AddNavigationEntity(view);
		});
		compositeDisposable.Add(inputLayer.AddButton(delegate
		{
			m_ConfirmPressFrame = Time.frameCount;
		}, 8));
		InputBindStruct inputBindStruct2 = inputLayer.AddButton(delegate
		{
			TravelToFocusedNeighbour();
		}, 8, m_TravelAvailable, InputActionEventType.ButtonJustReleased);
		IDisposable item;
		if (!(m_TravelHint != null))
		{
			IDisposable disposable = inputBindStruct2;
			item = disposable;
		}
		else
		{
			item = m_TravelHint.Bind(inputBindStruct2);
		}
		compositeDisposable.Add(item);
		m_TravelHint?.SetLabel(UIStrings.Instance.Overtips.Travel);
		InputBindStruct inputBindStruct3 = inputLayer.AddButton(delegate
		{
			m_ShowTooltip = !m_ShowTooltip;
		}, 19, m_CanShowTooltip, InputActionEventType.ButtonJustReleased);
		IDisposable item2;
		if (!(m_ToggleTooltipHint != null))
		{
			IDisposable disposable = inputBindStruct3;
			item2 = disposable;
		}
		else
		{
			item2 = m_ToggleTooltipHint.Bind(inputBindStruct3);
		}
		compositeDisposable.Add(item2);
		m_ToggleTooltipHint?.SetLabel(UIStrings.Instance.CommonTexts.Information);
		compositeDisposable.Add(Disposable.Create(delegate
		{
			SetTooltipNode(null, null);
		}));
		compositeDisposable.Add(MainThreadDispatcher.UpdateAsObservable().Subscribe(delegate
		{
			OnUpdate();
		}));
		return compositeDisposable;
	}

	private void OnUpdate()
	{
		if (IsMapInputBlocked)
		{
			m_LastMapInputBlockedFrame = Time.frameCount;
		}
		UpdateNavigationState();
		EnsureDefaultFocus();
		UpdateNodeTooltip();
	}

	private void UpdateNodeTooltip()
	{
		ProcessionalMapObjectEntity node;
		MonoBehaviour focusedTooltipNode = GetFocusedTooltipNode(out node);
		m_CanShowTooltip.Value = node != null;
		if (m_ShowTooltip && node != null)
		{
			SetTooltipNode(node, focusedTooltipNode);
		}
		else
		{
			SetTooltipNode(null, null);
		}
	}

	private void SetTooltipNode(ProcessionalMapObjectEntity node, MonoBehaviour anchor)
	{
		if (node != m_TooltipNode)
		{
			bool flag = m_TooltipNode != null;
			m_TooltipNode = node;
			if (node != null)
			{
				anchor.ShowTooltip(new TooltipTemplateProcessionalMapNode(node));
			}
			else if (flag)
			{
				TooltipHelper.HideTooltip();
			}
		}
	}

	private MonoBehaviour GetFocusedTooltipNode(out ProcessionalMapObjectEntity node)
	{
		node = null;
		if (IsMapInputBlocked || m_NavigationBehaviour == null)
		{
			return null;
		}
		IConsoleEntity value = m_NavigationBehaviour.Focus.Value;
		MonoBehaviour result;
		if (!(value is ProcessionalMapNeighbourOvertipConsoleView processionalMapNeighbourOvertipConsoleView))
		{
			if (!(value is ProcessionalMapNodeOvertipConsoleView processionalMapNodeOvertipConsoleView) || !processionalMapNodeOvertipConsoleView.IsValid())
			{
				goto IL_0078;
			}
			node = ProcessionalMapModel.Current?.CurrentNode as ProcessionalMapObjectEntity;
			result = processionalMapNodeOvertipConsoleView;
		}
		else
		{
			if (!processionalMapNeighbourOvertipConsoleView.IsValid())
			{
				goto IL_0078;
			}
			node = processionalMapNeighbourOvertipConsoleView.GetNode() as ProcessionalMapObjectEntity;
			result = processionalMapNeighbourOvertipConsoleView;
		}
		if (node == null || !node.IsVisibleOnMap || string.IsNullOrEmpty(node.AuthoredName))
		{
			node = null;
			return null;
		}
		return result;
		IL_0078:
		return null;
	}

	private void EnsureDefaultFocus()
	{
		if (m_NavigationBehaviour != null && m_NavigationBehaviour.Focus.Value == null && m_NodeOvertipView.IsValid())
		{
			m_NavigationBehaviour.FocusOnEntityManual(m_NodeOvertipView);
		}
	}

	private void AddNeighbourView(ProcessionalMapNeighbourOvertipVM neighbourVM)
	{
		if (!(m_NeighbourOvertipView == null) && !(m_NeighboursContainer == null))
		{
			ProcessionalMapNeighbourOvertipConsoleView widget = WidgetFactory.GetWidget(m_NeighbourOvertipView);
			widget.transform.SetParent(m_NeighboursContainer, worldPositionStays: false);
			widget.Bind(neighbourVM);
			m_NeighbourViews.Add(widget);
			AddNavigationEntity(widget);
		}
	}

	private void ClearNeighbourViews()
	{
		m_NavigationBehaviour?.Clear();
		m_NeighbourViews.ForEach(WidgetFactory.DisposeWidget);
		m_NeighbourViews.Clear();
		AddNavigationEntity(m_NodeOvertipView);
		UpdateNavigationState();
	}

	private void AddNavigationEntity(IFloatConsoleNavigationEntity view)
	{
		m_NavigationBehaviour?.AddEntity(view);
	}

	private void OnFocusEntity(IConsoleEntity entity)
	{
		UpdateNavigationState();
		if (!(entity is ProcessionalMapNeighbourOvertipConsoleView processionalMapNeighbourOvertipConsoleView))
		{
			if (entity is ProcessionalMapNodeOvertipConsoleView)
			{
				ScrollCameraTo(ProcessionalMapModel.Current?.CurrentNode?.Position);
			}
		}
		else
		{
			ScrollCameraTo(processionalMapNeighbourOvertipConsoleView.GetNode()?.Position);
		}
	}

	private void UpdateNavigationState()
	{
		ProcessionalMapNeighbourOvertipConsoleView focusedNeighbour = FocusedNeighbour;
		m_TravelAvailable.Value = !IsMapInputBlocked && focusedNeighbour != null && focusedNeighbour.IsValid();
		m_NavigationAvailable.Value = !IsMapInputBlocked && HasNavigableEntity();
	}

	private bool WasConfirmPressedOnMap()
	{
		return m_LastMapInputBlockedFrame < m_ConfirmPressFrame - 1;
	}

	private bool HasNavigableEntity()
	{
		if (m_NodeOvertipView.IsValid())
		{
			return true;
		}
		foreach (ProcessionalMapNeighbourOvertipConsoleView neighbourView in m_NeighbourViews)
		{
			if (neighbourView.IsValid())
			{
				return true;
			}
		}
		return false;
	}

	private void TravelToFocusedNeighbour()
	{
		ProcessionalMapNeighbourOvertipConsoleView focusedNeighbour = FocusedNeighbour;
		if (focusedNeighbour != null && focusedNeighbour.IsValid() && WasConfirmPressedOnMap())
		{
			focusedNeighbour.Travel();
		}
	}

	internal static Vector2 GetNavigationPosition(Vector3 worldPosition)
	{
		Camera camera = ((CameraRig.Instance != null) ? CameraRig.Instance.Camera : null);
		if (camera == null)
		{
			return Vector2.zero;
		}
		Transform transform = camera.transform;
		Vector3 normalized = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
		Vector3 rhs = Vector3.Cross(normalized, Vector3.up);
		Vector3 lhs = worldPosition - transform.position;
		return new Vector2(Vector3.Dot(lhs, normalized), Vector3.Dot(lhs, rhs));
	}

	private static void ScrollCameraTo(Vector3? position)
	{
		if (position.HasValue && !(CameraRig.Instance == null) && !UIUtilityGetRect.CheckObjectInRect(position.Value, 35f, 35f))
		{
			CameraRig.Instance.ScrollTo(position.Value);
		}
	}
}
