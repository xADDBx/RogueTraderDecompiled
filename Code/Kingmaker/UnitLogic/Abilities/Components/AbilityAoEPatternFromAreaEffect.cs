using JetBrains.Annotations;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using UnityEngine;

namespace Kingmaker.UnitLogic.Abilities.Components;

[AllowedOn(typeof(BlueprintAbility))]
[KDB("Объявляет форму прицела абилки паттерном указанной зоны. Ничего не спавнит — нужен там, где зону создаёт код, а не ContextActionSpawnAreaEffect.\nНаправленный паттерн (конус, сектор, луч) прицеливается от кастера: вершина на соседней с ним клетке, ЛоС из его клетки. Остальные формы ставятся в точку клика, как и без этого компонента.")]
[TypeId("a722781a5eab77d4481ab44bd7f21244")]
public class AbilityAoEPatternFromAreaEffect : BlueprintComponent, IAbilityAoEPatternProviderHolder
{
	public class CasterEmittedPattern : IAbilityAoEPatternProvider
	{
		private readonly BlueprintAbilityAreaEffect m_AreaEffect;

		public BlueprintAbilityAreaEffect AreaEffect => m_AreaEffect;

		public bool IsIgnoreLos => Inner.IsIgnoreLos;

		public bool IsIgnorePreviewLos => Inner.IsIgnorePreviewLos;

		public bool ClipToAbilityRange => Inner.ClipToAbilityRange;

		public bool UseMeleeLos => Inner.UseMeleeLos;

		public bool IsIgnoreLevelDifference => Inner.IsIgnoreLevelDifference;

		public int PatternAngle => Inner.PatternAngle;

		public bool ExcludeUnwalkable => Inner.ExcludeUnwalkable;

		public TargetType Targets => Inner.Targets;

		public AoEPattern Pattern => Inner.Pattern;

		public bool CalculateAttackFromPatternCentre => !IsDirectional;

		private IAbilityAoEPatternProvider Inner => m_AreaEffect;

		private bool IsDirectional => Pattern?.CanBeDirectional ?? false;

		public CasterEmittedPattern([NotNull] BlueprintAbilityAreaEffect areaEffect)
		{
			m_AreaEffect = areaEffect;
		}

		public void OverridePattern(AoEPattern pattern)
		{
			Inner.OverridePattern(pattern);
		}

		public OrientedPatternData GetOrientedPattern(IAbilityDataProviderForPattern ability, CustomGridNodeBase casterNode, CustomGridNodeBase targetNode, bool coveredTargetsOnly = false)
		{
			CustomGridNodeBase actualCastNode;
			return AoEPatternHelper.GetOrientedPattern(ability, ability.Caster, m_AreaEffect.GetStretchedPattern(ability), this, casterNode, targetNode, castOnSameLevel: false, IsDirectional, coveredTargetsOnly, out actualCastNode);
		}
	}

	[SerializeField]
	private BlueprintAbilityAreaEffectReference m_AreaEffect;

	private CasterEmittedPattern m_PatternProvider;

	public BlueprintAbilityAreaEffect AreaEffect => m_AreaEffect?.Get();

	public IAbilityAoEPatternProvider PatternProvider
	{
		get
		{
			BlueprintAbilityAreaEffect areaEffect = AreaEffect;
			if (areaEffect == null)
			{
				return null;
			}
			CasterEmittedPattern patternProvider = m_PatternProvider;
			if (patternProvider == null || patternProvider.AreaEffect != areaEffect)
			{
				return m_PatternProvider = new CasterEmittedPattern(areaEffect);
			}
			return patternProvider;
		}
	}
}
