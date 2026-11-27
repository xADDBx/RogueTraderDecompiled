using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.EntitySystem.Persistence.JsonUtility;
using Newtonsoft.Json;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Globalmap.ProcessionalMap;

public class ProcessionalMapRouteEntity : Entity, IHashable
{
	[JsonProperty]
	public bool IsCorridorRevealed;

	[JsonProperty]
	public bool IsTraversed;

	private string _routeKey;

	private bool _routeKeyResolved;

	public new ProcessionalMapRouteView View => (ProcessionalMapRouteView)base.View;

	public bool IsLocked
	{
		get
		{
			ProcessionalMapRouteView view = View;
			if (view == null || !view.HiddenAtStart)
			{
				return false;
			}
			if (!_routeKeyResolved)
			{
				ProcessionalMapObject nodeA = view.NodeA;
				ProcessionalMapObject nodeB = view.NodeB;
				_routeKey = ProcessionalMapState.RouteKey((nodeA != null) ? nodeA.Blueprint : null, (nodeB != null) ? nodeB.Blueprint : null);
				_routeKeyResolved = true;
			}
			return !Game.Instance.Player.ProcessionalMapState.IsRouteRevealed(_routeKey);
		}
	}

	protected ProcessionalMapRouteEntity(JsonConstructorMark _)
		: base(_)
	{
	}

	public ProcessionalMapRouteEntity(string uniqueId, bool isInGame)
		: base(uniqueId, isInGame)
	{
	}

	public ProcessionalMapRouteEntity(ProcessionalMapRouteView view)
		: this(view.UniqueId, view.IsInGameBySettings)
	{
	}

	protected override IEntityViewBase CreateViewForData()
	{
		return null;
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		result.Append(ref IsCorridorRevealed);
		result.Append(ref IsTraversed);
		return result;
	}
}
