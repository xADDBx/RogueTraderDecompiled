using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

public class ProcessionalMapQuestMark : MonoBehaviour
{
	private Renderer[] _renderers;

	public void Initialize(ProcessionalMapObject owner)
	{
		base.name = owner.name + "_QuestMark";
	}

	public void SetVisibility(bool visible)
	{
		if (_renderers == null)
		{
			_renderers = GetComponentsInChildren<Renderer>(includeInactive: true);
		}
		Renderer[] renderers = _renderers;
		foreach (Renderer renderer in renderers)
		{
			if (renderer != null)
			{
				renderer.enabled = visible;
			}
		}
	}
}
