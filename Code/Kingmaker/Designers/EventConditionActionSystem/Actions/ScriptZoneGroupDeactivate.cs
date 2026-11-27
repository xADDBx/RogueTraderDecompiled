using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Persistence.Versioning;
using Kingmaker.View.MapObjects.SriptZones;
using Owlcat.QA.Validation;

namespace Kingmaker.Designers.EventConditionActionSystem.Actions;

[Group("Actions")]
[AllowMultipleComponents]
[PlayerUpgraderAllowed(true)]
[TypeId("a6b37a64e8cf6fb448bd846d19b2a38d")]
[KDB("Деактивирует все скриптзоны группы (объект с компонентом ScriptZoneGroupView). Действует как ScriptZoneDeactivate на каждую зону группы: юниты внутри зон считаются вышедшими, у зон срабатывают Exit Actions.")]
public class ScriptZoneGroupDeactivate : GameAction
{
	[AllowedEntityType(typeof(ScriptZoneGroupView))]
	[ValidateNotEmpty]
	public EntityReference Group;

	protected override void RunAction()
	{
		ScriptZoneGroupView scriptZoneGroupView = Group.FindView() as ScriptZoneGroupView;
		if ((bool)scriptZoneGroupView)
		{
			scriptZoneGroupView.SetActive(value: false);
		}
	}

	public override string GetCaption()
	{
		return $"Script Zone Group Deactivate ({Group})";
	}
}
