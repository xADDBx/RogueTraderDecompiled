using System.Linq;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Designers.EventConditionActionSystem.ContextData;
using Kingmaker.ElementsSystem;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Persistence;

namespace Kingmaker.AreaLogic.Cutscenes;

[TypeId("a07b97ed760cca9409b22e2e3ebc622f")]
public class CommandAction : CommandBase
{
	private class Data
	{
		public bool StartedLoading;

		public bool RequestedSaveWithRerunAfterLoad;
	}

	public class PlayerData : ContextData<PlayerData>
	{
		public CutscenePlayerData Player { get; private set; }

		public PlayerData Setup(CutscenePlayerData player)
		{
			Player = player;
			return this;
		}

		protected override void Reset()
		{
			Player = null;
		}
	}

	public ActionList Action;

	protected override void OnRun(CutscenePlayerData player, bool skipping)
	{
		using (ContextData<PlayerData>.Request().Setup(player))
		{
			using ActionWithSaveNeedRerunAfterLoadContext actionWithSaveNeedRerunAfterLoadContext = ContextData<ActionWithSaveNeedRerunAfterLoadContext>.Request();
			Data commandData = player.GetCommandData<Data>(this);
			bool isLoadingInProcess = LoadingProcess.Instance.IsLoadingInProcess;
			Action.Run();
			commandData.StartedLoading = !isLoadingInProcess && LoadingProcess.Instance.IsLoadingInProcess;
			commandData.RequestedSaveWithRerunAfterLoad = commandData.StartedLoading && actionWithSaveNeedRerunAfterLoadContext.ActionWithSaveNeedRerunAfterLoad;
		}
	}

	public override bool IsFinished(CutscenePlayerData player)
	{
		if (player.GetCommandData<Data>(this).RequestedSaveWithRerunAfterLoad)
		{
			return !LoadingProcess.Instance.IsLoadingInProcess;
		}
		return true;
	}

	public override bool WaitForLoadingBeforeNextCommand(CutscenePlayerData player)
	{
		return player.GetCommandData<Data>(this).StartedLoading;
	}

	protected override void OnSetTime(double time, CutscenePlayerData player)
	{
	}

	public override string GetCaption()
	{
		if (Action == null || Action.Actions == null)
		{
			return "<b>Action</b> none";
		}
		GameAction gameAction = Action.Actions.FirstOrDefault();
		return "<b>Action</b> " + ((gameAction == null) ? "none" : (gameAction.GetCaption() + ((Action.Actions.Length > 1) ? (" and " + (Action.Actions.Length - 1) + " more") : "")));
	}
}
