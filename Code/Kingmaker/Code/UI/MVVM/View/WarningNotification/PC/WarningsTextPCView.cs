using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.WarningNotification.PC;

public class WarningsTextPCView : WarningsTextView
{
	[Header("PC Part")]
	[SerializeField]
	private float m_MoveShift = 150f;

	protected override void BindViewImplementation()
	{
		base.BindViewImplementation();
		AddDisposable(base.ViewModel.IsEtudeCounterShowing.Skip(1).Subscribe(delegate
		{
			UpdateMovePosition();
		}));
	}

	protected override float GetMoveShift()
	{
		return base.GetMoveShift() + (base.ViewModel.IsEtudeCounterShowing.Value ? m_MoveShift : 0f);
	}
}
