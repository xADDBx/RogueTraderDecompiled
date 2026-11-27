using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Kingmaker.Code.UI.MVVM.View.ActionBar;

public abstract class SurfaceActionBarSlotAbilityView : ActionBarBaseSlotView
{
	[Header("Insanity Mark")]
	[SerializeField]
	private Image m_InsanityMark;

	private VisibilityController m_InsanityMarkVisibility;

	public int Index => base.ViewModel?.Index ?? (-1);

	public bool IsHeroicAct => base.ViewModel?.IsHeroicAct ?? false;

	public bool IsDesperateMeasure => base.ViewModel?.IsDesperateMeasure ?? false;

	public bool IsInsanity => base.ViewModel?.IsInsanity ?? false;

	protected override void Awake()
	{
		base.Awake();
		m_InsanityMarkVisibility = VisibilityController.Control(m_InsanityMark);
	}

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		AddDisposable(base.ViewModel.Icon.Subscribe(delegate
		{
			UpdateInsanityMark();
		}));
	}

	protected override void DestroyViewImplementation()
	{
		m_InsanityMarkVisibility?.SetVisible(visible: false);
		base.DestroyViewImplementation();
	}

	private void UpdateInsanityMark()
	{
		m_InsanityMarkVisibility?.SetVisible(IsDesperateMeasure && IsInsanity);
	}
}
