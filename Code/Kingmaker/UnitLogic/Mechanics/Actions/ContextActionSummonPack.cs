using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Code.Enums.Helper;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.Random;
using Kingmaker.View;
using Pathfinding;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("2f5f27ffdd6568d499e237708550f5b5")]
public class ContextActionSummonPack : ContextAction
{
	[Serializable]
	public class Entry
	{
		[SerializeField]
		private BlueprintUnitReference m_Unit;

		[HideIf("UseContextValue")]
		public float Weight = 1f;

		public bool UseContextValue;

		[ShowIf("UseContextValue")]
		public ContextValue WeightValue;

		public ConditionsChecker Condition = new ConditionsChecker();

		[CanBeNull]
		public BlueprintUnit Unit => m_Unit?.Get();
	}

	private const float ContextWeightScale = 100f;

	private const int SpiralSearchRadius = 2;

	public ContextValue Count;

	[SerializeField]
	private BlueprintSummonPoolReference m_SummonPool;

	[SerializeField]
	private Entry[] m_Units = new Entry[0];

	[AllowedEntityType(typeof(LocatorView))]
	public EntityReference[] Locators = new EntityReference[0];

	public ActionList AfterSpawn = new ActionList();

	public bool DoNotLinkToCaster;

	public Entry[] Units => m_Units;

	[CanBeNull]
	public BlueprintSummonPool SummonPool => m_SummonPool?.Get();

	public override string GetCaption()
	{
		return $"Summon pack ({m_Units.Length} variants) x {Count} into {Locators.Length} locators";
	}

	protected override void RunAction()
	{
		MechanicEntity mechanicEntity = base.Context?.MaybeCaster;
		if (mechanicEntity == null)
		{
			Element.LogError(this, "Caster is missing");
			return;
		}
		int num = Count.Calculate(base.Context);
		if (num <= 0 || m_Units.Length == 0 || Locators.Length == 0)
		{
			return;
		}
		List<Entry> value;
		using (CollectionPool<List<Entry>, Entry>.Get(out value))
		{
			List<float> value2;
			using (CollectionPool<List<float>, float>.Get(out value2))
			{
				float totalWeight = CollectCandidates(value, value2);
				if (value.Count <= 0)
				{
					return;
				}
				List<Vector3> value3;
				using (CollectionPool<List<Vector3>, Vector3>.Get(out value3))
				{
					CollectLocatorPoints(value3);
					if (value3.Count <= 0)
					{
						return;
					}
					value3.Shuffle(PFStatefulRandom.Mechanics);
					int num2 = Mathf.Min(num, value3.Count);
					int num3 = 0;
					for (int i = 0; i < value3.Count; i++)
					{
						if (num3 >= num2)
						{
							break;
						}
						BlueprintUnit blueprintUnit = PickUnit(value, value2, totalWeight);
						if (blueprintUnit != null && TryFindSpawnPosition(blueprintUnit, value3[i], mechanicEntity, out var position))
						{
							SpawnUnit(mechanicEntity, blueprintUnit, position);
							num3++;
						}
					}
				}
			}
		}
	}

	private float CollectCandidates(List<Entry> candidates, List<float> weights)
	{
		float num = 0f;
		Entry[] units = m_Units;
		foreach (Entry entry in units)
		{
			if (entry?.Unit != null && entry.Condition.Check())
			{
				float num2 = Mathf.Max(0f, GetWeight(entry));
				candidates.Add(entry);
				weights.Add(num2);
				num += num2;
			}
		}
		return num;
	}

	private float GetWeight(Entry entry)
	{
		if (!entry.UseContextValue)
		{
			return entry.Weight;
		}
		return (float)entry.WeightValue.Calculate(base.Context) / 100f;
	}

	private void CollectLocatorPoints(List<Vector3> locatorPoints)
	{
		EntityReference[] locators = Locators;
		for (int i = 0; i < locators.Length; i++)
		{
			IEntityViewBase entityViewBase = locators[i]?.FindView().Or(null);
			if (entityViewBase != null)
			{
				locatorPoints.Add(entityViewBase.ViewTransform.position);
			}
		}
	}

	[CanBeNull]
	private static BlueprintUnit PickUnit(List<Entry> candidates, List<float> weights, float totalWeight)
	{
		if (totalWeight <= 0f)
		{
			return candidates.Random(PFStatefulRandom.Mechanics)?.Unit;
		}
		float num = PFStatefulRandom.Mechanics.Range(0f, totalWeight);
		float num2 = 0f;
		for (int i = 0; i < candidates.Count; i++)
		{
			num2 += weights[i];
			if (num2 >= num)
			{
				return candidates[i].Unit;
			}
		}
		return candidates[candidates.Count - 1].Unit;
	}

	private bool TryFindSpawnPosition(BlueprintUnit blueprint, Vector3 point, MechanicEntity caster, out Vector3 position)
	{
		position = point;
		CustomGridNode nearestNodeXZUnwalkable = ObstacleAnalyzer.GetNearestNodeXZUnwalkable(point);
		if (nearestNodeXZUnwalkable == null)
		{
			return false;
		}
		IntRect rectForSize = SizePathfindingHelper.GetRectForSize(blueprint.Size);
		WarhammerSingleNodeBlocker exceptBlocker = ((caster is BaseUnitEntity baseUnitEntity) ? baseUnitEntity.View.MovementAgent.Blocker : null);
		if (WarhammerBlockManager.Instance.CanUnitStandOnNode(rectForSize, nearestNodeXZUnwalkable, exceptBlocker))
		{
			position = nearestNodeXZUnwalkable.Vector3Position;
			return true;
		}
		foreach (CustomGridNodeBase item in GridAreaHelper.GetNodesSpiralAround(nearestNodeXZUnwalkable, rectForSize, 2))
		{
			if (WarhammerBlockManager.Instance.CanUnitStandOnNode(rectForSize, item, exceptBlocker))
			{
				position = item.Vector3Position;
				return true;
			}
		}
		return false;
	}

	private void SpawnUnit(MechanicEntity caster, BlueprintUnit blueprint, Vector3 position)
	{
		RulePerformSummonUnit rule = new RulePerformSummonUnit(caster, blueprint, position)
		{
			Context = base.Context,
			DoNotLinkToCaster = DoNotLinkToCaster
		};
		BaseUnitEntity summonedUnit = base.Context.TriggerRule(rule).SummonedUnit;
		if (summonedUnit == null)
		{
			return;
		}
		if (base.Context is AbilityExecutionContext { ExecutionFromPsychicPhenomena: not false })
		{
			summonedUnit.MarkSpawnFromPsychicPhenomena();
		}
		BlueprintSummonPool summonPool = SummonPool;
		if (summonPool != null)
		{
			Game.Instance.SummonPools.Register(summonPool, summonedUnit);
		}
		using (base.Context.GetDataScope(summonedUnit.ToITargetWrapper()))
		{
			AfterSpawn.Run();
		}
	}
}
