using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.EntitySystem.Properties;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Patterns;
using Kingmaker.Utility;
using StateHasher.Core;
using UnityEngine;
using UnityEngine.Pool;

namespace Kingmaker.Designers.Mechanics.Facts;

[KDB("Кистоун-пассив Thunderous Echo. Когда носитель завершает каст подходящей абилки/атаки, доставляет эффекты\r\nзаданных абилок (урон, баффы и т.п.) во все клетки контура вокруг паттерна атаки. Абилка с ContourTargetsAbility\r\nкастуется со своим FX (и волной, если она задана) в каждую клетку контура, даже пустую - FX проиграется и без целей;\r\nостальные абилки применяются только к юнитам на контуре. Большой юнит получает эффект за каждую свою клетку в\r\nконтуре. Непроходимые клетки в контур не входят. Эхо ложится после основной атаки. Гейтится Restrictions и белым\r\nсписком абилок/групп.")]
[AllowMultipleComponents]
[AllowedOn(typeof(BlueprintUnitFact))]
[ComponentName("Contour deliver ability effects on cast")]
[TypeId("52b0600e53673d84289cc615a3b325c8")]
public class ContourDeliverAbilityEffectsOnCast : UnitFactComponentDelegate, IAbilityExecutionProcessHandler<EntitySubscriber>, IAbilityExecutionProcessHandler, ISubscriber<IMechanicEntity>, ISubscriber, IEventTag<IAbilityExecutionProcessHandler, EntitySubscriber>, IContourCoreProvider, IContourProvider, IHashable
{
	[KDB("Абилки, эффекты которых доставляются в каждую клетку контура вокруг атаки. У каждой доставленной абилки сохраняется её identity (для урона, баффов и т.п.).")]
	[SerializeField]
	private BlueprintAbilityReference[] m_DeliveredAbilities = new BlueprintAbilityReference[0];

	[KDB("Условие срабатывания эха. Проверяется по носителю и кастуемой абилке (напр. тип урона дробящий, оружие нужного класса). Эхо доставляется только если условие выполнено.")]
	public RestrictionCalculator Restrictions = new RestrictionCalculator();

	[KDB("Белый список абилок, при касте которых срабатывает эхо. Пусто = любая абилка.")]
	[SerializeField]
	private BlueprintAbilityReference[] m_Abilities = new BlueprintAbilityReference[0];

	[KDB("Белый список групп абилок, при касте которых срабатывает эхо. Пусто = любая группа.")]
	[SerializeField]
	private BlueprintAbilityGroupReference[] m_AbilityGroups = new BlueprintAbilityGroupReference[0];

	public ReferenceArrayProxy<BlueprintAbility> DeliveredAbilities
	{
		get
		{
			BlueprintReference<BlueprintAbility>[] deliveredAbilities = m_DeliveredAbilities;
			return deliveredAbilities;
		}
	}

	public ReferenceArrayProxy<BlueprintAbility> Abilities
	{
		get
		{
			BlueprintReference<BlueprintAbility>[] abilities = m_Abilities;
			return abilities;
		}
	}

	public ReferenceArrayProxy<BlueprintAbilityGroup> AbilityGroups
	{
		get
		{
			BlueprintReference<BlueprintAbilityGroup>[] abilityGroups = m_AbilityGroups;
			return abilityGroups;
		}
	}

	public ReferenceArrayProxy<BlueprintAbility> ContourAbilities
	{
		get
		{
			BlueprintReference<BlueprintAbility>[] deliveredAbilities = m_DeliveredAbilities;
			return deliveredAbilities;
		}
	}

	public void HandleExecutionProcessStart(AbilityExecutionContext context)
	{
	}

	public void HandleExecutionProcessEnd(AbilityExecutionContext context)
	{
		if (!Restrictions.IsPassed(base.Fact, context, null, context.Ability) || !AbilityMatches(context.Ability))
		{
			return;
		}
		HashSet<CustomGridNodeBase> value;
		using (CollectionPool<HashSet<CustomGridNodeBase>, CustomGridNodeBase>.Get(out value))
		{
			OrientedPatternData pattern = context.Pattern;
			ContourDeliveryHelper.CollectCoreNodes(in pattern, context.ClickedTarget.Entity, context.ClickedTarget.NearestNode, value, out var anchor);
			ContourDeliveryHelper.DeliverAroundCore(context.Caster, value, DeliveredAbilities, context, anchor);
		}
	}

	private bool AbilityMatches(AbilityData spell)
	{
		BlueprintAbilityReference[] abilities = m_Abilities;
		bool flag = abilities != null && abilities.Length > 0;
		BlueprintAbilityGroupReference[] abilityGroups = m_AbilityGroups;
		bool flag2 = abilityGroups != null && abilityGroups.Length > 0;
		if (!flag && !flag2)
		{
			return true;
		}
		if (flag)
		{
			abilities = m_Abilities;
			for (int i = 0; i < abilities.Length; i++)
			{
				BlueprintAbility blueprintAbility = abilities[i]?.Get();
				if (blueprintAbility != null && blueprintAbility == spell.Blueprint)
				{
					return true;
				}
			}
		}
		if (flag2 && spell.AbilityGroups != null)
		{
			abilityGroups = m_AbilityGroups;
			for (int i = 0; i < abilityGroups.Length; i++)
			{
				BlueprintAbilityGroup blueprintAbilityGroup = abilityGroups[i]?.Get();
				if (blueprintAbilityGroup != null && spell.AbilityGroups.Contains(blueprintAbilityGroup))
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool MatchesForPreview(AbilityData ability)
	{
		if (ability == null || !AbilityMatches(ability))
		{
			return false;
		}
		MechanicEntity caster = ability.Caster;
		if (caster == null)
		{
			return false;
		}
		PropertyContext context = new PropertyContext(caster, null, null, null, null, ability);
		return Restrictions.IsPassed(context);
	}

	public void CollectContourCore(OrientedPatternData corePattern, MechanicEntity caster, TargetWrapper target, HashSet<CustomGridNodeBase> coreOut)
	{
		ContourDeliveryHelper.CollectCoreNodes(in corePattern, target?.Entity, target?.NearestNode, coreOut);
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
