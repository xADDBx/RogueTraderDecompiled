using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Mechanics.Entities;
using Kingmaker.StateHasher.Hashers;
using Kingmaker.Utility.CodeTimer;
using Kingmaker.Utility.DotNetExtensions;
using Newtonsoft.Json;
using Owlcat.Runtime.Core.Utility;
using StateHasher.Core;
using StateHasher.Core.Hashers;
using UnityEngine;

namespace Kingmaker.AreaLogic.Cutscenes;

public class CutscenePlayerTrackData : IHashable
{
	[JsonProperty]
	public double PlayTime;

	[JsonProperty]
	public bool IsPlaying;

	[JsonProperty]
	public CutscenePlayerGateData StartGate;

	[JsonProperty]
	public CutscenePlayerGateData EndGate;

	[JsonProperty]
	public int TrackIndex;

	[JsonProperty]
	public int CommandIndex;

	[JsonProperty]
	public bool SignalSent;

	[JsonProperty]
	public List<EntityRef> ControlledUnits;

	private bool m_Terminated;

	private bool m_WaitForLoadingBeforeNextCommand;

	public Track Track => StartGate.Gate.StartedTracks[TrackIndex];

	public CommandBase Command
	{
		get
		{
			if (CommandIndex < 0 || CommandIndex >= Track.Commands.Count)
			{
				return null;
			}
			return Track.Commands[CommandIndex];
		}
	}

	public bool IsFinished => Track.Commands.Count <= CommandIndex;

	public bool IsRepeat => Track.Repeat;

	public static CutscenePlayerTrackData Create(CutscenePlayerGateData gate, int trackIndex)
	{
		return new CutscenePlayerTrackData
		{
			StartGate = gate,
			TrackIndex = trackIndex,
			CommandIndex = -1,
			IsPlaying = false
		};
	}

	public void MarkControlledUnits(CommandBase command, bool logOnFail = false)
	{
		List<AbstractUnitEntity> list = command.GetControlledUnits().ToTempList();
		if (list != null)
		{
			ControlledUnits = list.Select((AbstractUnitEntity u) => new EntityRef(u)).ToList();
			CutsceneControlledUnit.MarkUnits(list, StartGate.Player, command, logOnFail);
		}
	}

	public void ReleaseControlledUnits(CommandBase command)
	{
		IEnumerable<AbstractUnitEntity> enumerable = ((ControlledUnits != null) ? ControlledUnits.Select((EntityRef e) => e.Entity as AbstractUnitEntity).NotNull() : command?.GetControlledUnits());
		if (enumerable != null)
		{
			CutsceneControlledUnit.ReleaseUnits(enumerable, StartGate.Player);
		}
		ControlledUnits = null;
	}

	public void Tick(CutscenePlayerData player, [CanBeNull] out CutscenePlayerGateData signalReceiver, bool skipping)
	{
		signalReceiver = null;
		if (IsFinished)
		{
			return;
		}
		bool flag = !player.Cutscene.NonSkippable;
		if (IsPlaying)
		{
			PlayTime += Game.Instance.TimeController.DeltaTime;
			CommandBase commandBase = Track.Commands[CommandIndex];
			try
			{
				commandBase.SetTime(PlayTime, player);
				if ((!IsRepeat || (IsRepeat && flag)) && skipping && commandBase.TrySkip(player))
				{
					commandBase.Interrupt(player);
				}
				if (commandBase.TryPrepareForStop(player))
				{
					commandBase.Stop(player);
					IsPlaying = false;
					m_WaitForLoadingBeforeNextCommand = commandBase.WaitForLoadingBeforeNextCommand(player);
				}
			}
			catch (Exception e)
			{
				IsPlaying = false;
				player.HandleException(e, this, commandBase);
			}
			if (!IsPlaying)
			{
				ReleaseControlledUnits(commandBase);
			}
		}
		int commandIndex = CommandIndex;
		while (!IsPlaying && (!m_WaitForLoadingBeforeNextCommand || !LoadingProcess.Instance.IsLoadingInProcess))
		{
			StartNextCommand(skipping, flag);
			if (IsFinished)
			{
				if (!SignalSent)
				{
					SignalSent = true;
					signalReceiver = EndGate;
				}
				break;
			}
			if (CommandIndex == commandIndex || (commandIndex == -1 && CommandIndex == Track.Commands.Count - 1) || m_Terminated)
			{
				break;
			}
		}
	}

	public void Restart()
	{
		CommandIndex = -1;
		m_WaitForLoadingBeforeNextCommand = false;
		if (SignalSent && EndGate.Gate != null && EndGate.Gate.Op == Operation.And && !EndGate.Activated)
		{
			SignalSent = false;
		}
	}

	private void StartNextCommand(bool skipping, bool isCutsceneSkippable)
	{
		m_WaitForLoadingBeforeNextCommand = false;
		CommandIndex++;
		if (IsFinished)
		{
			if (!IsRepeat || m_Terminated || (skipping && isCutsceneSkippable))
			{
				return;
			}
			CommandIndex = 0;
		}
		CommandBase commandBase = Track.Commands[CommandIndex];
		if (!commandBase.EntryCondition.Check())
		{
			switch (commandBase.OnFail)
			{
			case CommandBase.EntryFailResult.RemoveTrack:
				StartGate.StartedTracks.Remove(this);
				m_Terminated = true;
				break;
			case CommandBase.EntryFailResult.FinishTrack:
				ForceStop();
				break;
			case CommandBase.EntryFailResult.SkipCommand:
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
		else
		{
			StartCommand(skipping);
		}
	}

	private bool StartCommand(bool skipping)
	{
		CommandBase command = Command;
		if (StartGate.Player.Paused)
		{
			MarkControlledUnits(command);
			IsPlaying = true;
			return false;
		}
		try
		{
			StartGate.Player.ClearCommandData(command);
			using (ProfileScope.New("Run Command"))
			{
				command.Run(StartGate.Player, skipping);
			}
			PlayTime = 0.0;
			IsPlaying = command.IsContinuous || !command.IsFinished(StartGate.Player);
			if (!IsPlaying)
			{
				command.Stop(StartGate.Player);
				m_WaitForLoadingBeforeNextCommand = command.WaitForLoadingBeforeNextCommand(StartGate.Player);
			}
		}
		catch (Exception e)
		{
			IsPlaying = false;
			StartGate.Player.HandleException(e, this, command);
		}
		if (IsPlaying && !skipping)
		{
			MarkControlledUnits(command);
		}
		return true;
	}

	public void ForceStop()
	{
		if (IsFinished)
		{
			return;
		}
		m_Terminated = true;
		CommandBase command = Command;
		try
		{
			if (command != null && !command.IsFinished(StartGate.Player))
			{
				command.Stop(StartGate.Player);
			}
		}
		catch (Exception e)
		{
			StartGate.Player.HandleException(e, this, command);
		}
		ReleaseControlledUnits(command);
		CommandIndex = Track.Commands.Count;
		IsPlaying = false;
		EndGate.Signal();
		if (StartGate != null && StartGate.StartedTracks.All((CutscenePlayerTrackData t) => t.IsFinished) && !StartGate.Activated)
		{
			StartGate.Activate();
		}
	}

	public void ForceGoToEndGate()
	{
		ForceStopStartedTracksBeforeGate(StartGate, EndGate);
	}

	private static void ForceStopStartedTracksBeforeGate(CutscenePlayerGateData gate, CutscenePlayerGateData endGate)
	{
		if (gate == endGate || gate?.StartedTracks == null)
		{
			return;
		}
		List<CutscenePlayerGateData> list = TempList.Get<CutscenePlayerGateData>();
		foreach (CutscenePlayerTrackData startedTrack in gate.StartedTracks)
		{
			if (!list.HasItem(startedTrack.EndGate))
			{
				list.Add(startedTrack.EndGate);
			}
			startedTrack.ForceStop();
		}
		foreach (CutscenePlayerGateData item in list)
		{
			ForceStopStartedTracksBeforeGate(item, endGate);
		}
	}

	public virtual Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		result.Append(ref PlayTime);
		result.Append(ref IsPlaying);
		Hash128 val = ClassHasher<CutscenePlayerGateData>.GetHash128(StartGate);
		result.Append(ref val);
		Hash128 val2 = ClassHasher<CutscenePlayerGateData>.GetHash128(EndGate);
		result.Append(ref val2);
		result.Append(ref TrackIndex);
		result.Append(ref CommandIndex);
		result.Append(ref SignalSent);
		List<EntityRef> controlledUnits = ControlledUnits;
		if (controlledUnits != null)
		{
			for (int i = 0; i < controlledUnits.Count; i++)
			{
				EntityRef obj = controlledUnits[i];
				Hash128 val3 = EntityRefHasher.GetHash128(ref obj);
				result.Append(ref val3);
			}
		}
		return result;
	}
}
