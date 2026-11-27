using System;
using Kingmaker.AreaLogic.Cutscenes;
using Kingmaker.View;
using Owlcat.Runtime.UI.ConsoleTools.GamepadInput;
using Rewired;
using UniRx;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.View.ProcessionalMap.InputLayers;

public class ProcessionalMapMainInputLayer : InputLayer, IDisposable
{
	private Vector2 m_RightStickVector;

	private InputBindStruct m_InputRightStickBind;

	private IDisposable m_FrameUpdate;

	public ProcessionalMapMainInputLayer()
	{
		m_InputRightStickBind = AddAxis2D(OnMoveRightStick, 2, 3, repeat: false);
		m_FrameUpdate = MainThreadDispatcher.LateUpdateAsObservable().Subscribe(delegate
		{
			OnUpdate();
		});
	}

	public void Dispose()
	{
		m_FrameUpdate?.Dispose();
		m_FrameUpdate = null;
		m_InputRightStickBind?.Dispose();
		m_InputRightStickBind = null;
	}

	private void OnMoveRightStick(InputActionEventData eventData, Vector2 vec)
	{
		if (!CutsceneLock.Active)
		{
			m_RightStickVector = vec;
		}
	}

	private void OnUpdate()
	{
		if (LayerBinded.Value)
		{
			if (m_RightStickVector != Vector2.zero)
			{
				UpdateCameraMovement();
			}
			m_RightStickVector = Vector2.zero;
		}
	}

	private void UpdateCameraMovement()
	{
		if (GamePad.Instance.Layers.Count <= 0 && !Game.Instance.ProcessionalMapTravelController.IsTravelling)
		{
			CameraRig instance = CameraRig.Instance;
			if (!(instance == null))
			{
				instance.ScrollBy2D(m_RightStickVector);
			}
		}
	}
}
