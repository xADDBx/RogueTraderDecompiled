using Kingmaker.AreaLogic.Etudes;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using UnityEngine;

namespace Kingmaker.EntitySystem.Persistence.Versioning.PlayerUpgraderOnlyActions;

[TypeId("85db3200b7a7ea34ca4c6e8b10047fb2")]
public class RemoveExcludedAreasToExplore : PlayerUpgraderOnlyAction
{
	[SerializeField]
	private BlueprintEtudeReference m_Etude;

	public override string GetCaption()
	{
		return "Remove excluded areas to explore (" + m_Etude.NameSafe() + ")";
	}

	public override string GetDescription()
	{
		return "Убирает из сохранённого списка систем для исследования в " + m_Etude.NameSafe() + " те системы, которые сейчас стоят в исключениях у EtudeBracketAllPlanetsVisited.";
	}

	protected override void RunActionOverride()
	{
		BlueprintEtude blueprintEtude = m_Etude.Get();
		if (blueprintEtude != null)
		{
			Game.Instance.Player.EtudesSystem.Etudes.Get(blueprintEtude)?.CallComponentsWithRuntime(delegate(EtudeBracketAllPlanetsVisited component, EntityFactComponent _)
			{
				component.RemoveExcludedAreasToExplore();
			});
		}
	}
}
