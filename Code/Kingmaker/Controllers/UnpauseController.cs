using Kingmaker.Controllers.Interfaces;
using Kingmaker.Networking;

namespace Kingmaker.Controllers;

public class UnpauseController : IControllerEnable, IController, IControllerDisable, IControllerTick
{
	private const float InvertPauseTimeScale = 0.6f;

	private bool m_WasPressed;

	public TickType GetTickType()
	{
		return TickType.Simulation;
	}

	public void Tick()
	{
		if (Game.Instance.IsControllerMouse && Game.Instance.InvertPauseButtonPressed != m_WasPressed)
		{
			m_WasPressed = Game.Instance.InvertPauseButtonPressed;
			Game.Instance.IsPaused = !Game.Instance.InvertPauseButtonPressed;
		}
		bool flag = Game.Instance.InvertPauseButtonPressed && !NetworkingManager.IsMultiplayer;
		Game.Instance.TimeController.PlayerTimeScale = (flag ? 0.6f : 1f);
	}

	public void OnEnable()
	{
		m_WasPressed = Game.Instance.InvertPauseButtonPressed;
	}

	public void OnDisable()
	{
		Game.Instance.TimeController.PlayerTimeScale = 1f;
	}
}
