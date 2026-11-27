using Kingmaker.Blueprints;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.ElementsSystem.ContextData;

namespace Kingmaker.DialogSystem;

public class DialogNodeDataContext : ContextData<DialogNodeDataContext>
{
	public BlueprintScriptableObject NodeBlueprint { get; private set; }

	public DialogNodeDataContext Setup(BlueprintCue cue)
	{
		return SetBlueprint(cue);
	}

	public DialogNodeDataContext Setup(BlueprintAnswer answer)
	{
		return SetBlueprint(answer);
	}

	private DialogNodeDataContext SetBlueprint(BlueprintScriptableObject blueprint)
	{
		NodeBlueprint = blueprint;
		return this;
	}

	protected override void Reset()
	{
		NodeBlueprint = null;
	}
}
