using System.Collections.Generic;
using Kingmaker.AreaLogic.Etudes;
using Owlcat.Runtime.Core.Utility;
using UnityEngine;

namespace Kingmaker.Code.UI.MVVM.VM.ServiceWindows.LocalMap.Utils;

public static class LocalMapModel
{
	public static readonly HashSet<ILocalMapMarker> Markers = new HashSet<ILocalMapMarker>();

	public static Bounds CurrentBounds => EtudeBracketOverrideAreaBounds.GetLocalMapBounds(Game.Instance.CurrentlyLoadedAreaPart);

	public static bool IsInCurrentArea(Vector3 pos)
	{
		return CurrentBounds.ContainsXZ(pos);
	}
}
