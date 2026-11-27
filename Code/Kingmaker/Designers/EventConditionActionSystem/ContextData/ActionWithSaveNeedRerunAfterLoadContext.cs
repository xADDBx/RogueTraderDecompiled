using Kingmaker.ElementsSystem.ContextData;

namespace Kingmaker.Designers.EventConditionActionSystem.ContextData;

public class ActionWithSaveNeedRerunAfterLoadContext : ContextData<ActionWithSaveNeedRerunAfterLoadContext>
{
	public bool ActionWithSaveNeedRerunAfterLoad { get; private set; }

	public static void MarkToRerun()
	{
		ActionWithSaveNeedRerunAfterLoadContext current = ContextData<ActionWithSaveNeedRerunAfterLoadContext>.Current;
		if (current != null)
		{
			current.ActionWithSaveNeedRerunAfterLoad = true;
		}
	}

	protected override void Reset()
	{
		ActionWithSaveNeedRerunAfterLoad = false;
	}
}
