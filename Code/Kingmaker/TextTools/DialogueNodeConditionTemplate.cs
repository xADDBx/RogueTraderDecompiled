using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.DialogSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.TextTools.Base;

namespace Kingmaker.TextTools;

public class DialogueNodeConditionTemplate : TextTemplate
{
	public const string TagName = "nc";

	public override int MinParameters => 2;

	public override int MaxParameters => 2;

	public override string Generate(bool capitalized, List<string> parameters)
	{
		BlueprintScriptableObject blueprintScriptableObject = ContextData<DialogNodeDataContext>.Current?.NodeBlueprint ?? Game.Instance.DialogController.CurrentCue;
		DialogueNodeTagConditionsChecker dialogueNodeTagConditionsChecker = blueprintScriptableObject?.GetComponent<DialogueNodeTagConditionsChecker>();
		if (dialogueNodeTagConditionsChecker == null)
		{
			PFLog.Default.Error("Dialogue node contains tag {nc} but node " + blueprintScriptableObject.NameSafe() + " itself doesn't contains DialogueNodeTagConditionsChecker component!");
			return "";
		}
		int index = ((!dialogueNodeTagConditionsChecker.CheckConditions()) ? 1 : 0);
		return parameters[index];
	}
}
