using Kingmaker.Controllers.ProcessionalMap;
using Kingmaker.GameCommands;
using Kingmaker.UI.Common;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

[DisallowMultipleComponent]
public class ProcessionalMapPrototypeRoot : MonoBehaviour
{
	private const float DebugPanelWidth = 260f;

	private const float DebugPanelMargin = 10f;

	[Header("Scene refs")]
	[Tooltip("Authoring convenience only: the controllers find the mover in the scene themselves.")]
	public ProcessionalMapShipMover Mover;

	[Header("Setup")]
	[Tooltip("Draw an on-screen map object list with click-to-travel. Debug aid, not real UI.")]
	public bool EnableDebugPanel;

	private static ProcessionalMapController Controller
	{
		get
		{
			if (!Game.HasInstance)
			{
				return null;
			}
			return Game.Instance.ProcessionalMapController;
		}
	}

	private void OnGUI()
	{
		if (!EnableDebugPanel)
		{
			return;
		}
		ProcessionalMapController controller = Controller;
		if (controller == null)
		{
			return;
		}
		GUILayout.BeginArea(new Rect(10f, 10f, 260f, (float)Screen.height - 20f), GUI.skin.box);
		ProcessionalMapShipMover mover = controller.Mover;
		GUILayout.Label((controller.IsTravelling && mover != null) ? $"Travelling... {mover.Percent:F2}" : ("At: " + MapObjectName(controller.CurrentMapObject)));
		if (GUILayout.Button("Reset to start"))
		{
			controller.ResetToStartMapObject();
		}
		GUILayout.Space(6f);
		foreach (ProcessionalMapObjectEntity mapObject in controller.MapObjects)
		{
			bool flag = controller.CanTravelTo(mapObject);
			string obj = ((mapObject == controller.CurrentMapObject) ? "[here]" : ((!mapObject.IsVisibleOnMap) ? "[hidden]" : (flag ? "[go]" : (mapObject.IsVisited ? "[visited]" : "[revealed]"))));
			GUI.enabled = flag;
			if (GUILayout.Button(obj + " " + MapObjectName(mapObject)) && UINetUtility.IsControlMainCharacterWithWarning())
			{
				Game.Instance.GameCommandQueue.TravelToProcessionalMapObject(mapObject);
			}
			GUI.enabled = true;
		}
		ProcessionalMapObjectEntity currentMapObject = controller.CurrentMapObject;
		if (currentMapObject != null && !controller.IsTravelling)
		{
			GUILayout.Space(6f);
			foreach (ProcessionalMapObjectInteraction availableInteraction in controller.GetAvailableInteractions(currentMapObject))
			{
				if (GUILayout.Button($"{availableInteraction.Type}: {availableInteraction.Actions.NameSafe()}") && UINetUtility.IsControlMainCharacterWithWarning())
				{
					int num = currentMapObject.Blueprint.Interactions.IndexOf(availableInteraction);
					if (num >= 0)
					{
						Game.Instance.GameCommandQueue.RunProcessionalMapObjectInteraction(currentMapObject, num);
					}
				}
			}
		}
		GUILayout.EndArea();
	}

	private static string MapObjectName(ProcessionalMapObjectEntity mapObject)
	{
		if (!(mapObject?.View != null))
		{
			return "<none>";
		}
		return mapObject.View.name;
	}
}
