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
[TypeId("8870ca25950c902499e3705bac953e06")]
[KDB("Активирует все скриптзоны группы (объект с компонентом ScriptZoneGroupView). Действует как ScriptZoneActivate на каждую зону группы.")]
public class ScriptZoneGroupActivate : GameAction
{
	[AllowedEntityType(typeof(ScriptZoneGroupView))]
	[ValidateNotEmpty]
	public EntityReference Group;

	protected override void RunAction()
	{
		ScriptZoneGroupView scriptZoneGroupView = Group.FindView() as ScriptZoneGroupView;
		if ((bool)scriptZoneGroupView)
		{
			scriptZoneGroupView.SetActive(value: true);
		}
	}

	public override string GetCaption()
	{
		return $"Script Zone Group Activate ({Group})";
	}
}
