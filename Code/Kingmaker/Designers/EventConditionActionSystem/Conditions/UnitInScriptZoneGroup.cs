using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.View.MapObjects.SriptZones;
using Owlcat.QA.Validation;
using UnityEngine;

namespace Kingmaker.Designers.EventConditionActionSystem.Conditions;

[AllowMultipleComponents]
[TypeId("594efbc6c8404674eae422be84188b28")]
[KDB("Проверяет, что юнит находится хотя бы в одной активной скриптзоне группы (объект с компонентом ScriptZoneGroupView, зоны — его дочерние объекты). Юнит, который в этот же тик перешёл из одной зоны группы в другую, считается находящимся в группе — кондишен можно использовать в Exit Actions зоны.")]
public class UnitInScriptZoneGroup : Condition
{
	[ValidateNotNull]
	[SerializeReference]
	public AbstractUnitEvaluator Unit;

	[AllowedEntityType(typeof(ScriptZoneGroupView))]
	[ValidateNotEmpty]
	public EntityReference Group;

	protected override string GetConditionCaption()
	{
		return $"{Unit} is in script zone group ({Group})";
	}

	protected override bool CheckCondition()
	{
		ScriptZoneGroupView scriptZoneGroupView = Group.FindView() as ScriptZoneGroupView;
		if (scriptZoneGroupView != null)
		{
			return scriptZoneGroupView.ContainsUnit(Unit.GetValue());
		}
		return false;
	}
}
