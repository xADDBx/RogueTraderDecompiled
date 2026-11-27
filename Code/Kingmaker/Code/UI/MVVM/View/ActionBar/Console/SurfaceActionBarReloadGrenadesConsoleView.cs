using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Root.Strings;
using Kingmaker.Code.UI.MVVM.VM.ActionBar.Surface;
using Kingmaker.Code.UI.MVVM.VM.Tooltip.Utils;
using Kingmaker.Items;
using Kingmaker.UI.Common;
using Owlcat.Runtime.Core.Utility;
using Owlcat.Runtime.UI.ConsoleTools;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Owlcat.Runtime.UI.ConsoleTools.HintTool;
using Owlcat.Runtime.UI.ConsoleTools.NavigationTool;
using Owlcat.Runtime.UI.MVVM;
using Owlcat.Runtime.UI.Tooltips;
using Owlcat.Runtime.UI.Utility;
using Owlcat.Runtime.UniRx;
using Rewired;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.ActionBar.Console;

public class SurfaceActionBarReloadGrenadesConsoleView : ViewBase<SurfaceActionBarReloadGrenadesVM>
{
	[SerializeField]
	private WidgetListMVVM m_WidgetList;

	[SerializeField]
	private SurfaceActionBarReloadGrenadeSlotConsoleView m_SlotPrefab;

	[Header("Window")]
	[SerializeField]
	private RectTransform m_Window;

	[SerializeField]
	private GameObject m_LeftArrow;

	[SerializeField]
	private GameObject m_RightArrow;

	[Header("Console")]
	[SerializeField]
	private ConsoleHintsWidget m_HintsWidget;

	[SerializeField]
	private RectTransform m_TooltipPlace;

	private readonly CompositeDisposable m_EntriesDisposable = new CompositeDisposable();

	private readonly BoolReactiveProperty m_HasTooltip = new BoolReactiveProperty();

	private const int VisibleSlotsCount = 6;

	private GridConsoleNavigationBehaviour m_NavigationBehaviour;

	private InputLayer m_InputLayer;

	private bool m_ShowTooltip;

	private int m_StartIndex;

	private RectTransform Content => (RectTransform)m_WidgetList.transform;

	protected override void BindViewImplementation()
	{
		base.gameObject.SetActive(value: true);
		m_StartIndex = 0;
		m_NavigationBehaviour = new GridConsoleNavigationBehaviour();
		m_InputLayer = m_NavigationBehaviour.GetInputLayer(new InputLayer
		{
			ContextName = "SurfaceActionBarReloadGrenadesConsoleView"
		});
		AddDisposable(m_InputLayer.AddButton(OnDecline, 9));
		AddDisposable(base.ViewModel.SlotsUpdated.Subscribe(DrawEntries));
		AddDisposable(m_NavigationBehaviour.Focus.Subscribe(delegate
		{
			UpdateWindow();
		}));
		CreateHints();
		DrawEntries();
		GamePad.Instance.PushLayer(m_InputLayer);
		FocusFirstSlot();
		DelayedInvoker.InvokeInFrames(OnFirstFrame, 1);
	}

	private void OnFirstFrame()
	{
		if (m_NavigationBehaviour != null)
		{
			FocusFirstSlot();
			RebuildWindow();
		}
	}

	private void CreateHints()
	{
		if (!(m_HintsWidget == null))
		{
			AddDisposable(m_HintsWidget.CreateCustomHint(8, m_InputLayer, UIStrings.Instance.ContextMenu.Equip));
			InputBindStruct inputBindStruct = m_InputLayer.AddButton(ToggleTooltip, 19, m_HasTooltip, InputActionEventType.ButtonJustReleased);
			AddDisposable(m_HintsWidget.BindHint(inputBindStruct, UIStrings.Instance.CommonTexts.Information));
			AddDisposable(inputBindStruct);
			AddDisposable(m_NavigationBehaviour.Focus.Subscribe(OnFocusEntity));
		}
	}

	private void OnFocusEntity(IConsoleEntity entity)
	{
		List<TooltipBaseTemplate> list = (entity as IHasTooltipTemplates)?.TooltipTemplates();
		m_HasTooltip.Value = list != null && list.Count > 0;
		if (!m_ShowTooltip)
		{
			TooltipHelper.HideTooltip();
			return;
		}
		((entity as MonoBehaviour) ?? (entity as IMonoBehaviour)?.MonoBehaviour).Or(null)?.ShowConsoleTooltip(list, m_NavigationBehaviour, new TooltipConfig
		{
			TooltipPlace = m_TooltipPlace
		});
	}

	private void ToggleTooltip(InputActionEventData data)
	{
		m_ShowTooltip = !RootUIContext.Instance.TooltipIsShown;
		OnFocusEntity(m_NavigationBehaviour.DeepestNestedFocus);
	}

	protected override void DestroyViewImplementation()
	{
		m_ShowTooltip = false;
		TooltipHelper.HideTooltip();
		if (m_InputLayer != null && GamePad.Instance != null)
		{
			GamePad.Instance.PopLayer(m_InputLayer);
		}
		m_InputLayer = null;
		m_EntriesDisposable.Clear();
		m_NavigationBehaviour?.UnFocusCurrentEntity();
		m_NavigationBehaviour?.Clear();
		m_NavigationBehaviour = null;
		m_WidgetList.VisibleEntries.ForEach(delegate(IWidgetView s)
		{
			s.BindWidgetVM(null);
		});
		m_WidgetList.Clear();
		m_StartIndex = 0;
		Content.anchoredPosition = Vector2.zero;
		base.gameObject.SetActive(value: false);
	}

	private void DrawEntries()
	{
		int previousFocusIndex = m_NavigationBehaviour.Entities.ToList().IndexOf(m_NavigationBehaviour.DeepestNestedFocus);
		AddDisposable(m_WidgetList.DrawEntries(base.ViewModel.Slots.ToArray(), m_SlotPrefab));
		m_EntriesDisposable.Clear();
		List<IConsoleNavigationEntity> entitiesHorizontal = (from entry in m_WidgetList.VisibleEntries
			select entry as IConsoleNavigationEntity into entity
			where entity != null
			select entity).ToList();
		m_NavigationBehaviour.SetEntitiesHorizontal(entitiesHorizontal);
		foreach (IWidgetView visibleEntry in m_WidgetList.VisibleEntries)
		{
			if (visibleEntry is SurfaceActionBarReloadGrenadeSlotConsoleView surfaceActionBarReloadGrenadeSlotConsoleView)
			{
				m_EntriesDisposable.Add(surfaceActionBarReloadGrenadeSlotConsoleView.ConfirmCommand.Subscribe(delegate(ItemEntity item)
				{
					base.ViewModel.TryPutToFirstFreeQuickSlot(item);
				}));
			}
		}
		RestoreFocus(previousFocusIndex);
		RebuildWindow();
	}

	private void RebuildWindow()
	{
		LayoutRebuilder.ForceRebuildLayoutImmediate(Content);
		UpdateWindow();
	}

	private void UpdateWindow()
	{
		if (m_NavigationBehaviour == null)
		{
			return;
		}
		List<IConsoleEntity> list = m_NavigationBehaviour.Entities.ToList();
		List<RectTransform> list2 = list.Select((IConsoleEntity entity) => (entity as MonoBehaviour).Or(null)?.transform as RectTransform).ToList();
		int count = list2.Count;
		int num = list.IndexOf(m_NavigationBehaviour.DeepestNestedFocus);
		if (num >= 0 && num < m_StartIndex)
		{
			m_StartIndex = num;
		}
		else if (num >= m_StartIndex + 6)
		{
			m_StartIndex = num - 6 + 1;
		}
		m_StartIndex = Mathf.Clamp(m_StartIndex, 0, Mathf.Max(0, count - 6));
		m_LeftArrow.Or(null)?.SetActive(m_StartIndex > 0);
		m_RightArrow.Or(null)?.SetActive(count > m_StartIndex + 6);
		if (count == 0 || list2.Any((RectTransform slot) => slot == null))
		{
			Content.anchoredPosition = Vector2.zero;
			m_Window.Or(null)?.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Content.rect.width);
			return;
		}
		RectTransform rectTransform = list2[0];
		RectTransform slot2 = list2[Mathf.Min(count, 6) - 1];
		RectTransform slot3 = list2[count - 1];
		if (m_Window != null)
		{
			float size = Content.rect.width - (RightEdge(slot3) - RightEdge(slot2));
			m_Window.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size);
		}
		float num2 = list2[m_StartIndex].localPosition.x - rectTransform.localPosition.x;
		Content.anchoredPosition = new Vector2(0f - num2, Content.anchoredPosition.y);
	}

	private static float RightEdge(RectTransform slot)
	{
		return slot.localPosition.x + slot.rect.xMax;
	}

	private void RestoreFocus(int previousFocusIndex)
	{
		if (previousFocusIndex >= 0)
		{
			List<IConsoleEntity> list = m_NavigationBehaviour.Entities.ToList();
			if (list.Count != 0)
			{
				m_NavigationBehaviour.FocusOnEntityManual(list.ElementAtOrDefault(Mathf.Min(previousFocusIndex, list.Count - 1)));
			}
		}
	}

	private void FocusFirstSlot()
	{
		if (m_NavigationBehaviour != null && m_NavigationBehaviour.DeepestNestedFocus == null)
		{
			m_NavigationBehaviour.FocusOnFirstValidEntity();
		}
	}

	private void OnDecline(InputActionEventData data)
	{
		base.ViewModel.CloseRequested.Execute();
	}
}
