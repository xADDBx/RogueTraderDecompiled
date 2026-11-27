using Kingmaker.Controllers.ProcessionalMap;
using Kingmaker.GameCommands;
using Kingmaker.Globalmap.ProcessionalMap;
using Kingmaker.UI.Common;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.Controllers.Clicks.Handlers;

public class ProcessionalMapClickObjectHandler : IClickEventHandler
{
	private const int LeftMouseButton = 0;

	public PointerMode GetMode()
	{
		return PointerMode.Default;
	}

	public HandlerPriorityResult GetPriority(GameObject gameObject, Vector3 worldPosition)
	{
		return new HandlerPriorityResult((GetMapObject(gameObject) != null) ? 1f : 0f);
	}

	public bool OnClick(GameObject gameObject, Vector3 worldPosition, int button, bool simulate = false, bool muteEvents = false)
	{
		if (button != 0)
		{
			return false;
		}
		ProcessionalMapController processionalMapController = Game.Instance.ProcessionalMapController;
		if (processionalMapController == null || processionalMapController.IsTravelling)
		{
			return false;
		}
		ProcessionalMapObjectEntity processionalMapObjectEntity = GetMapObject(gameObject)?.Data;
		if (!processionalMapController.CanTravelTo(processionalMapObjectEntity) || !UINetUtility.IsControlMainCharacterWithWarning())
		{
			return false;
		}
		Game.Instance.GameCommandQueue.TravelToProcessionalMapObject(processionalMapObjectEntity);
		return true;
	}

	private static ProcessionalMapObject GetMapObject(GameObject gameObject)
	{
		if (!(gameObject != null))
		{
			return null;
		}
		return gameObject.GetComponentNonAlloc<ProcessionalMapObject>();
	}
}
