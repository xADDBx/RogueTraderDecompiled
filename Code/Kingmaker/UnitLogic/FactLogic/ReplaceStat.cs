using System;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats.Base;
using Kingmaker.UnitLogic.Mechanics.Facts;
using Kingmaker.Utility.Attributes;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.UnitLogic.FactLogic;

[Serializable]
[TypeId("5892c65f961d47f7b67f04073017fc22")]
public abstract class ReplaceStat : MechanicEntityFactComponentDelegate, IHashable
{
	public enum Attributes
	{
		Unknown,
		WarhammerBallisticSkill,
		WarhammerWeaponSkill,
		WarhammerStrength,
		WarhammerToughness,
		WarhammerAgility,
		WarhammerIntelligence,
		WarhammerPerception,
		WarhammerWillpower,
		WarhammerFellowship,
		WarhammerMedicae
	}

	[SerializeField]
	[Tooltip("Рестрикшн не предотвращает добавление оверрайда юниту. Он проверяется при каждой попытке использовать этот оверрайд и не использует его, если рестрикшн не пройден.")]
	private RestrictionCalculator m_RestrictionCalculator;

	[SerializeField]
	[KDB("Стат, который подменяем:\n* Для компонента ReplaceStatAttribute: сюда можно ставить ТОЛЬКО атрибут. Компонент подменяет стат целиком, любое обращение к Original Stat вернёт New Attribute. Скилл/сейв/HitPoints/Resolve сюда ставить нельзя: их значение кастуется к своему типу (например, к ModifiableValueSkill) и будет InvalidCastException.\n* Для компонента ReplaceBaseStatValue: сюда ставим производный стат (скилл, сейв, HitPoints, Resolve). Компонент меняет только атрибут, от которого стат скалируется, ранги самого стата сохраняются. Атрибут сюда ставить бессмысленно - компонент молча ничего не сделает.")]
	protected StatType m_OriginalStat;

	[SerializeField]
	[KDB("Атрибут, которым подменяем:\n* Для компонента ReplaceStatAttribute: его значение будет возвращаться вместо Original Stat.\n* Для компонента ReplaceBaseStatValue: Original Stat начнёт скалироваться от него вместо своего родного атрибута.\n")]
	protected Attributes m_NewAttribute;

	[SerializeField]
	[KDB("Если галочка установлен, стат будет подменяться только если New Attribute выше, чем Previous Attribute To Compare.\nСравнение делается ОДИН раз — в момент выдачи факта и при загрузке сейва. Если статы изменятся позже, выбор не пересчитается.")]
	protected bool m_OnlyIfHigher;

	[SerializeField]
	[ShowIf("m_OnlyIfHigher")]
	[KDB("С чем сравниваем New Attribute при установленной галочке Only If Higher. Обычно это родной атрибут для Original Stat.")]
	protected Attributes m_PreviousAttributeToCompare;

	public RestrictionCalculator RestrictionCalculator => m_RestrictionCalculator;

	public StatType OriginalStat => m_OriginalStat;

	public Attributes NewAttribute => m_NewAttribute;

	public bool OnlyIfHigher => m_OnlyIfHigher;

	public Attributes PreviousAttributeToCompare => m_PreviousAttributeToCompare;

	protected StatType PreviousAttributeToCompareStat => GetStat(m_PreviousAttributeToCompare);

	protected static StatType GetStat(Attributes attribute)
	{
		return attribute switch
		{
			Attributes.WarhammerBallisticSkill => StatType.WarhammerBallisticSkill, 
			Attributes.WarhammerWeaponSkill => StatType.WarhammerWeaponSkill, 
			Attributes.WarhammerStrength => StatType.WarhammerStrength, 
			Attributes.WarhammerToughness => StatType.WarhammerToughness, 
			Attributes.WarhammerAgility => StatType.WarhammerAgility, 
			Attributes.WarhammerIntelligence => StatType.WarhammerIntelligence, 
			Attributes.WarhammerPerception => StatType.WarhammerPerception, 
			Attributes.WarhammerWillpower => StatType.WarhammerWillpower, 
			Attributes.WarhammerFellowship => StatType.WarhammerFellowship, 
			Attributes.WarhammerMedicae => StatType.SkillMedicae, 
			Attributes.Unknown => StatType.Unknown, 
			_ => throw new ArgumentOutOfRangeException("attribute", attribute, null), 
		};
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
