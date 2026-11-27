using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.Mechanics.Facts.Restrictions;
using Kingmaker.ElementsSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Designers.Mechanics.Facts;

[KDB("Модификатор геометрии контура Thunderous Echo. Вешается на таланты/фичи носителя и расширяет контур, который\r\nстроится вокруг паттерна атаки: добавляет диагональное распространение, включает в контур само ядро паттерна,\r\nзаставляет эхо задевать кастера и/или увеличивает радиус. Каждое поле работает только-на-включение/аддитивно\r\n(set-true), базовую настройку не выключает. Применяется и в превью, и в рантайме (мутирует событие\r\nRuleCalculatePatternContour).")]
[AllowMultipleComponents]
[AllowedOn(typeof(BlueprintUnitFact))]
[ComponentName("Pattern contour modifier")]
[TypeId("ba1c16a07de8cd34298dc06d2861ca73")]
public class PatternContourModifier : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculatePatternContour>, IRulebookHandler<RuleCalculatePatternContour>, ISubscriber, IInitiatorRulebookSubscriber, IHashable
{
	public RestrictionCalculator Restrictions = new RestrictionCalculator();

	[KDB("Включить распространение контура по диагонали (по умолчанию только ортогонально).")]
	public bool SetIncludeDiagonal;

	[KDB("Включить в контур клетки самого ядра паттерна атаки (по умолчанию ядро исключено).")]
	public bool SetIncludeCore;

	[KDB("Разрешить эху задевать самого кастера (по умолчанию кастер неуязвим к эху).")]
	public bool SetAffectsCaster;

	[KDB("На сколько клеток увеличить радиус контура (аддитивно к базовому радиусу).")]
	public int AddRange;

	public void OnEventAboutToTrigger(RuleCalculatePatternContour evt)
	{
		if (Restrictions.IsPassed(base.Fact, base.Context, evt, evt.Ability))
		{
			if (SetIncludeDiagonal)
			{
				evt.IncludeDiagonal = true;
			}
			if (SetIncludeCore)
			{
				evt.IncludeCorePattern = true;
			}
			if (SetAffectsCaster)
			{
				evt.AffectsCaster = true;
			}
			evt.Range += AddRange;
		}
	}

	public void OnEventDidTrigger(RuleCalculatePatternContour evt)
	{
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
