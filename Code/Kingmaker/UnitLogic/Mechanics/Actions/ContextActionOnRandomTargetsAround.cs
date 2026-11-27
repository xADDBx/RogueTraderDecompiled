using System;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Groups;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.Random;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.UnitLogic.Mechanics.Actions;

[TypeId("2dcc60a5b076f0047b982e9d4c04b226")]
public class ContextActionOnRandomTargetsAround : ContextAction
{
	public bool OnEnemies = true;

	[HideIf("OnEnemies")]
	public bool OnlyAllies;

	public ActionList Actions;

	public int NumberOfTargets;

	public int TilesRadius;

	public bool LowestWounds;

	public bool HighestWounds;

	public bool AffectDead;

	public bool AffectUnconscious;

	[SerializeField]
	[KDB("Также учитывать цели, стоящие в целевых клетках (по умолчанию берутся только цели вокруг целевых клеток)")]
	private bool m_IncludeTargetCells;

	[SerializeField]
	[KDB("Также выбирать в качестве целей неразрушенные кавера")]
	private bool m_IncludeDestructibleCovers;

	[SerializeField]
	private BlueprintUnitFactReference m_FilterNoFact;

	[SerializeField]
	private BlueprintUnitFactReference m_FilterHasFact;

	public BlueprintUnitFact FilterNoFact => m_FilterNoFact?.Get();

	public BlueprintUnitFact FilterHasFact => m_FilterHasFact?.Get();

	public override string GetCaption()
	{
		return "Run a context action on random targets around";
	}

	protected override void RunAction()
	{
		if ((bool)ContextData<UnitHelper.PreviewUnit>.Current || base.Context.MaybeCaster.IsPreview())
		{
			return;
		}
		MechanicEntity caster = base.Context.MaybeCaster;
		if (caster == null)
		{
			return;
		}
		List<MechanicEntity> value;
		using (CollectionPool<List<MechanicEntity>, MechanicEntity>.Get(out value))
		{
			foreach (CustomGridNodeBase item2 in GridAreaHelper.GetNodesSpiralAround(base.Target.NearestNode, base.Target.SizeRect, TilesRadius))
			{
				BaseUnitEntity unit = item2.GetUnit();
				if (unit != null && !value.HasItem(unit))
				{
					value.Add(unit);
				}
				TryAddCover(item2, value);
			}
			if (m_IncludeTargetCells)
			{
				foreach (CustomGridNodeBase node in GridAreaHelper.GetNodes(base.Target.NearestNode, base.Target.SizeRect))
				{
					BaseUnitEntity[] array = node.GetAllUnits() ?? Array.Empty<BaseUnitEntity>();
					foreach (BaseUnitEntity item in array)
					{
						if (!value.HasItem(item))
						{
							value.Add(item);
						}
					}
					TryAddCover(node, value);
				}
			}
			if (OnEnemies)
			{
				value.RemoveAll(delegate(MechanicEntity p)
				{
					PartCombatGroup combatGroupOptional2 = p.GetCombatGroupOptional();
					return combatGroupOptional2 != null && !combatGroupOptional2.IsEnemy(caster);
				});
			}
			if (OnlyAllies)
			{
				value.RemoveAll(delegate(MechanicEntity p)
				{
					PartCombatGroup combatGroupOptional = p.GetCombatGroupOptional();
					return combatGroupOptional == null || !combatGroupOptional.IsAlly(caster);
				});
			}
			value.RemoveAll((MechanicEntity p) => TargetingRestrictionHelper.IsForbiddenForInteractor(caster, p));
			if (!AffectDead)
			{
				value.RemoveAll((MechanicEntity p) => p.IsDead);
			}
			if (!AffectUnconscious)
			{
				value.RemoveAll(delegate(MechanicEntity p)
				{
					PartLifeState lifeStateOptional = p.GetLifeStateOptional();
					return lifeStateOptional != null && !lifeStateOptional.IsConscious;
				});
			}
			if (value.Empty())
			{
				return;
			}
			if (FilterNoFact != null)
			{
				value.RemoveAll((MechanicEntity p) => p.Facts.Contains(FilterNoFact));
			}
			if (FilterHasFact != null)
			{
				value.RemoveAll((MechanicEntity p) => !p.Facts.Contains(FilterHasFact));
			}
			if (LowestWounds)
			{
				int lowest = int.MaxValue;
				foreach (MechanicEntity item3 in value)
				{
					if (GetHitPointsLeft(item3) < lowest)
					{
						lowest = GetHitPointsLeft(item3);
					}
				}
				value.RemoveAll((MechanicEntity p) => GetHitPointsLeft(p) > lowest);
			}
			if (HighestWounds)
			{
				int highest = 0;
				foreach (MechanicEntity item4 in value)
				{
					if (GetHitPointsLeft(item4) > highest)
					{
						highest = GetHitPointsLeft(item4);
					}
				}
				value.RemoveAll((MechanicEntity p) => GetHitPointsLeft(p) < highest);
			}
			int num = NumberOfTargets;
			while (num > 0 && !value.Empty())
			{
				MechanicEntity mechanicEntity = value.Random(PFStatefulRandom.Mechanics);
				using (base.Context.GetDataScope(mechanicEntity.ToITargetWrapper()))
				{
					Actions.Run();
				}
				value.Remove(mechanicEntity);
				num--;
			}
		}
	}

	private void TryAddCover(CustomGridNodeBase node, List<MechanicEntity> targets)
	{
		if (m_IncludeDestructibleCovers)
		{
			MechanicEntity intactCover = node.GetIntactCover();
			if (intactCover != null && !targets.HasItem(intactCover))
			{
				targets.Add(intactCover);
			}
		}
	}

	private static int GetHitPointsLeft(MechanicEntity entity)
	{
		return entity.GetHealthOptional()?.HitPointsLeft ?? 0;
	}
}
