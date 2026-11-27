using System;
using System.Collections.Generic;
using System.Linq;
using Code.Visual.Animation;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Controllers.Units;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Formations;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Enums;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.QA.Validation;
using Owlcat.Runtime.Core.Logging;
using Owlcat.Runtime.Core.Utility;
using Pathfinding;
using UnityEngine;

namespace Kingmaker.AreaLogic.Cutscenes.Commands;

[Serializable]
[TypeId("c13acfdc96afb6641b748bc39e972c97")]
public class CommandMoveParty : CommandBase
{
	private class Data
	{
		public List<UnitData> AffectedUnits = new List<UnitData>();
	}

	public class UnitData
	{
		public EntityRef<BaseUnitEntity> Unit;

		public Path Path;

		public UnitCommandHandle Command;

		public Vector3 TargetPosition;

		public float? TargetOrientation;

		public bool Interrupt;

		public readonly Dictionary<AbstractUnitEntity, UnitCommandHandle> FollowerCommands = new Dictionary<AbstractUnitEntity, UnitCommandHandle>();
	}

	private static readonly LogChannel Logger = PFLog.Cutscene;

	[SerializeField]
	private Player.CharactersList m_UnitsList;

	[SerializeReference]
	public AbstractUnitEvaluator[] ExceptThese;

	[HideIf("True")]
	public EntityReference[] Targets;

	[ValidateNotEmpty]
	[ValidateNoNullEntries]
	[MultiEntityReferenceDrop]
	public CommandTranslocateParty.Target[] TargetsV2;

	public WalkSpeedType Animation = WalkSpeedType.Walk;

	public bool OverrideSpeed;

	[ShowIf("OverrideSpeed")]
	public float Speed = 5f;

	public bool DisableAvoidance = true;

	public bool MoveWithFormation;

	[ShowIf("MoveWithFormation")]
	public float FormationSpaceFactor = 1f;

	[SerializeField]
	[Tooltip("Timeout in case something breaks, forces this command to stop after this many seconds")]
	private float m_Timeout = 20f;

	private const float FOLLOWER_POSITION_TOLERANCE = 0.5f;

	private bool True => true;

	public override void OnEnable()
	{
		base.OnEnable();
		if (TargetsV2.Empty() && !Targets.Empty())
		{
			TargetsV2 = Targets?.Select((EntityReference x) => new CommandTranslocateParty.Target
			{
				Entity = x
			}).ToArray();
			Targets = null;
		}
	}

	private IEnumerable<BaseUnitEntity> GetDirectlyMovedUnits()
	{
		AbstractUnitEntity value;
		return from x in Game.Instance.Player.GetCharactersList(m_UnitsList)
			where !x.HasMechanicFeature(MechanicsFeatureType.Hidden) && x.IsInGame
			where !ElementExtendAsObject.Valid(ExceptThese).Any((AbstractUnitEvaluator y) => y != null && y.TryGetValue(out value) && x == value)
			select x;
	}

	public override IEnumerable<AbstractUnitEntity> GetControlledUnits()
	{
		List<BaseUnitEntity> list = GetDirectlyMovedUnits().ToTempList();
		HashSet<AbstractUnitEntity> hashSet = ((IEnumerable<AbstractUnitEntity>)list).ToTempHashSet();
		foreach (BaseUnitEntity item in list)
		{
			UnitPartFollowedByUnits optional = item.GetOptional<UnitPartFollowedByUnits>();
			if (optional != null)
			{
				hashSet.AddRange(optional.Followers);
				hashSet.AddRange(optional.IndependentFollowers);
			}
		}
		return hashSet;
	}

	protected override void OnRun(CutscenePlayerData player, bool skipping)
	{
		Data commandData = player.GetCommandData<Data>(this);
		WarhammerNodeLinkTraverser.AllowLadderTraversalForCurrentMovement = (player?.Cutscene?.AllowLadderTraversal).GetValueOrDefault();
		int num = 0;
		HashSet<BaseUnitEntity> directlyMovedUnits = GetDirectlyMovedUnits().ToTempHashSet();
		if (MoveWithFormation)
		{
			Vector3[] formationPositions = GetFormationPositions();
			{
				foreach (BaseUnitEntity item in directlyMovedUnits)
				{
					Vector3 targetPosition2 = formationPositions[num++ % formationPositions.Length];
					Move(item, targetPosition2, null);
				}
				return;
			}
		}
		CommandTranslocateParty.Distribute(directlyMovedUnits, TargetsV2, delegate(BaseUnitEntity character, EntityReference targetRef, int characterIndex)
		{
			IEntityViewBase entityViewBase = targetRef.FindView();
			if (entityViewBase == null)
			{
				Logger.Error($"{this}: Can't find locator {targetRef} for teleport unit");
			}
			else
			{
				Move(character, entityViewBase.ViewTransform.position, entityViewBase.ViewTransform.rotation.eulerAngles.y);
			}
		});
		void Move(BaseUnitEntity character, Vector3 targetPosition, float? targetOrientation)
		{
			UnitData affectedUnit = new UnitData
			{
				Unit = character,
				TargetPosition = targetPosition,
				Interrupt = skipping
			};
			if (targetOrientation.HasValue)
			{
				affectedUnit.TargetOrientation = targetOrientation.Value;
			}
			commandData.AffectedUnits.Add(affectedUnit);
			if (!skipping)
			{
				affectedUnit.Path = RealTimePathfindingService.Instance.FindPathRT_Delayed(character.MovementAgent, affectedUnit.TargetPosition, 0.3f, 1, delegate(ForcedPath path)
				{
					affectedUnit.Path = null;
					if (path.error)
					{
						PFLog.Pathfinding.Error("An error path was returned. Ignoring");
					}
					else if (!affectedUnit.Interrupt)
					{
						UnitMoveToParams cmdParams = new UnitMoveToParams(path, affectedUnit.TargetPosition)
						{
							OverrideSpeed = (OverrideSpeed ? new float?(Speed) : null),
							MovementType = Animation,
							Orientation = targetOrientation
						};
						BaseUnitEntity baseUnitEntity = affectedUnit.Unit;
						if (baseUnitEntity == null)
						{
							CutscenePlayerData.Logger.Error("Lost unit {0} while executing {1}", affectedUnit.Unit, this);
						}
						else
						{
							UnitCommandHandle command = baseUnitEntity.Commands.Run(cmdParams);
							affectedUnit.Command = command;
							if (DisableAvoidance)
							{
								baseUnitEntity.View.MovementAgent.AvoidanceDisabled = true;
							}
						}
					}
				});
				MoveFollowers(character, affectedUnit, directlyMovedUnits);
			}
		}
	}

	private void MoveFollowers(BaseUnitEntity unit, UnitData unitData, HashSet<BaseUnitEntity> directlyMovedUnits)
	{
		UnitPartFollowedByUnits optional = unit.GetOptional<UnitPartFollowedByUnits>();
		if (optional == null)
		{
			return;
		}
		foreach (KeyValuePair<AbstractUnitEntity, FollowerAction> item in Game.Instance.FollowersFormationController.CalculateFollowerActions(optional, unitData.TargetPosition, unitData.TargetOrientation, alwaysTeleport: false, isCutsceneCommand: true))
		{
			var (follower, action) = (KeyValuePair<AbstractUnitEntity, FollowerAction>)(ref item);
			if (!directlyMovedUnits.Contains(follower))
			{
				UnitFollowUnitController.RunAction(follower, action, alwaysRun: true, delegate(UnitCommandHandle handle)
				{
					unitData.FollowerCommands.Add(follower, handle);
				});
			}
		}
	}

	private Vector3[] GetFormationPositions()
	{
		List<BaseUnitEntity> list = Game.Instance.Player.PartyAndPets.Where((BaseUnitEntity c) => c.IsDirectlyControllable).ToList();
		IPartyFormation currentFormation = Game.Instance.Player.FormationManager.CurrentFormation;
		Span<Vector3> resultPositions = stackalloc Vector3[list.Count];
		Vector3 position = (Targets[0].FindData() ?? throw new Exception("No data for target at " + name)).Position;
		PartyFormationHelper.FillFormationPositions(position, FormationAnchor.Front, ClickGroundHandler.GetDirection(position, list), list, list, currentFormation, resultPositions);
		return resultPositions.ToArray();
	}

	public override bool IsFinished(CutscenePlayerData player)
	{
		foreach (UnitData affectedUnit in player.GetCommandData<Data>(this).AffectedUnits)
		{
			if (affectedUnit.Path != null)
			{
				return false;
			}
			UnitCommandHandle value = affectedUnit.Command;
			if (value != null && !value.IsFinished)
			{
				return false;
			}
			foreach (KeyValuePair<AbstractUnitEntity, UnitCommandHandle> followerCommand in affectedUnit.FollowerCommands)
			{
				followerCommand.Deconstruct(out var _, out value);
				if (!value.IsFinished)
				{
					return false;
				}
			}
		}
		return true;
	}

	protected override void OnSetTime(double time, CutscenePlayerData player)
	{
		Data commandData = player.GetCommandData<Data>(this);
		if (time > (double)m_Timeout)
		{
			InterruptImpl(commandData);
		}
	}

	public override void Interrupt(CutscenePlayerData player)
	{
		base.Interrupt(player);
		Data commandData = player.GetCommandData<Data>(this);
		InterruptImpl(commandData);
	}

	private void InterruptImpl(Data commandData)
	{
		foreach (UnitData affectedUnit in commandData.AffectedUnits)
		{
			affectedUnit.Interrupt = true;
			affectedUnit.Path = null;
			UnitCommandHandle command = affectedUnit.Command;
			if (command != null && !command.IsFinished)
			{
				command.Interrupt();
			}
			foreach (KeyValuePair<AbstractUnitEntity, UnitCommandHandle> followerCommand in affectedUnit.FollowerCommands)
			{
				followerCommand.Deconstruct(out var _, out var value);
				value.Interrupt();
			}
		}
	}

	protected override void OnStop(CutscenePlayerData player)
	{
		WarhammerNodeLinkTraverser.AllowLadderTraversalForCurrentMovement = false;
		Data commandData = player.GetCommandData<Data>(this);
		TeleportEveryoneFailedToArrive(commandData);
		if (DisableAvoidance)
		{
			foreach (UnitData affectedUnit in commandData.AffectedUnits)
			{
				BaseUnitEntity baseUnitEntity = affectedUnit.Unit;
				if (baseUnitEntity == null)
				{
					CutscenePlayerData.Logger.Error("Lost unit {0} while executing {1}", affectedUnit.Unit, this);
				}
				else
				{
					baseUnitEntity.View.MovementAgent.AvoidanceDisabled = false;
				}
			}
		}
		foreach (UnitData affectedUnit2 in commandData.AffectedUnits)
		{
			BaseUnitEntity baseUnitEntity2 = affectedUnit2.Unit;
			if (affectedUnit2.TargetOrientation.HasValue)
			{
				baseUnitEntity2.SetOrientation(affectedUnit2.TargetOrientation.Value);
			}
		}
	}

	public override string GetCaption()
	{
		return $"Move party ({m_UnitsList})";
	}

	private void TeleportEveryoneFailedToArrive(Data commandData)
	{
		foreach (UnitData affectedUnit in commandData.AffectedUnits)
		{
			BaseUnitEntity baseUnitEntity = affectedUnit.Unit;
			if (baseUnitEntity == null)
			{
				CutscenePlayerData.Logger.Error("Lost unit {0} while executing {1}", affectedUnit.Unit, this);
				continue;
			}
			TeleportFollowersFailedToArrive(affectedUnit);
			UnitCommandHandle command = affectedUnit.Command;
			if (command == null || command.Result != AbstractUnitCommand.ResultType.Success)
			{
				baseUnitEntity.Translocate(affectedUnit.TargetPosition, null);
			}
		}
	}

	private void TeleportFollowersFailedToArrive(UnitData unitData)
	{
		UnitPartFollowedByUnits optional = unitData.Unit.Entity.ToBaseUnitEntity().GetOptional<UnitPartFollowedByUnits>();
		if (optional == null)
		{
			return;
		}
		foreach (var (abstractUnitEntity2, followerAction2) in Game.Instance.FollowersFormationController.CalculateFollowerActions(optional, unitData.TargetPosition, unitData.TargetOrientation, alwaysTeleport: true, isCutsceneCommand: true))
		{
			if ((!unitData.FollowerCommands.TryGetValue(abstractUnitEntity2, out var value) || (value.Result != AbstractUnitCommand.ResultType.Success && (value.Result != AbstractUnitCommand.ResultType.Interrupt || unitData.Interrupt))) && (abstractUnitEntity2.Position - followerAction2.Position).magnitude > 0.5f)
			{
				abstractUnitEntity2.Translocate(followerAction2.Position, followerAction2.Orientation);
			}
		}
	}
}
