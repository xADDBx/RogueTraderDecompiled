using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Units;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility.Attributes;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.Mechanics.Actions;

[KDB("Двигает цель в клетку, выбранную относительно кастера, с обходом препятствий настолько насколько позволяет указанное в клетках расстояние")]
[TypeId("631e19e9797d9204392bde5628acaf81")]
public class ContextActionRunAwayFromCaster : ContextAction
{
	[SerializeField]
	[KDB("Количество клеток ОТ кастера")]
	private ContextValue _cells;

	[SerializeField]
	[KDB("Двигает цель в случайно выбранную клетку в радиусе вокруг кастера, вместо клетки на линии от кастера")]
	private bool _randomCellAtRadius;

	[SerializeField]
	[ShowIf("_randomCellAtRadius")]
	[KDB("При установленном флаге случайная клетка выбирается на любом расстоянии от кастера в пределах указанного радиуса. Без галки - только на границе радиуса. Если там встать негде, то на клетку ближе, и т.д.")]
	private bool _withinRadius;

	[SerializeField]
	private bool _provokeAttackOfOpportunity;

	[SerializeField]
	private bool _ignoreThreateningArea;

	public override string GetCaption()
	{
		if (!_randomCellAtRadius)
		{
			return $"Run away from caster for {_cells} cells";
		}
		return string.Format("Run to a random cell {0} {1} cells around caster", _withinRadius ? "within" : "at", _cells);
	}

	protected override void RunAction()
	{
		if (base.Target.Entity == null)
		{
			Element.LogError(this, "Target unit is missing");
			return;
		}
		MechanicEntity entity = base.Target.Entity;
		UnitEntity unit = entity as UnitEntity;
		if (unit == null || unit.MaybeMovementAgent == null || !unit.CanMove)
		{
			return;
		}
		MechanicEntity maybeCaster = base.Context.MaybeCaster;
		CustomGridNodeBase customGridNodeBase = maybeCaster?.Position.GetNearestNodeXZ();
		CustomGridNodeBase startNode = unit.Position.GetNearestNodeXZ();
		if (customGridNodeBase == null || startNode == null)
		{
			return;
		}
		int num = _cells.Calculate(base.Context);
		CustomGridNodeBase customGridNodeBase2 = (_randomCellAtRadius ? FindRandomCellInRadius(unit, maybeCaster, customGridNodeBase, num) : FindCellAwayFromCaster(unit, customGridNodeBase, startNode, num));
		if (customGridNodeBase2 == null)
		{
			return;
		}
		float maxLength = (float)num * unit.Blueprint.WarhammerMovementApPerCell;
		MechanicsContext context = base.Context;
		ForcedMoveParams parameters = new ForcedMoveParams(_provokeAttackOfOpportunity, _ignoreThreateningArea, passThroughUnits: false);
		UnitForcedMoveService.Instance.TryMoveToNode(unit, customGridNodeBase2, parameters, (WarhammerPathPlayer path) => WarhammerPathHelper.ConstructPathTrimmedByLength(path, unit, maxLength), delegate(ForcedMoveResult result)
		{
			EventBus.RaiseEvent(delegate(IUnitAbilityNonPushForceMoveHandler h)
			{
				h.HandleUnitNonPushForceMove(startNode.CellDistanceTo(result.Destination), context, unit);
			});
		});
	}

	[CanBeNull]
	private CustomGridNodeBase FindRandomCellInRadius(UnitEntity unit, MechanicEntity caster, CustomGridNodeBase casterNode, int cells)
	{
		List<CustomGridNodeBase> value;
		using (CollectionPool<List<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			int num = 0;
			foreach (CustomGridNodeBase item in GridAreaHelper.GetNodesSpiralAround(casterNode, caster.SizeRect, cells))
			{
				int num2 = casterNode.CellDistanceTo(item);
				if (num2 <= cells && (_withinRadius || num2 >= num) && unit.CanStandHere(item))
				{
					if (!_withinRadius && num2 > num)
					{
						value.Clear();
						num = num2;
					}
					value.Add(item);
				}
			}
			return (value.Count > 0) ? value[unit.Random.Range(0, value.Count)] : null;
		}
	}

	[CanBeNull]
	private static CustomGridNodeBase FindCellAwayFromCaster(UnitEntity unit, CustomGridNodeBase casterNode, CustomGridNodeBase startNode, int cells)
	{
		int num = casterNode.CoordinatesInGrid.Direction(startNode.CoordinatesInGrid);
		if (num < 0)
		{
			return null;
		}
		CustomGridNodeBase result = null;
		CustomGridNodeBase customGridNodeBase = startNode;
		for (int i = 0; i < cells; i++)
		{
			customGridNodeBase = customGridNodeBase.GetNeighbourAlongDirection(num, checkConnectivity: false);
			if (customGridNodeBase == null)
			{
				break;
			}
			if (unit.CanStandHere(customGridNodeBase))
			{
				result = customGridNodeBase;
			}
		}
		return result;
	}
}
