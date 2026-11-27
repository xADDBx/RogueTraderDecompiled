using System.Collections.Generic;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.Sound;

[RequireComponent(typeof(AudioZone))]
public class AudioZonePolygon : PolygonComponent
{
	public const int MinPoints = 3;

	public AudioZonePolygon()
	{
		base.Closed = true;
	}

	public bool ContainsLocalPointXZ(Vector3 localPoint)
	{
		List<Vector3> points = base.Points;
		if (points.Count < 3)
		{
			return false;
		}
		bool flag = false;
		int num = 0;
		int index = points.Count - 1;
		while (num < points.Count)
		{
			Vector3 vector = points[num];
			Vector3 vector2 = points[index];
			if (vector.z <= localPoint.z != vector2.z <= localPoint.z)
			{
				float num2 = (localPoint.z - vector.z) / (vector2.z - vector.z);
				if (localPoint.x < vector.x + num2 * (vector2.x - vector.x))
				{
					flag = !flag;
				}
			}
			index = num++;
		}
		return flag;
	}

	protected override void OnDrawGizmosSelected()
	{
	}
}
