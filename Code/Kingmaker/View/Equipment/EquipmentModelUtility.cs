using UnityEngine;

namespace Kingmaker.View.Equipment;

public static class EquipmentModelUtility
{
	public static void DestroyDetached(GameObject model)
	{
		if (!(model == null))
		{
			model.SetActive(value: false);
			model.transform.SetParent(null, worldPositionStays: false);
			Object.Destroy(model);
		}
	}
}
