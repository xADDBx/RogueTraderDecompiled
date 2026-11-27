using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Attributes;
using Kingmaker.Blueprints.JsonSystem.Helpers;
using Kingmaker.Code.Enums.Helper;
using Kingmaker.Controllers.Combat;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Interfaces;
using Kingmaker.Mechanics.Entities;
using Kingmaker.Pathfinding;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Groups;
using Kingmaker.Utility;
using Kingmaker.Utility.Attributes;
using Kingmaker.Utility.DotNetExtensions;
using Kingmaker.Utility.Random;
using Kingmaker.View;
using Newtonsoft.Json;
using Owlcat.QA.Validation;
using Pathfinding;
using StateHasher.Core;
using UnityEngine;
using Warhammer.SpaceCombat;
using Warhammer.SpaceCombat.Blueprints;

namespace Kingmaker.AreaLogic.TimeSurvival;

[Serializable]
[AllowedOn(typeof(BlueprintArea))]
[TypeId("22e6394dca698394997be7c45bbda818")]
public class TimeSurvival : EntityFactComponentDelegate, IRoundStartHandler, ISubscriber, ITurnStartHandler, ISubscriber<IMechanicEntity>, IInterruptTurnEndHandler, ITurnEndHandler, IHashable
{
	public class SavableData : IEntityFactComponentSavableData, IHashable
	{
		[JsonProperty]
		public int RoundsSurvived = -1;

		[JsonProperty]
		public Vector3 PreviousPlayerPosition;

		[JsonProperty]
		public bool IsEnded;

		public override Hash128 GetHash128()
		{
			Hash128 result = default(Hash128);
			Hash128 val = base.GetHash128();
			result.Append(ref val);
			result.Append(ref RoundsSurvived);
			result.Append(ref PreviousPlayerPosition);
			result.Append(ref IsEnded);
			return result;
		}
	}

	[ValidateNotNull]
	[SerializeField]
	public List<SpawnData> spawnData;

	public bool UnlimitedTime;

	[HideIf("UnlimitedTime")]
	public int RoundsToSurvive = 5;

	public int RoundsPerSpawn = 2;

	public bool SpawnersShouldFollow = true;

	[SerializeField]
	private BlueprintBuffReference m_StartingBuff;

	public int m_BuffDuration = 1;

	private int m_FinalWaveRound;

	private bool m_FirstUnitTurnInterrupted;

	private List<BaseUnitEntity> m_UnitsSpawnedThisRound = new List<BaseUnitEntity>();

	private int m_LastUnitSpawnedIndex;

	private bool m_SpawningStage;

	private bool m_OutOfCombat;

	private int m_LastEmptyRoundsAdvanceGameRound = -1;

	public BlueprintBuff StartingBuff => m_StartingBuff?.Get();

	public int RoundsLeft { get; private set; }

	public int CurrentRound { get; private set; }

	private Vector3 PlayerPosition => Game.Instance.Player.PlayerShip.Position;

	public void HandleRoundStart(bool isTurnBased)
	{
		if (isTurnBased)
		{
			if (m_OutOfCombat)
			{
				m_OutOfCombat = false;
			}
			else
			{
				StartSurvivalRound();
			}
		}
	}

	public void HandleUnitEndTurn(bool isTurnBased)
	{
		if (isTurnBased && !CheckEnemiesAlive())
		{
			m_OutOfCombat = true;
			StartSurvivalRound();
		}
	}

	private bool CheckEnemiesAlive()
	{
		return !Game.Instance.State.AllUnits.Where((AbstractUnitEntity u) => u.IsPlayerEnemy && u.LifeState.IsConscious).Empty();
	}

	private void StartSurvivalRound()
	{
		m_FirstUnitTurnInterrupted = false;
		m_UnitsSpawnedThisRound.Clear();
		m_LastUnitSpawnedIndex = 0;
		m_SpawningStage = false;
		SavableData savableData = RequestSavableData<SavableData>();
		if (!savableData.IsEnded)
		{
			IncrementRound(savableData);
			if (RoundsLeft <= 0)
			{
				FinishCombat(savableData);
			}
			else
			{
				AdvanceThroughEmptyRounds(savableData);
			}
		}
	}

	private void AdvanceThroughEmptyRounds(SavableData data)
	{
		if (CheckEnemiesAlive())
		{
			return;
		}
		if (!UnlimitedTime)
		{
			int gameRound = Game.Instance.TurnController.GameRound;
			if (m_LastEmptyRoundsAdvanceGameRound != gameRound)
			{
				m_LastEmptyRoundsAdvanceGameRound = gameRound;
				WindThroughGapRounds(data);
			}
		}
		if (IsScheduleSpent())
		{
			FinishCombat(data);
		}
	}

	private void WindThroughGapRounds(SavableData data)
	{
		while (RoundsLeft > 0 && CurrentRound <= m_FinalWaveRound && !HasScheduledWave(CurrentRound))
		{
			IncrementRound(data);
		}
	}

	private bool IsScheduleSpent()
	{
		if (RoundsLeft > 0)
		{
			return CurrentRound > m_FinalWaveRound;
		}
		return true;
	}

	private static bool IsScheduledFor(SpawnData data, int round)
	{
		if (data.RoundFrom <= round)
		{
			return round <= data.RoundTo;
		}
		return false;
	}

	private bool HasScheduledWave(int round)
	{
		int num = round - 1;
		int num2 = Math.Max(1, RoundsPerSpawn);
		if (num != 0 && num % num2 == 0)
		{
			return spawnData.Any((SpawnData x) => IsScheduledFor(x, round));
		}
		return false;
	}

	private void IncrementRound(SavableData data)
	{
		data.RoundsSurvived++;
		RoundsLeft = (UnlimitedTime ? 999 : (RoundsToSurvive - data.RoundsSurvived));
		CurrentRound = data.RoundsSurvived + 1;
		PFLog.Default.Log($"TimeSurvival: {CurrentRound} - {data.RoundsSurvived} of {RoundsToSurvive}");
	}

	public void HandleUnitEndInterruptTurn()
	{
		if (ContextData<EventInvoker>.Current?.InvokerEntity is BaseUnitEntity)
		{
			InterruptTurnWithNewEnemy();
		}
	}

	public void HandleUnitStartTurn(bool isTurnBased)
	{
		if (m_FirstUnitTurnInterrupted)
		{
			return;
		}
		m_FirstUnitTurnInterrupted = true;
		SavableData savableData = null;
		int count = m_UnitsSpawnedThisRound.Count;
		try
		{
			savableData = RequestSavableData<SavableData>();
			if (savableData.IsEnded)
			{
				return;
			}
			AdvanceThroughEmptyRounds(savableData);
			if (savableData.IsEnded)
			{
				return;
			}
			if (HasScheduledWave(CurrentRound))
			{
				Vector3 spawnShift = (SpawnersShouldFollow ? ((PlayerPosition - savableData.PreviousPlayerPosition) * 0.75f) : Vector3.zero);
				if (SpawnUnits(spawnShift) > 0)
				{
					InterruptTurnWithNewEnemy();
				}
				else if (!UnlimitedTime && !CheckEnemiesAlive())
				{
					IncrementRound(savableData);
					WindThroughGapRounds(savableData);
					if (IsScheduleSpent())
					{
						FinishCombat(savableData);
						return;
					}
				}
			}
			if (SpawnersShouldFollow && savableData.RoundsSurvived > 0)
			{
				MoveSpawners(PlayerPosition, savableData.PreviousPlayerPosition);
			}
			savableData.PreviousPlayerPosition = PlayerPosition;
		}
		finally
		{
			if (!isTurnBased && !UnlimitedTime && (savableData == null || !savableData.IsEnded) && m_UnitsSpawnedThisRound.Count == count && !CheckEnemiesAlive())
			{
				m_FirstUnitTurnInterrupted = false;
			}
		}
	}

	public bool IsShouldDoNothing(BaseUnitEntity unit)
	{
		if (CurrentRound == 1)
		{
			return false;
		}
		if (!m_SpawningStage)
		{
			return false;
		}
		if (m_UnitsSpawnedThisRound.Contains(unit))
		{
			return true;
		}
		return false;
	}

	private void FinishCombat(SavableData data)
	{
		foreach (UnitGroup item in Game.Instance.UnitGroups.Where((UnitGroup x) => !x.IsPlayerParty))
		{
			foreach (UnitReference unit in item.Units)
			{
				Game.Instance.EntityDestroyer.Destroy(unit.ToBaseUnitEntity());
			}
		}
		data.IsEnded = true;
		data.RoundsSurvived = -1;
		HandlePlayerStarshipProgression();
		EventBus.RaiseEvent(delegate(IEndSpaceCombatHandler h)
		{
			h.HandleEndSpaceCombat();
		});
	}

	private static void HandlePlayerStarshipProgression()
	{
		StarshipEntity ship = Game.Instance.Player.PlayerShip;
		PartUnitProgression shipProgression = ship.Progression;
		BlueprintArea currentlyLoadedArea = Game.Instance.CurrentlyLoadedArea;
		BlueprintSpaceCombatArea spaceCombatArea = currentlyLoadedArea as BlueprintSpaceCombatArea;
		if (spaceCombatArea != null)
		{
			shipProgression.GainExperience(spaceCombatArea.AdditionalExperience);
			EventBus.RaiseEvent((IStarshipEntity)ship, (Action<IUISpaceCombatExperienceGainedPerAreaHandler>)delegate(IUISpaceCombatExperienceGainedPerAreaHandler o)
			{
				o.HandlerOnSpaceCombatExperienceGainedPerArea(spaceCombatArea.AdditionalExperience);
			}, isCheckRuntime: true);
			EventBus.RaiseEvent((IStarshipEntity)ship, (Action<IStarshipExpToNextLevelHandler>)delegate(IStarshipExpToNextLevelHandler h)
			{
				h.HandleStarshipExpToNextLevel(shipProgression.ExperienceLevel, ship.StarshipProgression.ExpToNextLevel, spaceCombatArea.AdditionalExperience);
			}, isCheckRuntime: true);
		}
	}

	private List<SpawnData> ActiveSpawnData(IEnumerable<SpawnData> data, int currentRound)
	{
		return data.Where((SpawnData x) => IsScheduledFor(x, currentRound)).ToList();
	}

	private int SpawnUnits(Vector3 spawnShift)
	{
		m_SpawningStage = true;
		List<SpawnData> list = ActiveSpawnData(spawnData, CurrentRound);
		int num = 0;
		foreach (SpawnData item in list)
		{
			List<BlueprintUnit> unitsList = item.UnitsList;
			if (item.SpawnersList == null || item.SpawnersList.SpawnersPool.Count <= 0 || unitsList == null || unitsList.Count <= 0)
			{
				continue;
			}
			HashSet<GraphNode> hashSet = new HashSet<GraphNode>();
			using (PathDisposable<ShipPath> pathDisposable = Game.Instance.Player.PlayerShip?.Navigation.FindReachableTiles_Blocking(true))
			{
				ShipPath path = pathDisposable.Path;
				hashSet.AddRange(path.Result.Keys);
			}
			NavGraph graph = hashSet.First().Graph;
			List<EntityViewBase> list2 = new List<EntityViewBase>();
			foreach (EntityReference item2 in item.SpawnersList.SpawnersPool)
			{
				IEntityViewBase entityViewBase = item2.FindView();
				if (entityViewBase != null)
				{
					list2.Add((EntityViewBase)entityViewBase);
				}
			}
			int num2 = 0;
			int count = list2.Count;
			for (int i = 0; i < count; i++)
			{
				if (num2 >= item.SpawnAttempts)
				{
					break;
				}
				int index = PFStatefulRandom.SpaceCombat.Range(0, list2.Count);
				int index2 = PFStatefulRandom.SpaceCombat.Range(0, unitsList.Count);
				BlueprintUnit blueprintUnit = unitsList[index2];
				Transform viewTransform = list2[index].ViewTransform;
				Vector3 position = viewTransform.position + spawnShift;
				GraphNode node = graph.GetNearest(position).node;
				list2.RemoveAt(index);
				if (CanStandHere(node, SizePathfindingHelper.GetRectForSize(blueprintUnit.Size)))
				{
					BaseUnitEntity baseUnitEntity = Game.Instance.EntitySpawner.SpawnUnit(blueprintUnit, viewTransform.position + spawnShift, viewTransform.rotation, Game.Instance.State.LoadedAreaState.MainState);
					num2++;
					num++;
					m_UnitsSpawnedThisRound.Add(baseUnitEntity);
					if (StartingBuff != null)
					{
						BuffDuration duration = ((m_BuffDuration == 1) ? new BuffDuration(null, BuffEndCondition.TurnEndOrCombatEnd) : new BuffDuration(new Rounds(m_BuffDuration), BuffEndCondition.CombatEnd));
						baseUnitEntity.Buffs.Add(StartingBuff, duration);
					}
				}
			}
		}
		return num;
	}

	private bool CanStandHere(GraphNode centerNode, IntRect sizeRect)
	{
		NodeList nodes = GridAreaHelper.GetNodes(centerNode, sizeRect);
		bool result = true;
		foreach (CustomGridNodeBase item in nodes)
		{
			if (item == null || !item.Walkable || WarhammerBlockManager.Instance.NodeContainsAny(item) || !UnitHelper.IsNodeConnected(item, in nodes))
			{
				result = false;
				break;
			}
		}
		return result;
	}

	private void MoveSpawners(Vector3 playerPosition, Vector3 prevPlayerPosition)
	{
		Vector3 vector = playerPosition - prevPlayerPosition;
		foreach (EntityReference item in spawnData.SelectMany((SpawnData x) => x.SpawnersList.SpawnersPool).ToList())
		{
			IEntityViewBase entityViewBase = item.FindView();
			if (entityViewBase != null)
			{
				entityViewBase.ViewTransform.position += vector;
			}
		}
	}

	private void InterruptTurnWithNewEnemy()
	{
		if (m_LastUnitSpawnedIndex >= m_UnitsSpawnedThisRound.Count)
		{
			m_SpawningStage = false;
			return;
		}
		BaseUnitEntity baseUnitEntity = m_UnitsSpawnedThisRound[m_LastUnitSpawnedIndex];
		m_LastUnitSpawnedIndex++;
		PartUnitCombatState combatStateOptional = baseUnitEntity.GetCombatStateOptional();
		if (combatStateOptional == null)
		{
			PFLog.Default.Error("Time Survival: can't interrupt turn, no Combat Part");
			return;
		}
		if (!combatStateOptional.IsInCombat)
		{
			combatStateOptional.JoinCombat();
		}
		Game.Instance.TurnController.InterruptCurrentTurn(baseUnitEntity, null, new InterruptionData
		{
			AsExtraTurn = true
		});
		EventBus.RaiseEvent((IBaseUnitEntity)baseUnitEntity, (Action<ITimeSurvivalSpawnHandler>)delegate(ITimeSurvivalSpawnHandler h)
		{
			h.HandleStarshipSpawnStarted();
		}, isCheckRuntime: true);
	}

	protected override void OnActivateOrPostLoad()
	{
		SavableData savableData = RequestSavableData<SavableData>();
		RoundsLeft = RoundsToSurvive - savableData.RoundsSurvived;
		CurrentRound = savableData.RoundsSurvived + 1;
		m_FirstUnitTurnInterrupted = false;
		m_OutOfCombat = false;
		m_LastEmptyRoundsAdvanceGameRound = -1;
		m_SpawningStage = false;
		m_UnitsSpawnedThisRound.Clear();
		m_LastUnitSpawnedIndex = 0;
		m_FinalWaveRound = -1;
		foreach (SpawnData spawnDatum in spawnData)
		{
			m_FinalWaveRound = Mathf.Max(m_FinalWaveRound, spawnDatum.RoundTo);
		}
	}

	public override Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		Hash128 val = base.GetHash128();
		result.Append(ref val);
		return result;
	}
}
