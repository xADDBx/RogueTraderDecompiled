using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Core.Cheats;
using Kingmaker;
using Kingmaker.Achievements;
using Kingmaker.AI;
using Kingmaker.AreaLogic.Cutscenes;
using Kingmaker.AreaLogic.Etudes;
using Kingmaker.BarkBanters;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Quests;
using Kingmaker.Cargo;
using Kingmaker.Cheats;
using Kingmaker.Code.UI.MVVM.View.BugReport;
using Kingmaker.Code.UI.MVVM.VM.Common;
using Kingmaker.Code.UI.MVVM.VM.FirstLaunchSettings;
using Kingmaker.Console.NintendoSwitch2;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Dialog;
using Kingmaker.Controllers.MapObjects;
using Kingmaker.Controllers.MovePrediction;
using Kingmaker.Controllers.Net;
using Kingmaker.Controllers.StarSystem;
using Kingmaker.Controllers.TurnBased;
using Kingmaker.Controllers.Units;
using Kingmaker.Designers.EventConditionActionSystem.Evaluators.BarkBanters;
using Kingmaker.Designers.WarhammerSurfaceCombatPrototype.PsychicPowers;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.DLC;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Enums;
using Kingmaker.Formations;
using Kingmaker.Globalmap.Blueprints.Colonization;
using Kingmaker.Globalmap.Blueprints.SystemMap;
using Kingmaker.Localization.Enums;
using Kingmaker.Networking;
using Kingmaker.QA;
using Kingmaker.QA.Analytics;
using Kingmaker.QA.Arbiter.GameCore;
using Kingmaker.QA.Arbiter.GameCore.StaticPerformanceChecker;
using Kingmaker.Replay;
using Kingmaker.Settings;
using Kingmaker.Settings.Graphics;
using Kingmaker.SpaceCombat.StarshipLogic.Parts;
using Kingmaker.Tutorial;
using Kingmaker.Twitch;
using Kingmaker.UI.InputSystems;
using Kingmaker.UI.MVVM.VM.NetLobby;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Groups;
using Kingmaker.UnitLogic.Levelup.Obsolete.Blueprints.Prerequisites;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Kingmaker.Visual.Particles.ForcedCulling;
using Kingmaker.Visual.Sound;
using Owlcat.Runtime.Visual.Effects.WeatherSystem;
using UnityEngine;

namespace CheatsCodeGen;

public static class AllCheats
{
	public static readonly List<CheatMethodInfoInternal> Methods = new List<CheatMethodInfoInternal>
	{
		new CheatMethodInfoInternal(new Action<string>(AchievementsManager.ListAchievements), "void ListAchievements(string param = \\\"\\\")", "list_achievements", "Logs all achievements and their unlock state.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "param",
				Type = "System.String",
				HasDefaultValue = true,
				DefaultValue = ""
			}
		}, "void", "Achievements"),
		new CheatMethodInfoInternal(new Action<string>(AchievementsManager.AddAchievement), "void AddAchievement(string param = \\\"\\\")", "add_achievement", "Unlocks the achievement whose data name matches the argument.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "param",
				Type = "System.String",
				HasDefaultValue = true,
				DefaultValue = ""
			}
		}, "void", "Achievements"),
		new CheatMethodInfoInternal(new Action(CutsceneCheats.SkipCutscene), "void SkipCutscene()", "skip_cutscene", "Skips the currently playing cutscene.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Cutscenes"),
		new CheatMethodInfoInternal(new Action(CutsceneCheats.SkipBark), "void SkipBark()", "skip_bark", "Skips the current bark banter.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Cutscenes"),
		new CheatMethodInfoInternal(new Action(EtudeBracketForbidColonization.ChangeForbidColonization), "void ChangeForbidColonization()", "change_colonization_access", "Toggles whether colonization is forbidden.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Colonization"),
		new CheatMethodInfoInternal(new Action(EtudeBracketForbidOpenShipInventory.ChangeStarshipAccess), "void ChangeStarshipAccess()", "change_ship_access", "Toggles whether the player can access the starship inventory.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "System"),
		new CheatMethodInfoInternal(new Action<string>(CargoHelper.AddCargo), "void AddCargo(string blueprintName)", "add_cargo", "Creates a cargo of the given blueprint in the player's cargo hold.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Cargo"),
		new CheatMethodInfoInternal(new Action<string>(CargoHelper.RemoveCargo), "void RemoveCargo(string blueprintName)", "remove_cargo", "Removes a cargo of the given blueprint from the player's cargo hold.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Cargo"),
		new CheatMethodInfoInternal(new Action<string>(CargoHelper.LootToCargo), "void LootToCargo(string blueprintName)", "move_open_loot_to_cargo", "Moves all items in the currently open loot window into cargo (blueprintName arg unused).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Cargo"),
		new CheatMethodInfoInternal(new Action<string, FactionType>(CargoHelper.SellCargo), "void SellCargo(string blueprintName, FactionType faction)", "sell_cargo", "Sells one full cargo of the given blueprint to the given faction.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "faction",
				Type = "Kingmaker.Enums.FactionType",
				HasDefaultValue = false
			}
		}, "void", "Cargo"),
		new CheatMethodInfoInternal(new Action(CargoHelper.AddRandomCargoToSell), "void AddRandomCargoToSell()", "add_random_cargo_to_sell", "Adds a random sellable cargo to the current vendor's sell list.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Cargo"),
		new CheatMethodInfoInternal(new Action(CargoHelper.RemoveRandomCargoFromSell), "void RemoveRandomCargoFromSell()", "remove_random_cargo_from_sell", "Removes a random cargo from the current vendor's sell list.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Cargo"),
		new CheatMethodInfoInternal(new Action(CargoHelper.DealSellCargoes), "void DealSellCargoes()", "deal_sell_cargoes", "Finalizes the pending cargo sale deal with the current vendor.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Cargo"),
		new CheatMethodInfoInternal(new Action(CargoHelper.CancelSellCargoesDeal), "void CancelSellCargoesDeal()", "cancel_sell_cargoes", "Cancels the pending cargo sale deal.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Cargo"),
		new CheatMethodInfoInternal(new Action<int, string>(CargoHelper.FillRandomCargo), "void FillRandomCargo(int targetVolume = 100, string blueprintName = null)", "fill_random_cargo", "Fills one random unfilled cargo up to the target volume percent (default 100).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "targetVolume",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 100
			},
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Cargo"),
		new CheatMethodInfoInternal(new Action<int, string>(CargoHelper.FillAllCargoes), "void FillAllCargoes(int targetVolume = 100, string blueprintName = null)", "fill_all_cargoes", "Fills all unfilled cargoes up to the target volume percent (default 100).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "targetVolume",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 100
			},
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Cargo"),
		new CheatMethodInfoInternal(new Action(CargoHelper.AddRandomCargo), "void AddRandomCargo()", "add_random_cargo", "Adds a random cargo blueprint to the player's cargo hold.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Cargo"),
		new CheatMethodInfoInternal(new Func<string, bool, Task>(CheatsHelper.Exec), "Task Exec(string path, bool silent = false)", "exec", "Runs cheat commands line-by-line from a config file under the Config folder (silent skips a missing file).", "", ExecutionPolicy.All, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "path",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "silent",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "Task", "Debug"),
		new CheatMethodInfoInternal(new Action<string>(CheatsBots.ConsoleClockworkStart), "void ConsoleClockworkStart(string scenario)", "clockwork_start", "Starts the named Clockwork autotest scenario (in the editor edit mode, boots the Start scene into play mode first).", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "scenario",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Clockwork"),
		new CheatMethodInfoInternal(new Action(CheatsBots.ConsoleClockworkStop), "void ConsoleClockworkStop()", "clockwork_stop", "Stops the running Clockwork scenario.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Clockwork"),
		new CheatMethodInfoInternal(new Func<string>(CheatsBots.ConsoleClockworkScenarioList), "string ConsoleClockworkScenarioList()", "clockwork_list_scenarios", "Lists all available Clockwork scenarios (and copies them to the clipboard in the editor).", "", ExecutionPolicy.All, new CheatParameter[0], "string", "Clockwork"),
		new CheatMethodInfoInternal(new Func<string>(CheatsBots.ConsoleClockworkStatus), "string ConsoleClockworkStatus()", "clockwork_status", "Logs the current Clockwork status (running/starting/stopped/disabled).", "", ExecutionPolicy.All, new CheatParameter[0], "string", "Clockwork"),
		new CheatMethodInfoInternal(new Action<BlueprintPlanet>(CheatsColonization.ColonizePlanet), "void ColonizePlanet(BlueprintPlanet blueprintPlanet)", "colonize", "Colonizes the given planet (marks it scanned first).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "blueprintPlanet",
				Type = "Kingmaker.Globalmap.Blueprints.SystemMap.BlueprintPlanet",
				HasDefaultValue = false
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action(CheatsColonization.EnableColonization), "void EnableColonization()", "enable_colonization", "Lifts all colonization restrictions (allows colonizing).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Colonization"),
		new CheatMethodInfoInternal(new Action(CheatsColonization.FinishAllCurrentProjects), "void FinishAllCurrentProjects()", "finish_projects", "Instantly finishes all in-progress colony projects.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<BlueprintResource, int>(CheatsColonization.AddResourceToColoniesCheat), "void AddResourceToColoniesCheat(BlueprintResource resource, int resourceCount = 1)", "add_colony_resource", "Adds the given colony resource to the pool (a negative count spends it instead).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "resource",
				Type = "Kingmaker.Globalmap.Blueprints.Colonization.BlueprintResource",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "resourceCount",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 1
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<BlueprintColony, BlueprintColonyProject>(CheatsColonization.StartProject), "void StartProject(BlueprintColony colonyBlueprint, BlueprintColonyProject project)", "start_project", "Starts the given project in the colony with the given blueprint.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "colonyBlueprint",
				Type = "Kingmaker.Globalmap.Blueprints.Colonization.BlueprintColony",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "project",
				Type = "Kingmaker.Globalmap.Blueprints.Colonization.BlueprintColonyProject",
				HasDefaultValue = false
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<BlueprintResource>(CheatsColonization.UseMiner), "void UseMiner(BlueprintResource resource)", "use_miner", "Places a resource miner for the given resource on the currently landed-on star-system object.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "resource",
				Type = "Kingmaker.Globalmap.Blueprints.Colonization.BlueprintResource",
				HasDefaultValue = false
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<BlueprintResource>(CheatsColonization.RemoveMiner), "void RemoveMiner(BlueprintResource resource)", "remove_miner", "Removes the resource miner for the given resource from the currently landed-on star-system object.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "resource",
				Type = "Kingmaker.Globalmap.Blueprints.Colonization.BlueprintResource",
				HasDefaultValue = false
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<int>(CheatsColonization.AddPF), "void AddPF(int value)", "add_pf", "Adds the given amount to Profit Factor.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<int>(CheatsColonization.AddCombativity), "void AddCombativity(int value)", "add_combativity", "Adds the given amount to Combativity.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<BlueprintColony, string, int>(CheatsColonization.AddColonyStat), "void AddColonyStat(BlueprintColony colonyBlueprint, string stat, int value)", "add_colony_stat", "Adds a modifier to a colony stat (contentment|efficiency|security) by the given value.", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "colonyBlueprint",
				Type = "Kingmaker.Globalmap.Blueprints.Colonization.BlueprintColony",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "stat",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<BlueprintColonyEvent, BlueprintPlanet, bool>(CheatsColonization.CheatAddEventToColony), "void CheatAddEventToColony(BlueprintColonyEvent colonyEvent, BlueprintPlanet planet, bool ignoreColonyEventRequirements = false)", "add_event_to_colony", "Adds the given colony event to a planet's colony (optionally ignoring event requirements).", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "colonyEvent",
				Type = "Kingmaker.Globalmap.Blueprints.Colonization.BlueprintColonyEvent",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "planet",
				Type = "Kingmaker.Globalmap.Blueprints.SystemMap.BlueprintPlanet",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "ignoreColonyEventRequirements",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<BlueprintColonyEvent, bool, bool, bool, bool>(CheatsColonization.CheatRemoveEventFromColony), "void CheatRemoveEventFromColony(BlueprintColonyEvent colonyEvent, bool replaceWithOtherEvent = false, bool addToExclusivePlanet = false, bool ignoreColonyEventRequirements = false, bool removeFromAllowedPlanet = false)", "remove_event_from_colony", "Removes the given colony event from colonies (with replace / exclusive-planet / allowed-planet options).", "", ExecutionPolicy.PlayMode, new CheatParameter[5]
		{
			new CheatParameter
			{
				Name = "colonyEvent",
				Type = "Kingmaker.Globalmap.Blueprints.Colonization.BlueprintColonyEvent",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "replaceWithOtherEvent",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			},
			new CheatParameter
			{
				Name = "addToExclusivePlanet",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			},
			new CheatParameter
			{
				Name = "ignoreColonyEventRequirements",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			},
			new CheatParameter
			{
				Name = "removeFromAllowedPlanet",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Colonization"),
		new CheatMethodInfoInternal(new Action(CheatsColonization.CheatLogColoniesEvents), "void CheatLogColoniesEvents()", "log_colonies_events", "Logs each colony's planet and its colony events.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Colonization"),
		new CheatMethodInfoInternal(new Action<BaseUnitEntity>(CheatsCombat.Info), "void Info(BaseUnitEntity target = null)", "info", "Logs the blueprint asset path of the picked unit (empty = unit under the cursor).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsCombat.KillAll), "void KillAll()", "kill_all", "Kills all enemies currently in combat.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Combat"),
		new CheatMethodInfoInternal(new Action(CheatsCombat.KillAllBossRemoveBuff), "void KillAllBossRemoveBuff()", "kill_all_boss_removebuff", "Kills all in-combat enemies after stripping their buffs (immortality left intact).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Combat"),
		new CheatMethodInfoInternal(new Action(CheatsCombat.KillAllBossRemoveImmortal), "void KillAllBossRemoveImmortal()", "kill_all_boss_removeimmortal", "Kills all in-combat enemies, stripping buffs and disabling immortality first.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Combat"),
		new CheatMethodInfoInternal(new Action<BaseUnitEntity>(CheatsCombat.Kill), "void Kill(BaseUnitEntity unit)", "kill", "Kills the picked unit: strips non-death buffs, disables immortality, then applies lethal damage.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "unit",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = false
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<MechanicEntity, bool>(CheatsCombat.Damage), "void Damage(MechanicEntity entity, bool tryToKill = false)", "damage", "Deals test damage to the picked entity; set tryToKill to deal lethal (full-HP) damage.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "entity",
				Type = "Kingmaker.EntitySystem.Entities.MechanicEntity",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "tryToKill",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<MechanicEntity>(CheatsCombat.Heal), "void Heal(MechanicEntity entity)", "heal", "Heals the picked entity by 10 points.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "entity",
				Type = "Kingmaker.EntitySystem.Entities.MechanicEntity",
				HasDefaultValue = false
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<BaseUnitEntity>(CheatsCombat.ListBuffs), "void ListBuffs(BaseUnitEntity targetUnit)", "list_buffs", "Logs the buffs (with rounds left) on the picked unit, or on the current selection when none is picked.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "targetUnit",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = false
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<BaseUnitEntity>(CheatsCombat.DetachAllBuffs), "void DetachAllBuffs(BaseUnitEntity unit)", "detach_all_buffs", "Removes every buff from the picked unit.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "unit",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = false
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action(CheatsCombat.RestAll), "void RestAll()", "rest_all", "Rests all party characters and starships and restores item charges.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Combat"),
		new CheatMethodInfoInternal(new Action(CheatsCombat.SetMP100), "void SetMP100()", "setmp100", "Refills the in-UI selected unit's action points (combat only).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Combat"),
		new CheatMethodInfoInternal(new Action<BlueprintBuff, BaseUnitEntity>(CheatsCombat.AttachBuff), "void AttachBuff(BlueprintBuff buff, BaseUnitEntity target = null)", "attach_buff", "Adds a buff to the picked unit (empty = unit under the cursor).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "buff",
				Type = "Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<BlueprintUnitFact, BaseUnitEntity>(CheatsCombat.DetachFact), "void DetachFact(BlueprintUnitFact fact, BaseUnitEntity target = null)", "detach_fact", "Removes a fact (feature/buff/ability) from the picked unit (empty = unit under the cursor).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "fact",
				Type = "Kingmaker.Blueprints.Facts.BlueprintUnitFact",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<BlueprintUnitFact, BaseUnitEntity>(CheatsCombat.AttachFact), "void AttachFact(BlueprintUnitFact fact, BaseUnitEntity target = null)", "attach_fact", "Adds a fact (feature/buff/ability) to the picked unit (empty = unit under the cursor).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "fact",
				Type = "Kingmaker.Blueprints.Facts.BlueprintUnitFact",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Func<BlueprintUnit, BlueprintFaction, Vector3, BaseUnitEntity>(CheatsCombat.SpawnEnemyUnderCursor), "BaseUnitEntity SpawnEnemyUnderCursor(BlueprintUnit bp = null, BlueprintFaction factionBp = null, Vector3 position = default(Vector3))", "summon", "Spawns a unit (default: the cheat Enemy) at the given position or the cursor, optionally assigning a faction.", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "bp",
				Type = "Kingmaker.Blueprints.BlueprintUnit",
				HasDefaultValue = true
			},
			new CheatParameter
			{
				Name = "factionBp",
				Type = "Kingmaker.Blueprints.BlueprintFaction",
				HasDefaultValue = true
			},
			new CheatParameter
			{
				Name = "position",
				Type = "UnityEngine.Vector3",
				HasDefaultValue = true
			}
		}, "BaseUnitEntity", "Spawn"),
		new CheatMethodInfoInternal(new Action<BlueprintUnit, BlueprintFaction, Vector3>(CheatsCombat.SpawnOptimizedEnemyUnderCursor), "void SpawnOptimizedEnemyUnderCursor(BlueprintUnit bp = null, BlueprintFaction factionBp = null, Vector3 position = default(Vector3))", "summon_freezed", "Spawns a unit like summon, but frozen (unsimulated) while off-camera.", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "bp",
				Type = "Kingmaker.Blueprints.BlueprintUnit",
				HasDefaultValue = true
			},
			new CheatParameter
			{
				Name = "factionBp",
				Type = "Kingmaker.Blueprints.BlueprintFaction",
				HasDefaultValue = true
			},
			new CheatParameter
			{
				Name = "position",
				Type = "UnityEngine.Vector3",
				HasDefaultValue = true
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int, bool>(CheatsCombat.SpawnUnitsDense), "void SpawnUnitsDense(int number, bool roaming = false)", "spawn_units_dense", "Perf test: spawns N peaceful test units clustered near the player (optionally roaming).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "number",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "roaming",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int, bool>(CheatsCombat.SpawnUnitsSparse), "void SpawnUnitsSparse(int number, bool roaming = false)", "spawn_units_sparse", "Perf test: spawns N peaceful test units scattered across the area (optionally roaming).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "number",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "roaming",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int, bool>(CheatsCombat.SpawnExtraDense), "void SpawnExtraDense(int number, bool roaming = false)", "spawn_extra_dense", "Perf test: spawns N peaceful units marked 'extra' clustered near the player (optionally roaming).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "number",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "roaming",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int, bool>(CheatsCombat.SpawnExtraSparse), "void SpawnExtraSparse(int number, bool roaming = false)", "spawn_extra_sparse", "Perf test: spawns N peaceful units marked 'extra' scattered across the area (optionally roaming).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "number",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "roaming",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int, bool>(CheatsCombat.SpawnLightweightDense), "void SpawnLightweightDense(int number, bool roaming = false)", "spawn_lightweight_dense", "Perf test: spawns N lightweight peaceful units clustered near the player (optionally roaming).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "number",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "roaming",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int, bool>(CheatsCombat.SpawnLightweightSparse), "void SpawnLightweightSparse(int number, bool roaming = false)", "spawn_lightweight_sparse", "Perf test: spawns N lightweight peaceful units scattered across the area (optionally roaming).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "number",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "roaming",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int, bool>(CheatsCombat.SpawnFreezeDense), "void SpawnFreezeDense(int number, bool roaming = false)", "spawn_freeze_dense", "Perf test: spawns N off-camera-frozen 'extra' units clustered near the player (optionally roaming).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "number",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "roaming",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int, bool>(CheatsCombat.SpawnFreezeSparse), "void SpawnFreezeSparse(int number, bool roaming = false)", "spawn_freeze_sparse", "Perf test: spawns N off-camera-frozen 'extra' units scattered across the area (optionally roaming).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "number",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "roaming",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int>(CheatsCombat.SpawnEnemies), "void SpawnEnemies(int number)", "spawn_enemies", "Spawns N hostile test units near the player.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "number",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Spawn"),
		new CheatMethodInfoInternal(new Action(CheatsCombat.SpawnTest), "void SpawnTest()", "spawn_test", "Runs a spawn stress-test coroutine with profiler capture (writes profiler.raw).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Spawn"),
		new CheatMethodInfoInternal(new Action<int>(CheatsCombat.SetActionPointsYellow), "void SetActionPointsYellow(int yellow)", "set_action_points_yellow", "Sets the current turn unit's yellow (major) action points.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "yellow",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<float>(CheatsCombat.SetActionPointsBlue), "void SetActionPointsBlue(float blue)", "set_action_points_blue", "Sets the current turn unit's blue (movement) action points.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "blue",
				Type = "System.Single",
				HasDefaultValue = false
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<int, int, RestrictionsHolder>(CheatsCombat.AddBonusAbilityUsage), "void AddBonusAbilityUsage(int count = 1, int costBonus = -5, RestrictionsHolder restrictions = null)", "add_bonus_ability_usage", "Grants the current turn unit bonus ability uses (count, action-cost bonus, optional restrictions).", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 1
			},
			new CheatParameter
			{
				Name = "costBonus",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = -5
			},
			new CheatParameter
			{
				Name = "restrictions",
				Type = "Kingmaker.Blueprints.RestrictionsHolder",
				HasDefaultValue = true
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<MechanicEntity>(CheatsCommon.ExecuteAction), "void ExecuteAction(MechanicEntity target)", "action", "Runs the cheat TestAction, scoped to the picked target entity when one is given.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.MechanicEntity",
				HasDefaultValue = false
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsCommon.RandomEncounterStatusSwitch), "void RandomEncounterStatusSwitch()", "random_encounter_status_switch", "Toggles global-map random encounters on/off.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Action(CheatsCommon.ChecksFail), "void ChecksFail()", "checks_fail", "Steps the cheated player dice one grade toward guaranteed failure (-999).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Dice"),
		new CheatMethodInfoInternal(new Action(CheatsCommon.ChecksSuccess), "void ChecksSuccess()", "checks_success", "Steps the cheated player dice one grade toward guaranteed success (+999).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Dice"),
		new CheatMethodInfoInternal(new Action<int>(CheatsCommon.SetPlayerDice), "void SetPlayerDice(int value)", "set_dice", "Overrides player-faction dice rolls with the given additive value (min 1); subscribes the cheated-dice handler.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Dice"),
		new CheatMethodInfoInternal(new Action(CheatsCommon.ReleasePlayerDice), "void ReleasePlayerDice()", "release_dice", "Stops overriding dice rolls (unsubscribes the cheated-dice handler).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Dice"),
		new CheatMethodInfoInternal(new Func<string>(CheatsCommon.ShowSoulMarks), "string ShowSoulMarks()", "show_soul_marks", "Logs the current Faith, Hope and Corruption soul-mark ranks.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "string", "Progression"),
		new CheatMethodInfoInternal(new Action<string, int>(CheatsCommon.ShiftSoulMark), "void ShiftSoulMark(string soulMark, int value)", "shift_soul_mark", "Shifts a soul mark (faith|hope|corruption) by the given value via a dialog answer shift.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "soulMark",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Progression"),
		new CheatMethodInfoInternal(new Action<Locale>(CheatsCommon.ChangeLocalization), "void ChangeLocalization(Locale locale)", "change_localization", "Switches the game locale and reloads the UI to apply it (saves settings first).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "locale",
				Type = "Kingmaker.Localization.Enums.Locale",
				HasDefaultValue = false
			}
		}, "void", "System"),
		new CheatMethodInfoInternal(new Action(CheatsCommon.ShowDebugBubble), "void ShowDebugBubble()", "emperor_open_my_eyes", "Toggles the on-screen debug blueprint-info bubble for objects.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsCommon.ShowDebugMessageBox), "void ShowDebugMessageBox()", "show_message_box", "Opens a debug message box (dialog type).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsCommon.StatCoercion), "void StatCoercion()", "stat_coercion", "Sets the main character's Coercion skill to 40.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Stats"),
		new CheatMethodInfoInternal(new Action(CheatsCommon.CleanSpace), "void CleanSpace()", "clean_space", "Destroys all finally-dead units and dropped loot, and clears all FX/particles.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<bool>(CheatsCommon.ServiceWindowsBlock), "void ServiceWindowsBlock(bool block)", "block_service_windows", "Blocks or unblocks access to service windows (inventory, character, etc.).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "block",
				Type = "System.Boolean",
				HasDefaultValue = false
			}
		}, "void", "System"),
		new CheatMethodInfoInternal(new Action(CheatsContextData.RandomEncounterStatusSwitch), "void RandomEncounterStatusSwitch()", "break_context_data", "Deliberately leaks a ContextData instance (to test leak detection).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<Cutscene>(CheatsCutscenes.StopCutscenes), "void StopCutscenes(Cutscene cutscene)", "stop_cutscene", "Stops all running instances of the given cutscene.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "cutscene",
				Type = "Kingmaker.AreaLogic.Cutscenes.Cutscene",
				HasDefaultValue = false
			}
		}, "void", "Cutscenes"),
		new CheatMethodInfoInternal(new Action<Cutscene>(CheatsCutscenes.PlayCutscene), "void PlayCutscene(Cutscene cutscene)", "play_cutscene", "Plays the given cutscene.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "cutscene",
				Type = "Kingmaker.AreaLogic.Cutscenes.Cutscene",
				HasDefaultValue = false
			}
		}, "void", "Cutscenes"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.DoRunOutOfMemory), "void DoRunOutOfMemory()", "alloc_crash", "Allocate memory until Unity crashes", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.DoGC), "void DoGC()", "gc", "Call GC.Collect()", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.DoGCUUA), "void DoGCUUA()", "gc_uua", "Call GC.Collect() and UnloadUnusedAssets", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.MemStats), "void MemStats()", "memstats", "Show allocated memory amounts", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.Quit), "void Quit()", "quit", "Call SystemUtil.ApplicationQuit()", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.QuitForce), "void QuitForce()", "quit_force", "Call Application.Quit(1)", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.WwiseProfilerCapture), "void WwiseProfilerCapture()", "wwise_profile", "Launch Wwise profiler session", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<string>(CheatsDebug.UnityProfilerCapture), "void UnityProfilerCapture(string name = null)", "unity_profile", "Starts recording unity profiling data to profiler.raw", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ReloadUI), "void ReloadUI()", "reload_ui", "Resets and rebuilds the UI.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ResetWidgetStash), "void ResetWidgetStash()", "reset_widget_stash", "Clears the pooled UI widget stash.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ChangeUINextPlatform), "void ChangeUINextPlatform()", "change_ui_next_platform", "Switches the UI to the next platform layout (PC/console).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ChangeUIPrevPlatform), "void ChangeUIPrevPlatform()", "change_ui_prev_platform", "Switches the UI to the previous platform layout (PC/console).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<string>(CheatsDebug.SetCameraPosition), "void SetCameraPosition(string parameters)", "set_camera_pos", "Moves the camera to the given position and rotation (formatted string).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "parameters",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<BaseUnitEntity>(CheatsDebug.ShowDistance), "void ShowDistance(BaseUnitEntity target = null)", "distance", "Logs the distance from each selected party member to the picked unit (empty = unit under the cursor).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.CrashGame), "void CrashGame()", "debug_crash", "Force-crashes the game (fatal error) to test crash handling.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ExceptionGame), "void ExceptionGame()", "debug_exception", "Reports a test exception to the runner.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ExceptionDBZ), "void ExceptionDBZ()", "test_exception_dbz", "Triggers a divide-by-zero, then force-crashes (exception test).", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ExceptionNRE), "void ExceptionNRE()", "test_exception_nre", "Triggers a null-reference exception (exception test).", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ExceptionAIOB), "void ExceptionAIOB()", "test_exception_aiob", "Triggers an array-index-out-of-bounds exception (exception test).", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ReturnToMainMenu), "void ReturnToMainMenu()", "return_to_main_menu", "Returns to the main menu.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.LogDisposables), "void LogDisposables()", "log_disposables", "Logs all undisposed BaseDisposable instances.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<string>(CheatsDebug.TakeSnapshot), "void TakeSnapshot(string name = null)", "snapshot", "Takes a memory-profiler snapshot (managed + native objects + native allocations).", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<string>(CheatsDebug.TakeSnapshotFull), "void TakeSnapshotFull(string name = null)", "snapshot_full", "Takes a full memory-profiler snapshot (adds native allocation sites and stack traces).", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<string>(CheatsDebug.TakeSnapshotNativeOnly), "void TakeSnapshotNativeOnly(string name = null)", "snapshot_objects", "Takes a memory-profiler snapshot of native objects only.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<string, int, int>(CheatsDebug.DebugSpamStart), "void DebugSpamStart(string spamType = \\\"exceptions\\\", int intervalMs = 10, int depth = 10)", "debug_spam_start", "Starts log spam of the given type (exceptions/...) at an interval (ms) and inner-exception depth.", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "spamType",
				Type = "System.String",
				HasDefaultValue = true,
				DefaultValue = "exceptions"
			},
			new CheatParameter
			{
				Name = "intervalMs",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 10
			},
			new CheatParameter
			{
				Name = "depth",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 10
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<int, int, int>(CheatsDebug.DebugExceptionSpam), "void DebugExceptionSpam(int count = 5, int depth = 10, int interval = 10)", "debug_spam_exceptions", "Starts exception log spam (count, inner-exception depth, interval ms).", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 5
			},
			new CheatParameter
			{
				Name = "depth",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 10
			},
			new CheatParameter
			{
				Name = "interval",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 10
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.DebugOffThread), "void DebugOffThread()", "debug_spam_start_in_outer_thread", "Logs errors from a background thread (logging thread-safety test).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<string, int, int>(CheatsDebug.DebugStartSpam), "void DebugStartSpam(string spamType = \\\"exceptions\\\", int intervalMs = 10, int depth = 10)", "debug_start_spam", "Starts log spam of the given type at an interval (ms) and depth (same as debug_spam_start).", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "spamType",
				Type = "System.String",
				HasDefaultValue = true,
				DefaultValue = "exceptions"
			},
			new CheatParameter
			{
				Name = "intervalMs",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 10
			},
			new CheatParameter
			{
				Name = "depth",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 10
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.DebugStopSpam), "void DebugStopSpam()", "debug_stop_spam", "Stops the running log spam.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.DisableLogging), "void DisableLogging()", "disable_logging", "Disables the Owlcat logger.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.EnableLogging), "void EnableLogging()", "enable_logging", "Enables the Owlcat logger.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDebug.ClearBugReportPrefs), "void ClearBugReportPrefs()", "reset_bugreport_prefs", "Resets the bug-report tutorial flag so the bug-report tutor shows again.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatsDialogs.StopDialog), "void StopDialog()", "stop_dialog", "Stops the currently running dialog.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Dialogs"),
		new CheatMethodInfoInternal(new Action<string>(CheatsExportCharacter.ExportCharacter), "void ExportCharacter(string preset)", "export_character", "Editor-only: exports the selected character to a pregen blueprint and feature list (career paths, selections, soul marks, items).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "preset",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "ExportCharacter"),
		new CheatMethodInfoInternal(new Action(CheatsFinalArenaPlague.FinalArenaPlagueOff), "void FinalArenaPlagueOff()", "off_finalarenaplagueoff", "Disable final arena plague", "", ExecutionPolicy.All, new CheatParameter[0], "void", "FinalArenaPlague"),
		new CheatMethodInfoInternal(new Action(CheatsGlobalMap.RevealGlobalMap), "void RevealGlobalMap()", "reveal_map", "Explores every star system and passage on the global map (global map only).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Action<string>(CheatsGlobalMap.MoveToSystemOnGlobalMap), "void MoveToSystemOnGlobalMap(string systemPointBlueprintName)", "move_to_system", "Moves the player ship to the named star system and explores it (global map only).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "systemPointBlueprintName",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Action<string, int>(CheatsGlobalMap.LowerPassageDifficulty), "void LowerPassageDifficulty(string systemPointBlueprintName, int difficulty)", "lower_passage_difficulty", "Lowers the warp-route difficulty to the named system to the given level (global map only).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "systemPointBlueprintName",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "difficulty",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Action<string>(CheatsGlobalMap.CreateNewPassage), "void CreateNewPassage(string systemPointBlueprintName)", "create_new_passage", "Creates a warp route from the current system to the named system (global map only).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "systemPointBlueprintName",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Action<int>(CheatsGlobalMap.SetScanRadius), "void SetScanRadius(int value)", "set_scan_radius", "Sets the global-map scan radius (global map only).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Action<int>(CheatsGlobalMap.AddNavigatorResource), "void AddNavigatorResource(int value)", "add_navigator_resource", "Adds the given amount of navigator resource.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Func<string>(CheatsGraphics.ToggleStochasticSSR), "string ToggleStochasticSSR()", "gl_togglestochasticssr", "Toggle stochastic SSR algorithm in PostProcessing_Global volume", "", ExecutionPolicy.All, new CheatParameter[0], "string", "Graphics"),
		new CheatMethodInfoInternal(new Func<string, string>(CheatsGraphics.DisableKeyword), "string DisableKeyword(string keyword)", "gl_disablekeyword", "Disables shader keyword in all materials in all loaded scenes", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "keyword",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "string", "Graphics"),
		new CheatMethodInfoInternal(new Func<string, float, string>(CheatsGraphics.SetMaterialsFloat), "string SetMaterialsFloat(string name = \\\"\\\", float value = -1)", "gl_setmaterialsfloat", "Sets float value in all materials in all loaded scenes", "", ExecutionPolicy.All, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = true,
				DefaultValue = ""
			},
			new CheatParameter
			{
				Name = "value",
				Type = "System.Single",
				HasDefaultValue = true,
				DefaultValue = -1f
			}
		}, "string", "Graphics"),
		new CheatMethodInfoInternal(new Func<string>(CheatsGraphics.ToggleSRPBatching), "string ToggleSRPBatching()", "gl_togglesrpbatching", "Toggles the SRP Batcher on/off in the render pipeline.", "", ExecutionPolicy.All, new CheatParameter[0], "string", "Graphics"),
		new CheatMethodInfoInternal(new Func<string>(CheatsGraphics.ResetPBD), "string ResetPBD()", "gl_pbdresetmemory", "Resets the position-based-dynamics (cloth/physics) simulation memory.", "", ExecutionPolicy.All, new CheatParameter[0], "string", "Graphics"),
		new CheatMethodInfoInternal(new Func<string>(CheatsGraphics.TogglePBDEnabled), "string TogglePBDEnabled()", "gl_togglepbdenabled", "Toggles position-based-dynamics (cloth/physics) on/off.", "", ExecutionPolicy.All, new CheatParameter[0], "string", "Graphics"),
		new CheatMethodInfoInternal(new Func<string>(CheatsGraphics.TogglePBDCameraCullingEnabled), "string TogglePBDCameraCullingEnabled()", "gl_togglepbdcameracullingenabled", "Toggles PBD (cloth/physics) camera culling on/off.", "", ExecutionPolicy.All, new CheatParameter[0], "string", "Graphics"),
		new CheatMethodInfoInternal(new Action(CheatsItems.AoeLoot), "void AoeLoot()", "aoe_loot", "Loots all lootable items from dead bodies within 30m of any party member into the main character's inventory.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Items"),
		new CheatMethodInfoInternal(new Action<string, BaseUnitEntity>(CheatsItems.EquipItem), "void EquipItem(string blueprintName, BaseUnitEntity target = null)", "equip_item", "Equips an inventory item (by blueprint name) onto the picked unit (empty = unit under cursor, else the main character).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Items"),
		new CheatMethodInfoInternal(new Action<string, BaseUnitEntity>(CheatsItems.UnequipItem), "void UnequipItem(string blueprintName, BaseUnitEntity target = null)", "unequip_item", "Unequips the item with the given blueprint from the picked unit (empty = unit under cursor, else the main character).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Items"),
		new CheatMethodInfoInternal(new Action<string, BaseUnitEntity>(CheatsItems.OverdriveAugment), "void OverdriveAugment(string blueprintName = null, BaseUnitEntity target = null)", "augment_overdrive", "Sets the picked unit's overdrive augment slot to the given equipped augment blueprint; empty clears it (empty target = unit under cursor, else main character).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = true
			},
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Items"),
		new CheatMethodInfoInternal(new Action(CheatsItems.UnlockAugmentsTier2), "void UnlockAugmentsTier2()", "augments_unlock_t2", "Unlocks augment tier 2 for the party.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Items"),
		new CheatMethodInfoInternal(new Action(CheatsItems.LockAugmentsTier2), "void LockAugmentsTier2()", "augments_lock_t2", "Locks party augments back to tier 1.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Items"),
		new CheatMethodInfoInternal(new Action<string, string, string>(CheatsRE.StartRE), "void StartRE(string areaBlueprintName, string areaEnterPointBlueprintName = null, string enemyGroupBlueprintName = null)", "start_re", "Starts a combat random encounter in the given area (optional enter point + enemy group) and teleports there.", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "areaBlueprintName",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "areaEnterPointBlueprintName",
				Type = "System.String",
				HasDefaultValue = true
			},
			new CheatParameter
			{
				Name = "enemyGroupBlueprintName",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Action(CheatsRE.TurnOffRandomEncounters), "void TurnOffRandomEncounters()", "turn_off_re", "Disables random encounters during warp travel.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Action(CheatsRE.TurnOnRandomEncounters), "void TurnOnRandomEncounters()", "turn_on_re", "Re-enables random encounters during warp travel.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Action<int>(CheatsRE.SetRandomSeed), "void SetRandomSeed(int seed)", "set_random_seed", "Sets a fixed random seed for random-encounter generation.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "seed",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "GlobalMap"),
		new CheatMethodInfoInternal(new Func<string>(CheatsSaves.ListSaves), "string ListSaves()", "list_saves", "Logs all saves (type, name, area).", "", ExecutionPolicy.All, new CheatParameter[0], "string", "Saves"),
		new CheatMethodInfoInternal(new Action<string>(CheatsSaves.RemoteLoadGame), "void RemoteLoadGame(string path)", "load_remote", "Loads a remote save from the given path.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "path",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Saves"),
		new CheatMethodInfoInternal(new Action<string>(CheatsSaves.SaveGame), "void SaveGame(string name)", "save", "Creates and writes a new save with the given name.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Saves"),
		new CheatMethodInfoInternal(new Action(CheatsSaves.SaveGameAuto), "void SaveGameAuto()", "save_auto", "Writes an autosave to the next autosave slot.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Saves"),
		new CheatMethodInfoInternal(new Action<string>(CheatsSaves.LoadGame), "void LoadGame(string name)", "load", "Loads the save with the given name.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Saves"),
		new CheatMethodInfoInternal(new Action<string>(CheatsSaves.DeleteSaveGame), "void DeleteSaveGame(string name)", "delsave", "Deletes the save with the given name.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Saves"),
		new CheatMethodInfoInternal(new Action<string>(CheatsSaves.CopySaves), "void CopySaves(string filter)", "copy_saves", "Copies matching saves (exact name or *substring; empty = all) to the dev data 'saves' folder.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "filter",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Saves"),
		new CheatMethodInfoInternal(new Action<string>(CheatsSaves.ImportSaves), "void ImportSaves(string folder = null)", "import_saves", "Imports saves from the given folder (default: the saves folder) into the game.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "folder",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Saves"),
		new CheatMethodInfoInternal(new Action<string>(CheatsSceneObjects.ListObjects), "void ListObjects(string nameSubstring)", "scene_list", "List scene objects whose name contains the substring", "Warp_Corraption", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "nameSubstring",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "SceneObjects"),
		new CheatMethodInfoInternal(new Action<string, bool>(CheatsSceneObjects.EnableObjects), "void EnableObjects(string nameSubstring, bool onlyFirst = false)", "scene_enable", "SetActive(true) on scene objects whose name contains the substring", "Warp_Corraption", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "nameSubstring",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "onlyFirst",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "SceneObjects"),
		new CheatMethodInfoInternal(new Action<string, bool>(CheatsSceneObjects.DisableObjects), "void DisableObjects(string nameSubstring, bool onlyFirst = false)", "scene_disable", "SetActive(false) on scene objects whose name contains the substring", "Warp_Corraption", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "nameSubstring",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "onlyFirst",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "SceneObjects"),
		new CheatMethodInfoInternal(new Action<string, bool>(CheatsSceneObjects.DestroyObjects), "void DestroyObjects(string nameSubstring, bool onlyFirst = false)", "scene_destroy", "Destroy scene objects whose name contains the substring (irreversible)", "Warp_Corraption", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "nameSubstring",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "onlyFirst",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "SceneObjects"),
		new CheatMethodInfoInternal(new Func<int>(CheatsScrap.Scrap), "int Scrap()", "scrap", "Show amount of scrap that player has", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "int", "Scrap"),
		new CheatMethodInfoInternal(new Action<int>(CheatsScrap.Receive), "void Receive(int scrap)", "scrap_receive", "Give scrap to player", "Any positive integer: 20; 32, 265", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "scrap",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Scrap"),
		new CheatMethodInfoInternal(new Action<int>(CheatsScrap.Spend), "void Spend(int scrap)", "scrap_spend", "Take scrap from player", "Any positive integer: 20; 32, 265", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "scrap",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Scrap"),
		new CheatMethodInfoInternal(new Action(CheatsScrap.RepairShipFull), "void RepairShipFull()", "scrap_repair_full", "Repair players ship for scrap on max HP", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Scrap"),
		new CheatMethodInfoInternal(new Action<int>(CheatsScrap.RepairShip), "void RepairShip(int restoreHealth)", "scrap_repair", "Repair players ship for scrap", "Amount of health to restore in integer: 7, 12, 30", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "restoreHealth",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Scrap"),
		new CheatMethodInfoInternal(new Func<int, string>(CheatsScrap.DisassemblePart), "string DisassemblePart(int index)", "scrap_disassemble_component", "Disassemble component of ship into scrap", "Index in inventory(from 0): 0, 2, 12", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "index",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "string", "Scrap"),
		new CheatMethodInfoInternal(new Func<int, string>(CheatsScrap.AssemblePart), "string AssemblePart(int index)", "scrap_assemble_component", "Tries to assemble component of ship into scrap", "Index in inventory(from 0): 0, 2, 12", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "index",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "string", "Scrap"),
		new CheatMethodInfoInternal(new Action<int>(CheatsTime.SkipHours), "void SkipHours(int hours)", "skip_hours", "Advances game time by the given number of hours and re-matches the time of day.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "hours",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Time"),
		new CheatMethodInfoInternal(new Action(CheatsTime.RerollWeather), "void RerollWeather()", "reroll_weather", "Forces an immediate weather change.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Time"),
		new CheatMethodInfoInternal(new Action(CheatsTime.TimeScaleUp), "void TimeScaleUp()", "time_scale_up", "Increases the game time scale one step (up to 8x).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Time"),
		new CheatMethodInfoInternal(new Action(CheatsTime.TimeScaleDown), "void TimeScaleDown()", "time_scale_down", "Decreases the game time scale one step (down to 0.125x).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Time"),
		new CheatMethodInfoInternal(new Func<string>(CheatsTime.GetTime), "string GetTime()", "get_time", "Logs the current game time and real time, with deltas since the last call.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "string", "Time"),
		new CheatMethodInfoInternal(new Action<BlueprintAreaEnterPoint>(CheatsTransfer.Tp2Loc), "void Tp2Loc(BlueprintAreaEnterPoint enterPoint)", "tp2loc", "Loads the area at the given enter point (teleport to a location).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "enterPoint",
				Type = "Kingmaker.Blueprints.Area.BlueprintAreaEnterPoint",
				HasDefaultValue = false
			}
		}, "void", "Teleport"),
		new CheatMethodInfoInternal(new Action<string>(CheatsTransfer.ListLocs), "void ListLocs(string nameSubstring)", "list_locs", "Logs all area enter points (optionally filtered by name substring) with their localized area names.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "nameSubstring",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Teleport"),
		new CheatMethodInfoInternal(new Func<string, string>(CheatsTransfer.EnableLocsAlias), "string EnableLocsAlias(string arg)", "locs_alias", "Enables/disables the per-location tp2loc_<name> alias commands (true/false).", "True, true, false", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "arg",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "string", "Teleport"),
		new CheatMethodInfoInternal(new Action<Vector3, string>(CheatsTransfer.LocalTeleport), "void LocalTeleport(Vector3 tpPosition, string selectedUnits)", "local_teleport", "Teleports the given units to a position in the current area (snaps to the grid in turn-based combat).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "tpPosition",
				Type = "UnityEngine.Vector3",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "selectedUnits",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Teleport"),
		new CheatMethodInfoInternal(new Action<Vector3>(CheatsTransfer.LocalTeleport), "void LocalTeleport(Vector3 tpPosition)", "party_teleport", "Teleports the currently selected units to a position in the current area.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "tpPosition",
				Type = "UnityEngine.Vector3",
				HasDefaultValue = false
			}
		}, "void", "Teleport"),
		new CheatMethodInfoInternal(new Func<string>(CheatsTransfer.GetPosition), "string GetPosition()", "get_position", "Logs each party member's position and the camera position.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "string", "Teleport"),
		new CheatMethodInfoInternal(new Action(CheatsTransfer.ListGamePresets), "void ListGamePresets()", "list_game_presets", "Logs all area-preset blueprint names (sorted).", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Saves"),
		new CheatMethodInfoInternal(new Action<BlueprintAreaPreset>(CheatsTransfer.StartNewGame), "void StartNewGame(BlueprintAreaPreset preset)", "new_game", "Starts a new game from the given area preset (returns to the main menu first).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "preset",
				Type = "Kingmaker.Blueprints.Area.BlueprintAreaPreset",
				HasDefaultValue = false
			}
		}, "void", "Saves"),
		new CheatMethodInfoInternal(new Action<string>(CheatsUnlock.CheckFlag), "void CheckFlag(string flag = null)", "check_flag", "Logs the lock status and value of the named unlockable flag.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "flag",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Progression"),
		new CheatMethodInfoInternal(new Action<BlueprintQuestObjective>(CheatsUnlock.CompleteObjective), "void CompleteObjective(BlueprintQuestObjective targetObjective)", "objective_complete", "Completes the given quest objective (clue objectives are skipped).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "targetObjective",
				Type = "Kingmaker.Blueprints.Quests.BlueprintQuestObjective",
				HasDefaultValue = false
			}
		}, "void", "Quests"),
		new CheatMethodInfoInternal(new Action<BlueprintItem, int>(CheatsUnlock.CreateItem), "void CreateItem(BlueprintItem blueprint, int quantity = 1)", "create_item", "Adds the given item blueprint (quantity) to the main character's inventory.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "blueprint",
				Type = "Kingmaker.Blueprints.Items.BlueprintItem",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "quantity",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 1
			}
		}, "void", "Items"),
		new CheatMethodInfoInternal(new Action<BlueprintUnitFact, BaseUnitEntity>(CheatsUnlock.CheatAddFeature), "void CheatAddFeature(BlueprintUnitFact feature, BaseUnitEntity target = null)", "add_feature", "Grants a feature/fact to the picked unit (empty = unit under cursor, else the main character).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "feature",
				Type = "Kingmaker.Blueprints.Facts.BlueprintUnitFact",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Progression"),
		new CheatMethodInfoInternal(new Action<string, BaseUnitEntity>(CheatsUnlock.CheatChangeName), "void CheatChangeName(string name = null, BaseUnitEntity target = null)", "set_name", "Renames the picked unit (empty target = unit under cursor, else the main character).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = true
			},
			new CheatParameter
			{
				Name = "target",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<BlueprintUnit>(CheatsUnlock.RecruitMainCharacter), "void RecruitMainCharacter(BlueprintUnit unit)", "recruit_main_character", "Sets the given blueprint unit as the main character (spawns it if not already present).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "unit",
				Type = "Kingmaker.Blueprints.BlueprintUnit",
				HasDefaultValue = false
			}
		}, "void", "Companions"),
		new CheatMethodInfoInternal(new Action<BlueprintUnit>(CheatsUnlock.RemoveCompanionFromRoster), "void RemoveCompanionFromRoster(BlueprintUnit unit)", "remove_companion_from_roster", "Marks the given companion an ex-companion and removes it from the game.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "unit",
				Type = "Kingmaker.Blueprints.BlueprintUnit",
				HasDefaultValue = false
			}
		}, "void", "Companions"),
		new CheatMethodInfoInternal(new Action<BlueprintUnit>(CheatsUnlock.UnrecruitCompanion), "void UnrecruitCompanion(BlueprintUnit unit)", "unrecruit_companion", "Detaches the given companion from the party.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "unit",
				Type = "Kingmaker.Blueprints.BlueprintUnit",
				HasDefaultValue = false
			}
		}, "void", "Companions"),
		new CheatMethodInfoInternal(new Action(CheatsUnlock.ChangeParty), "void ChangeParty()", "change_party", "Opens the party-management (group changer) screen.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Companions"),
		new CheatMethodInfoInternal(new Action(DlcCheats.RefreshAllDLCStatuses), "void RefreshAllDLCStatuses()", "refresh_all_dlc_statuses", "Refreshes the store status of all DLCs.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Dlc"),
		new CheatMethodInfoInternal(new Action<BlueprintDlc>(DlcCheats.SetDlcAvailable), "void SetDlcAvailable(BlueprintDlc dlc)", "set_dlc_available", "Cheats the given DLC to Available (errors if already available).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "dlc",
				Type = "Kingmaker.DLC.BlueprintDlc",
				HasDefaultValue = false
			}
		}, "void", "Dlc"),
		new CheatMethodInfoInternal(new Action<BlueprintDlc>(DlcCheats.SetDlcUnAvailable), "void SetDlcUnAvailable(BlueprintDlc dlc)", "set_dlc_unavailable", "Cheats the given DLC to Unavailable (errors if already unavailable).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "dlc",
				Type = "Kingmaker.DLC.BlueprintDlc",
				HasDefaultValue = false
			}
		}, "void", "Dlc"),
		new CheatMethodInfoInternal(new Action<BlueprintDlc>(DlcCheats.SetDlcEnabled), "void SetDlcEnabled(BlueprintDlc dlc)", "set_dlc_enabled", "Enables the given DLC.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "dlc",
				Type = "Kingmaker.DLC.BlueprintDlc",
				HasDefaultValue = false
			}
		}, "void", "Dlc"),
		new CheatMethodInfoInternal(new Action<BlueprintDlc>(DlcCheats.SetDlcDisabled), "void SetDlcDisabled(BlueprintDlc dlc)", "set_dlc_disabled", "Disables the given DLC.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "dlc",
				Type = "Kingmaker.DLC.BlueprintDlc",
				HasDefaultValue = false
			}
		}, "void", "Dlc"),
		new CheatMethodInfoInternal(new Func<BlueprintDlc, string>(DlcCheats.CheckDlcStatus), "string CheckDlcStatus(BlueprintDlc dlc)", "check_dlc_status", "Logs the given DLC's purchase/download/mount/enabled status.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "dlc",
				Type = "Kingmaker.DLC.BlueprintDlc",
				HasDefaultValue = false
			}
		}, "string", "Dlc"),
		new CheatMethodInfoInternal(new Action(DlcCheats.CheckAllDlcStatuses), "void CheckAllDlcStatuses()", "check_all_dlc_statuses", "Logs the status of every DLC.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Dlc"),
		new CheatMethodInfoInternal(new Action(DlcCheats.SetAllDlcEnabled), "void SetAllDlcEnabled()", "set_all_dlc_enabled", "Enables all DLCs.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Dlc"),
		new CheatMethodInfoInternal(new Action(DlcCheats.SetAllDlcDisabled), "void SetAllDlcDisabled()", "set_all_dlc_disabled", "Disables all DLCs.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Dlc"),
		new CheatMethodInfoInternal(new Func<string, object>(StateExplorer.GetObject), "object GetObject(string path)", "game_data", "Dumps a game object or type by reflective path (e.g. Game.Player.QuestBook), supporting indexers and aliases.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "path",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "object", "Debug"),
		new CheatMethodInfoInternal(new Func<Task<string>>(Switch2NetworkManager.GetTokenCheat), "Task<string> GetTokenCheat()", "get_nsa_token_cheat", "Fetches a Nintendo Switch NSA network token (up to 5 retries) and logs Success.", "", ExecutionPolicy.All, new CheatParameter[0], "Task<string>", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<BlueprintDialog>(DialogController.StartDialogCheat), "void StartDialogCheat(BlueprintDialog dialog)", "dialog_force", "Starts the given dialog with no target unit.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "dialog",
				Type = "Kingmaker.DialogSystem.Blueprints.BlueprintDialog",
				HasDefaultValue = false
			}
		}, "void", "Dialogs"),
		new CheatMethodInfoInternal(new Action(DialogRewind.Rewind), "void Rewind()", "dialog_rewind", "Loads the dialog rewind snapshot and restarts its dialog from the first cue (needs dialog_rewind_enabled).", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Dialogs"),
		new CheatMethodInfoInternal(new Action(InteractionHighlightController.SwitchHighlightCovers), "void SwitchHighlightCovers()", "switch_highlight_covers", "Toggles debug highlighting of cover objects.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<bool>(MovePredictionController.SetActive), "void SetActive(bool value)", "net_move", "Toggles network movement prediction.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Boolean",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(StateSerializationController.Collect_State), "void Collect_State()", "collect_state", "Requests collecting the serialized game state on the next simulation tick; desync debugging.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(StateSerializationController.Save_State), "void Save_State()", "save_state", "Requests saving the serialized game state to persistentData/States on the next tick.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(StateSerializationController.Apply_State), "void Apply_State()", "apply_state", "Requests re-applying the collected game state on the next tick; desync debugging.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<FactionType>(ReputationHelper.AddReputationToNextLevel), "void AddReputationToNextLevel(FactionType faction)", "add_reputation_to_next_level", "Adds enough reputation with the faction to reach its next reputation level.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "faction",
				Type = "Kingmaker.Enums.FactionType",
				HasDefaultValue = false
			}
		}, "void", "Reputation"),
		new CheatMethodInfoInternal(new Action(ReputationHelper.UnlockAllVendors), "void UnlockAllVendors()", "unlock_all_vendors", "Maxes reputation with all factions to unlock every vendor.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Reputation"),
		new CheatMethodInfoInternal(new Action<FactionType>(ReputationHelper.UnlockVendor), "void UnlockVendor(FactionType faction)", "unlock_vendor", "Maxes reputation with the given faction to unlock its vendor.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "faction",
				Type = "Kingmaker.Enums.FactionType",
				HasDefaultValue = false
			}
		}, "void", "Reputation"),
		new CheatMethodInfoInternal(new Action(SlowMoController.Debug_Dodge), "void Debug_Dodge()", "debug_dodge", "Makes the current turn unit perform a jump-aside dodge toward the cursor position (turn-based only).", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<int>(TimeSpeedController.ForceSpeedMode), "void ForceSpeedMode(int speedMode = -1)", "net_speed_mode", "Forces the network time-speed mode index (-1 = auto/unforced).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "speedMode",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = -1
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<bool>(TimeSpeedController.AutoSpeed.AutoSpeedCheat), "void AutoSpeedCheat(bool auto = false)", "net_auto_speed", "Toggles automatic net time-speed adjustment.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "auto",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<float>(TimeSpeedController.AutoSpeed.SlowCheat), "void SlowCheat(float value = 0.99)", "net_speed_slow", "Sets the net time slow-down factor (default 0.99).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Single",
				HasDefaultValue = true,
				DefaultValue = 0.99f
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(TurnController.TryEndPlayerTurnStatic), "void TryEndPlayerTurnStatic()", "end_turn", "Ends the player's current turn in turn-based combat.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Combat"),
		new CheatMethodInfoInternal(new Action<int, BaseUnitEntity>(MomentumController.ChangeMomentumBy), "void ChangeMomentumBy(int delta = 100, BaseUnitEntity unit = null)", "change_momentum_by", "Changes the target unit's momentum by delta (default +100; unit defaults to under-cursor or main character).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "delta",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 100
			},
			new CheatParameter
			{
				Name = "unit",
				Type = "Kingmaker.EntitySystem.Entities.BaseUnitEntity",
				HasDefaultValue = true
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action(UnitForceMoveController.Debug_Force_Move), "void Debug_Force_Move()", "debug_force_move", "Force-moves (pushes) the current turn unit away from the cursor position by the cursor distance (turn-based only).", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<BlueprintBarkBanterList>(ListBarkBanterEvaluator.Debug_Show_Banter_List), "void Debug_Show_Banter_List(BlueprintBarkBanterList list)", "debug_show_banter_list", "Plays the given bark banter list (debug).", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "list",
				Type = "Kingmaker.BarkBanters.BlueprintBarkBanterList",
				HasDefaultValue = false
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<int>(VeilThicknessCounter.DecreaseVeil), "void DecreaseVeil(int value = 1)", "veil_remove", "Decreases veil thickness by specified value (default = 1)", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 1
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action<int>(VeilThicknessCounter.IncreaseVeil), "void IncreaseVeil(int value = 1)", "veil_add", "Increases veil thickness by specified value (default = 1)", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 1
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Action(VeilThicknessCounter.ClearVeil), "void ClearVeil()", "veil_clear", "Clears all veil thickness", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Combat"),
		new CheatMethodInfoInternal(new Action(RuntimeAreaSettings.CheatViewOnlyIgnoreHandler), "void CheatViewOnlyIgnoreHandler()", "augments_ignore_viewonly", "Toggles ignoring the 'view only' restriction on augments.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Items"),
		new CheatMethodInfoInternal(new Action(PartyAutoFormationHelper.UpdateAutoFormation), "void UpdateAutoFormation()", "update_auto_formation", "Recomputes the party's auto-formation layout.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action<long>(GameRamInsufficiencyDetector.DebugRamInsufficiency), "void DebugRamInsufficiency(long sizeInMbs)", "debug_ram_insufficiency", "Allocates the given number of MB to simulate RAM pressure.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "sizeInMbs",
				Type = "System.Int64",
				HasDefaultValue = false
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatNetInit), "void CheatNetInit()", "net_init", "Initializes the networking (Photon net game) subsystem.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatNetHash), "void CheatNetHash()", "net_hash", "Computes the current game state hash and logs how long it took (ms); desync debugging.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<string>(CheatNetManager.CheatJoinNet), "void CheatJoinNet(string roomName = null)", "net_join", "Joins a multiplayer room by name (empty = default/matchmaking).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "roomName",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatStopNet), "void CheatStopNet()", "net_stop", "Stops the current multiplayer session.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatPrintPlayers), "void CheatPrintPlayers()", "net_players", "Logs the players currently in the room.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatPrintRegions), "void CheatPrintRegions()", "net_regions", "Logs the available Photon regions.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<string>(CheatNetManager.CheatSetRegion), "void CheatSetRegion(string region)", "net_set_region", "Switches the Photon connection to the given region.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "region",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatInvite), "void CheatInvite()", "net_invite", "Opens the invite window.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatDesync), "void CheatDesync(int playerIndex = -1)", "net_desync", "Deliberately desyncs by nudging a controllable unit's position; optional player index restricts who runs it. Desync-recovery testing.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "playerIndex",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = -1
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatState), "void CheatState()", "net_state", "Serializes the hashable game state to a JSON file under persistentData/Net/Desync.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatThreadSleep), "void CheatThreadSleep(int timeMs = 1)", "thread_sleep", "Blocks the main thread for the given milliseconds; freeze/hitch testing.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "timeMs",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 1
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatCheckMath), "void CheatCheckMath()", "net_check_math", "Runs a floating-point determinism check (WH-50288) and logs whether results match PC or MacOS ARM.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<bool>(CheatNetManager.CheatSetRoomOpen), "void CheatSetRoomOpen(bool isOpen = true)", "net_set_open", "Opens or closes the current room to new joiners.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "isOpen",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = true
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<bool>(CheatNetManager.CheatIsRoomOpen), "void CheatIsRoomOpen(bool isOpen = true)", "net_is_open", "Logs whether the current room is open to new joiners.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "isOpen",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = true
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatPath), "void CheatPath()", "net_path", "Logs every pathfinding graph node (index/position) to console and the replay log.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<string>(CheatNetManager.CheatRunFsmTrigger), "void CheatRunFsmTrigger(string triggerName)", "net_fsm", "Fires a NetGame FSM trigger by name (parsed from NetGame.Trigger).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "triggerName",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatTestLoadingProcessCommandsLogic), "void CheatTestLoadingProcessCommandsLogic(int count = 100)", "net_test_cmd", "Enqueues a test loading-process game command N times (default 100).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 100
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatSendAvatarAlwaysViaPhoton), "void CheatSendAvatarAlwaysViaPhoton()", "net_avatar", "Toggles always sending the character avatar via Photon.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatClearAvatarCache), "void CheatClearAvatarCache()", "net_av_clear", "Clears the local player's cached custom-portrait GUID mapping.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatAllowRunWithOnePlayer), "void CheatAllowRunWithOnePlayer()", "net_allow_one", "Toggles allowing the net game to run with a single player.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatSetMaxPacketSize), "void CheatSetMaxPacketSize(int packetSizeKb)", "net_packet", "Sets the maximum network packet size, in KB.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "packetSizeKb",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatSetStreamsCount), "void CheatSetStreamsCount(int cnt)", "net_streams", "Sets the default number of data streams used for save transfer.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "cnt",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<bool>(CheatNetManager.CheatSetPhotonAckPump), "void CheatSetPhotonAckPump(bool enabled)", "net_photon_ack_pump", "Enables the background Photon ACK pump (8 ms) and the larger save transfer window during save transfers.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "enabled",
				Type = "System.Boolean",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<bool>(CheatNetManager.CheatSetSteamSaveTransfer), "void CheatSetSteamSaveTransfer(bool enabled)", "net_steam_save", "Enables save transfer over Steam networking; false sends saves over Photon only.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "enabled",
				Type = "System.Boolean",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<bool>(CheatNetManager.CheatSetParallelSteamSaveTransfer), "void CheatSetParallelSteamSaveTransfer(bool enabled)", "net_steam_save_parallel", "Sends the save over Steam to all peers in parallel; false sends to one peer at a time.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "enabled",
				Type = "System.Boolean",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<bool>(CheatNetManager.CheatSlow), "void CheatSlow(bool activate = true)", "net_slow", "Forces max time-speed delay (and 0.25x net-lag-test timescale) to simulate slow play; false resets.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "activate",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = true
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatPortraitManagerClearGuidMapping), "void CheatPortraitManagerClearGuidMapping()", "net_clear_portraits", "Clears the custom-portraits manager GUID mapping.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(CheatNetManager.CheatPauseDataSending), "void CheatPauseDataSending()", "net_pause_send", "Toggles pausing all outgoing network data.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<bool, bool>(CheatNetManager.CheatNetSimulationSetIncomingLag), "void CheatNetSimulationSetIncomingLag(bool enabled, bool reset = false)", "net_sim", "Enables/disables network simulation; reset zeroes all lag/jitter/loss settings.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "enabled",
				Type = "System.Boolean",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "reset",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatNetSimulationSetLag), "void CheatNetSimulationSetLag(int lag)", "net_sim_lag", "Sets simulated incoming+outgoing lag, in ms (enables simulation).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "lag",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatNetSimulationSetIncomingLag), "void CheatNetSimulationSetIncomingLag(int lag)", "net_sim_inlag", "Sets simulated incoming lag, in ms (enables simulation).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "lag",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatNetSimulationSetOutgoingLag), "void CheatNetSimulationSetOutgoingLag(int lag)", "net_sim_outlag", "Sets simulated outgoing lag, in ms (enables simulation).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "lag",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatNetSimulationSetJitter), "void CheatNetSimulationSetJitter(int jit)", "net_sim_jit", "Sets simulated incoming+outgoing jitter, in ms (enables simulation).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "jit",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatNetSimulationSetIncomingJitter), "void CheatNetSimulationSetIncomingJitter(int jit)", "net_sim_injit", "Sets simulated incoming jitter, in ms (enables simulation).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "jit",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatNetSimulationSetOutgoingJitter), "void CheatNetSimulationSetOutgoingJitter(int jit)", "net_sim_outjit", "Sets simulated outgoing jitter, in ms (enables simulation).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "jit",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatNetSimulationSetLossPercentage), "void CheatNetSimulationSetLossPercentage(int loss)", "net_sim_loss", "Sets simulated incoming+outgoing packet loss, in percent (enables simulation).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "loss",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatNetSimulationSetIncomingLossPercentage), "void CheatNetSimulationSetIncomingLossPercentage(int loss)", "net_sim_inloss", "Sets simulated incoming packet loss, in percent (enables simulation).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "loss",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(CheatNetManager.CheatNetSimulationSetOutgoingLossPercentage), "void CheatNetSimulationSetOutgoingLossPercentage(int loss)", "net_sim_outloss", "Sets simulated outgoing packet loss, in percent (enables simulation).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "loss",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<string, int>(Kingmaker.Networking.OwlcatAnalyticsExtensions.SendCoopStart), "void SendCoopStart(string sessionId, int numberOfPlayers)", "send_coop_start", "Sends the coop-session-start analytics event (session id + player count).", "", ExecutionPolicy.All, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "sessionId",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "numberOfPlayers",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<string>(Kingmaker.Networking.OwlcatAnalyticsExtensions.SendCoopEnd), "void SendCoopEnd(string sessionId)", "send_coop_end", "Sends the coop-session-end analytics event (session id).", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "sessionId",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<int>(PhotonManager.MaxPlayersCheat), "void MaxPlayersCheat(int value = 6)", "net_max_players", "Sets the room's max player count (clamped 1-6, default 6).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "value",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 6
			}
		}, "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action(SyncNetManager.ForceDefaultDesyncDetectionStrategy), "void ForceDefaultDesyncDetectionStrategy()", "net_desync_default", "Switches desync detection to the default (report-every-step) strategy.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Multiplayer"),
		new CheatMethodInfoInternal(new Action<string>(Kingmaker.OwlcatAnalyticsExtensions.SendFatalError), "void SendFatalError(string message)", "send_fatal_error", "Sends a fatal-error analytics event with the given message.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "message",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Reporting"),
		new CheatMethodInfoInternal(new Func<int, int, Task>(OwlcatAnalyticsDebug.DebugCreateEvents), "Task DebugCreateEvents(int count, int interval)", "debug_analytics_create_events", "Fires a batch of test analytics events (count, interval between them).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "interval",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "Task", "Debug"),
		new CheatMethodInfoInternal(new Action<float, int, int>(Kingmaker.QA.Arbiter.GameCore.Cheats.ArbiterRunStaticPerformanceTest), "void ArbiterRunStaticPerformanceTest(float step = 10, int type = 0, int iVSync = -1)", "arbiter_spt", "Run Arbiter Static Performance Test. <step> - jump interval for camera ([10]), <type> type of algorithm ([0],1,2), <vsync> - ([-1]/0/1)", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "step",
				Type = "System.Single",
				HasDefaultValue = true,
				DefaultValue = 10f
			},
			new CheatParameter
			{
				Name = "type",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 0
			},
			new CheatParameter
			{
				Name = "iVSync",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = -1
			}
		}, "void", "Arbiter"),
		new CheatMethodInfoInternal(new Func<InclemencyType, InclemencyType>(Kingmaker.QA.Arbiter.GameCore.Cheats.SetWeather), "InclemencyType SetWeather(InclemencyType type = Clear)", "weather_set", "Sets the current weather type (default Clear).", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "type",
				Type = "Owlcat.Runtime.Visual.Effects.WeatherSystem.InclemencyType",
				HasDefaultValue = true,
				DefaultValue = 0
			}
		}, "InclemencyType", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.DisableClouds), "void DisableClouds()", "clouds_disable", "Disables volumetric clouds rendering.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.EnableClouds), "void EnableClouds()", "clouds_enable", "Enables volumetric clouds rendering.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action<bool>(Kingmaker.QA.Arbiter.GameCore.Cheats.DisableFog), "void DisableFog(bool disable = true)", "fog_disable", "Disables volumetric fog.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "disable",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = true
			}
		}, "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action<bool>(Kingmaker.QA.Arbiter.GameCore.Cheats.EnableFog), "void EnableFog(bool disable = true)", "fog_enable", "Enables volumetric fog.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "disable",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = true
			}
		}, "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action<bool>(Kingmaker.QA.Arbiter.GameCore.Cheats.DisableWind), "void DisableWind(bool disable = true)", "wind_disable", "Disables wind.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "disable",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = true
			}
		}, "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.EnableWind), "void EnableWind()", "wind_enable", "Enables wind.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.DisableFow), "void DisableFow()", "fow_disable", "Disables the fog of war.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.EnableFow), "void EnableFow()", "fow_enable", "Enables the fog of war.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.DisableFx), "void DisableFx()", "fx_disable", "Disables particle/visual effects.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.EnableFx), "void EnableFx()", "fx_enable", "Enables particle/visual effects.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.HideUnits), "void HideUnits()", "units_hide", "Hides all unit views.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.ShowUnits), "void ShowUnits()", "units_show", "Shows all unit views.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.HideUi), "void HideUi()", "ui_hide", "Hides the game UI.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action(Kingmaker.QA.Arbiter.GameCore.Cheats.ShowUi), "void ShowUi()", "ui_show", "Shows the game UI.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action<Vector3, string, float>(Kingmaker.QA.Arbiter.GameCore.StaticPerformanceChecker.Cheats.MoveCameraToPoint), "void MoveCameraToPoint(Vector3 position, string rotation, float zoom = 4)", "arbiter_spt_view", "Set camera position with rotation and zoom <x;y;z> <rotation=up|right|down|left> <zoom=4>", "", ExecutionPolicy.All, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "position",
				Type = "UnityEngine.Vector3",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "rotation",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "zoom",
				Type = "System.Single",
				HasDefaultValue = true,
				DefaultValue = 4f
			}
		}, "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action<Vector3, float, float>(Kingmaker.QA.Arbiter.GameCore.StaticPerformanceChecker.Cheats.MoveCameraToPoint), "void MoveCameraToPoint(Vector3 position, float rotation, float zoom = 4)", "set_camera", "Move camera to position with rotation and zoom <x;y;z> <0-360> <zoom=4>", "", ExecutionPolicy.All, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "position",
				Type = "UnityEngine.Vector3",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "rotation",
				Type = "System.Single",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "zoom",
				Type = "System.Single",
				HasDefaultValue = true,
				DefaultValue = 4f
			}
		}, "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action<Vector3>(Kingmaker.QA.Arbiter.GameCore.StaticPerformanceChecker.Cheats.MoveArbiterRevealerToPoint), "void MoveArbiterRevealerToPoint(Vector3 position)", "revealer_teleport", "Move revealer to position <x;y;z>", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "position",
				Type = "UnityEngine.Vector3",
				HasDefaultValue = false
			}
		}, "void", "Arbiter"),
		new CheatMethodInfoInternal(new Action<string>(OwlcatProtocol.OwlcatProtocolHandler), "void OwlcatProtocolHandler(string message)", "owlcat_protocol", "Dispatches an owlcat-protocol message (url-style command) to its registered handler.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "message",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "System"),
		new CheatMethodInfoInternal(new Action<int, int, int>(StackTraceSpamDetector.StackTraceSpamDetectionEnable), "void StackTraceSpamDetectionEnable(int frameSize, int count = 5, int cooldown = 30000)", "spam_stacktrace_detection", "Sets the stack-trace spam-detector cooldown, in ms (frameSize/count args are validated but unused).", "", ExecutionPolicy.All, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "frameSize",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 5
			},
			new CheatParameter
			{
				Name = "cooldown",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 30000
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<int>(StackTraceSpamDetector.StackTraceSpamDetectionEnable), "void StackTraceSpamDetectionEnable(int cooldownMs = 30000)", "debug_spam_cooldown", "Sets the spam-detector cooldown in ms; a value <=0 disables detection (infinite cooldown).", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "cooldownMs",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 30000
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<int, int>(StackTraceSpamDetector.SpamDetectionConfigFast), "void SpamDetectionConfigFast(int count, int intervalMs)", "debug_spam_detection_fast", "Tunes the 'extremely fast spam' detector (count within intervalMs).", "", ExecutionPolicy.All, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "intervalMs",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<int, int, int>(StackTraceSpamDetector.SpamDetectionConfigLongTermFast), "void SpamDetectionConfigLongTermFast(int count, int intervalMs, int times)", "debug_spam_detection_longterm_fast", "Tunes the 'long-term fast spam' detector (count per intervalMs over N repeats).", "", ExecutionPolicy.All, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "intervalMs",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "times",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<int, int, int>(StackTraceSpamDetector.SpamDetectionConfigLongTermNormal), "void SpamDetectionConfigLongTermNormal(int count, int intervalMs, int times)", "debug_spam_detection_longterm_normal", "Tunes the 'long-term normal spam' detector (count per intervalMs over N repeats).", "", ExecutionPolicy.All, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "intervalMs",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "times",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<int, int>(StackTraceSpamDetector.SpamDetectionConfigLongTermNormal), "void SpamDetectionConfigLongTermNormal(int count, int intervalMs)", "debug_spam_detection_normal", "Tunes the 'normal spam' detector (count within intervalMs).", "", ExecutionPolicy.All, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "intervalMs",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<int>(Replay.SetStateSkipFrames), "void SetStateSkipFrames(int n)", "replay_skip", "Sets how many simulation frames to skip between saved replay states.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "n",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Replay"),
		new CheatMethodInfoInternal(new Action(Replay.GetStateSkipFrames), "void GetStateSkipFrames()", "replay_skip_get", "Logs the current replay state-skip frame count.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Replay"),
		new CheatMethodInfoInternal(new Func<string, string, string>(Replay.CreateReplayStart), "string CreateReplayStart(string replayName, string saveName = null)", "replay_create_start", "Starts recording a replay (auto-creates a save if none given); returns the unique replay name.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "replayName",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "saveName",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "string", "Replay"),
		new CheatMethodInfoInternal(new Action(Replay.CreateReplayCancel), "void CreateReplayCancel()", "replay_create_cancel", "Cancels the in-progress replay recording and deletes its files.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Replay"),
		new CheatMethodInfoInternal(new Action(Replay.CreateReplayStop), "void CreateReplayStop()", "replay_create_stop", "Stops and saves the in-progress replay recording to disk.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Replay"),
		new CheatMethodInfoInternal(new Action<string, Action, bool>(Replay.PlayReplay), "void PlayReplay(string replayName, Action callbackAfterStart = null, bool popupOnEnd = false)", "replay_play", "Loads the replay's save and plays back its recorded commands.", "", ExecutionPolicy.PlayMode, new CheatParameter[3]
		{
			new CheatParameter
			{
				Name = "replayName",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "callbackAfterStart",
				Type = "System.Action",
				HasDefaultValue = true
			},
			new CheatParameter
			{
				Name = "popupOnEnd",
				Type = "System.Boolean",
				HasDefaultValue = true,
				DefaultValue = false
			}
		}, "void", "Replay"),
		new CheatMethodInfoInternal(new Action(Replay.CancelReplay), "void CancelReplay()", "replay_cancel", "Cancels the currently playing replay.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Replay"),
		new CheatMethodInfoInternal(new Action(Replay.NeedToSaveState.TurnOn), "void TurnOn()", "replay_log_on", "Enables per-tick game-state logging used by replay recording.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "NeedToSaveState"),
		new CheatMethodInfoInternal(new Action(Replay.NeedToSaveState.TurnOff), "void TurnOff()", "replay_log_off", "Disables per-tick game-state logging used by replay recording.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "NeedToSaveState"),
		new CheatMethodInfoInternal(new Action(TexturesQualityController.EnableTextureQualityLoweringToReduceMemoryUsage), "void EnableTextureQualityLoweringToReduceMemoryUsage()", "enable_texture_quality_lowering_to_reduce_memory_usage", "Enables automatic texture-quality lowering to reduce memory usage.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Graphics"),
		new CheatMethodInfoInternal(new Action(TexturesQualityController.DisableTextureQualityLoweringToReduceMemoryUsage), "void DisableTextureQualityLoweringToReduceMemoryUsage()", "disable_texture_quality_lowering_to_reduce_memory_usage", "Disables automatic texture-quality lowering (restores full mip levels).", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Graphics"),
		new CheatMethodInfoInternal(new Action<int>(TexturesQualityController.TexturesMipmapLevelController.CheatSetGlobalMipmapLimit), "void CheatSetGlobalMipmapLimit(int level)", "set_global_mipmap", "Sets the global texture mipmap limit.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "level",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Graphics"),
		new CheatMethodInfoInternal(new Action<string, int>(TexturesQualityController.TexturesMipmapLevelController.CheatSetMipmapGroupOffset), "void CheatSetMipmapGroupOffset(string groupName, int offset)", "set_mipmap_group_offset", "Sets the mipmap limit offset over the global limit for a named texture group.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "groupName",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "offset",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Graphics"),
		new CheatMethodInfoInternal(new Action(SettingsRoot.DeletePlayerPrefs), "void DeletePlayerPrefs()", "clear_prefs", "Deletes all PlayerPrefs.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Settings"),
		new CheatMethodInfoInternal(new Action<string>(PartStarshipNavigation.SetSpeedMode), "void SetSpeedMode(string cond)", "set_starship_speed_mode", "Sets the current starship's speed mode (SpeedModeType name).", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "cond",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "void", "Combat"),
		new CheatMethodInfoInternal(new Func<string>(PartStarshipProgression.TryToFixShipProgression), "string TryToFixShipProgression()", "try_to_fix_ship_progression", "Attempts to repair starship progression data for all player starships.", "", ExecutionPolicy.All, new CheatParameter[0], "string", "Progression"),
		new CheatMethodInfoInternal(new Func<string, string>(TutorialCheats.ShowTutorial), "string ShowTutorial(string blueprint)", "tutorial_start", "Shows the tutorial with the given blueprint.", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "blueprint",
				Type = "System.String",
				HasDefaultValue = false
			}
		}, "string", "Tutorial"),
		new CheatMethodInfoInternal(new Action(TutorialSystem.UnBanAll), "void UnBanAll()", "tutorial_unban", "Re-enables (unbans) all tutorials.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Tutorial"),
		new CheatMethodInfoInternal(new Action(TwitchDropsTest.TestLinked), "void TestLinked()", "twitch_check_linked", "Logs whether the player's Twitch account is linked.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Twitch"),
		new CheatMethodInfoInternal(new Action(TwitchDropsTest.TestGetDrops), "void TestGetDrops()", "twitch_get_drops", "Fetches and logs the player's available Twitch drop rewards.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Twitch"),
		new CheatMethodInfoInternal(new Action(TwitchDropsTest.TestOpenLinkpage), "void TestOpenLinkpage()", "twitch_open_link_page", "Opens the Twitch account-linking page.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Twitch"),
		new CheatMethodInfoInternal(new Action<string>(TwitchDropsTest.SetFakeGameUid), "void SetFakeGameUid(string fakeUid = null)", "twitch_set_fake_uid", "Overrides the game UID sent to Twitch drops (testing).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "fakeUid",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Twitch"),
		new CheatMethodInfoInternal(new Func<bool>(InputLog.LogInput), "bool LogInput()", "log_key_input", "Toggles logging of key input events.", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "bool", "Debug"),
		new CheatMethodInfoInternal(new Action<float>(InputLog.LogCurrentInput), "void LogCurrentInput(float delay = 5)", "log_current_input_state", "Logs the current keyboard/input state (optionally after a delay in seconds).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "delay",
				Type = "System.Single",
				HasDefaultValue = true,
				DefaultValue = 5f
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action(BugReportControls.OpenBugReport), "void OpenBugReport()", "bug_report_open", "Opens the bug report window.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(CommonVM.ClearCanSwitchDlcAfterPurchasePrefs), "void ClearCanSwitchDlcAfterPurchasePrefs()", "clear_can_switch_dlc_after_purchase", "Resets the 'can switch DLC after purchase' pref (prompt will show again).", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Settings"),
		new CheatMethodInfoInternal(new Action(CommonVM.SetCanSwitchDlcAfterPurchasePrefs), "void SetCanSwitchDlcAfterPurchasePrefs()", "set_can_switch_dlc_after_purchase", "Sets the 'can switch DLC after purchase' pref as already shown.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Settings"),
		new CheatMethodInfoInternal(new Action(FirstLaunchSettingsVM.ClearFirstLaunchPrefs), "void ClearFirstLaunchPrefs()", "clear_first_launch", "Resets the first-launch flag so the first-launch settings screen shows again.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Settings"),
		new CheatMethodInfoInternal(new Action(FirstLaunchSettingsVM.SetFirstLaunchPrefs), "void SetFirstLaunchPrefs()", "set_first_launch", "Marks the first-launch settings as already completed.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Settings"),
		new CheatMethodInfoInternal(new Action(NetLobbyVM.ClearFirstLaunchPrefs), "void ClearFirstLaunchPrefs()", "clear_net_lobby_tutorial", "Resets the net-lobby first-launch tutorial flag so it shows again.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Settings"),
		new CheatMethodInfoInternal(new Action(NetLobbyVM.SetFirstLaunchPrefs), "void SetFirstLaunchPrefs()", "set_net_lobby_tutorial", "Marks the net-lobby first-launch tutorial as already seen.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Settings"),
		new CheatMethodInfoInternal(new Action(UnitGroupAttackFactionsValidator.Validate), "void Validate()", "validate_unit_groups", "Validates and logs all unit groups for consistency.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(UnitHelper.CheatRespecUnit), "void CheatRespecUnit()", "respec", "Respec selected unit", "", ExecutionPolicy.PlayMode, new CheatParameter[0], "void", "Progression"),
		new CheatMethodInfoInternal(new Action(MemoryUsageHelper.DumpMemoryStats), "void DumpMemoryStats()", "memory_stats_dump", "Logs current memory usage statistics.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Debug"),
		new CheatMethodInfoInternal(new Action(Kingmaker.Utility.OwlcatAnalyticsExtensions.SendFatalError), "void SendFatalError()", "send_crash", "Sends a crash analytics event.", "", ExecutionPolicy.All, new CheatParameter[0], "void", "Reporting"),
		new CheatMethodInfoInternal(new Action<ReportSendingMode>(ReportingUtilsCheats.ResendReports), "void ResendReports(ReportSendingMode mode)", "resend_reports", "Sets the report-sending mode (used to resend queued reports).", "", ExecutionPolicy.All, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "mode",
				Type = "Kingmaker.Utility.ReportSendingMode",
				HasDefaultValue = false
			}
		}, "void", "Reporting"),
		new CheatMethodInfoInternal(new Action<string, string>(Screenshot.Capture), "void Capture(string path = null, string name = null)", "screenshot", "Captures a screenshot to disk (optional output path and name).", "", ExecutionPolicy.All, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "path",
				Type = "System.String",
				HasDefaultValue = true
			},
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = true
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<double>(VideoPlayerHelper.CheatSeekVideo), "void CheatSeekVideo(double seekTime)", "seek_video", "Forces the currently playing video to seek to the given time (seconds).", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "seekTime",
				Type = "System.Double",
				HasDefaultValue = false
			}
		}, "void", "Debug"),
		new CheatMethodInfoInternal(new Action<float, float>(CameraRig.StartShakeCheat), "void StartShakeCheat(float amplitude, float speed)", "start_shake", "Starts a camera shake with the given amplitude and speed.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "amplitude",
				Type = "System.Single",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "speed",
				Type = "System.Single",
				HasDefaultValue = false
			}
		}, "void", "Camera"),
		new CheatMethodInfoInternal(new Action<string, bool>(InteractionDoorPart.ToggleDoor), "void ToggleDoor(string name, bool newState)", "toggle_door", "Sets the open/closed state of the named door map object.", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "name",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "newState",
				Type = "System.Boolean",
				HasDefaultValue = false
			}
		}, "void", "SceneObjects"),
		new CheatMethodInfoInternal(new Action<int>(InteractionHelper.AddMeltaCharge), "void AddMeltaCharge(int count)", "add_melta_charge", "Adds N melta charges to the party inventory.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = false
			}
		}, "void", "Items"),
		new CheatMethodInfoInternal(new Action<string, int>(InteractionHelper.AddItem), "void AddItem(string blueprintName, int count = 1)", "add_item", "Adds N of the given item blueprint to the party inventory (default 1).", "", ExecutionPolicy.PlayMode, new CheatParameter[2]
		{
			new CheatParameter
			{
				Name = "blueprintName",
				Type = "System.String",
				HasDefaultValue = false
			},
			new CheatParameter
			{
				Name = "count",
				Type = "System.Int32",
				HasDefaultValue = true,
				DefaultValue = 1
			}
		}, "void", "Items"),
		new CheatMethodInfoInternal(new Action<BlueprintUnitAsksList>(UnitBarksManager.OverridePlayerAsks), "void OverridePlayerAsks(BlueprintUnitAsksList asksList)", "overrideplayerasks", "Overrides the main character's voice barks (asks) list.", "", ExecutionPolicy.PlayMode, new CheatParameter[1]
		{
			new CheatParameter
			{
				Name = "asksList",
				Type = "Kingmaker.Visual.Sound.BlueprintUnitAsksList",
				HasDefaultValue = false
			}
		}, "void", "Debug")
	};

	public static readonly List<CheatPropertyInfoInternal> Properties = new List<CheatPropertyInfoInternal>
	{
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<float>)(() => AiBrainController.SecondsToWaitAtStart),
			Setter = (Action<float>)delegate(float value)
			{
				AiBrainController.SecondsToWaitAtStart = value;
			}
		}, "SecondsToWaitAtStart", "Auto-combat: seconds the AI waits before starting its turn (default 0.5).", "", ExecutionPolicy.All, "float", "AI"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<float>)(() => AiBrainController.SecondsToWaitAtEnd),
			Setter = (Action<float>)delegate(float value)
			{
				AiBrainController.SecondsToWaitAtEnd = value;
			}
		}, "SecondsToWaitAtEnd", "Auto-combat: seconds the AI waits after finishing its turn (default 0.5).", "", ExecutionPolicy.All, "float", "AI"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<float>)(() => AiBrainController.SecondsAiTimeout),
			Setter = (Action<float>)delegate(float value)
			{
				AiBrainController.SecondsAiTimeout = value;
			}
		}, "SecondsAiTimeout", "Auto-combat: max seconds allowed for one AI turn before timing out (default 40).", "", ExecutionPolicy.All, "float", "AI"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => AiBrainController.AutoCombat),
			Setter = (Action<bool>)delegate(bool value)
			{
				AiBrainController.AutoCombat = value;
			}
		}, "AutoCombat", "Toggles AI auto-play of the party during combat.", "", ExecutionPolicy.All, "bool", "AI"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<float>)(() => CheatsAnimation.SpeedForce),
			Setter = (Action<float>)delegate(float value)
			{
				CheatsAnimation.SpeedForce = value;
			}
		}, "am_forcespeed", "Set to override movement speed for player characters, in feet per standard action. Set to 0 to revert to default speed", "", ExecutionPolicy.All, "float", "Animation"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<int>)(() => CheatsAnimation.MoveType),
			Setter = (Action<int>)delegate(int value)
			{
				CheatsAnimation.MoveType = value;
			}
		}, "am_movetype", "Set to override default move type for player characters.\n0 = charge\n1 = walk\n2 = run\n3 = crouch\n", "", ExecutionPolicy.All, "int", "Animation"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CheatsAnimation.SpeedLock),
			Setter = (Action<bool>)delegate(bool value)
			{
				CheatsAnimation.SpeedLock = value;
			}
		}, "am_speedlock", "When true, all player characters move with the same speed out of combat.\nWhen false, everyone uses their own default speed.", "", ExecutionPolicy.All, "bool", "Animation"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CheatsCommon.RandomEncounters),
			Setter = (Action<bool>)delegate(bool value)
			{
				CheatsCommon.RandomEncounters = value;
			}
		}, "random_enc", "When false, random encounters on the global map are disabled.", "", ExecutionPolicy.All, "bool", "GlobalMap"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CheatsCommon.SendAnalyticEvents),
			Setter = (Action<bool>)delegate(bool value)
			{
				CheatsCommon.SendAnalyticEvents = value;
			}
		}, "send_unity_events", "When true, sends Unity analytics events as the shipping game does.", "", ExecutionPolicy.All, "bool", "System"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CheatsCommon.IgnoreEncumbrance),
			Setter = (Action<bool>)delegate(bool value)
			{
				CheatsCommon.IgnoreEncumbrance = value;
			}
		}, "ignore_encumbrance", "When true, party encumbrance is always treated as Light.", "", ExecutionPolicy.All, "bool", "Items"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CheatsDebug.DrawFps),
			Setter = (Action<bool>)delegate(bool value)
			{
				CheatsDebug.DrawFps = value;
			}
		}, "draw_fps", "When false, FPS Counter is disabled", "", ExecutionPolicy.All, "bool", "Debug"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CheatsDebug.DrawCutscenes),
			Setter = (Action<bool>)delegate(bool value)
			{
				CheatsDebug.DrawCutscenes = value;
			}
		}, "draw_cutscenes", "When false, Cutscenes debug info is disabled", "", ExecutionPolicy.All, "bool", "Debug"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CheatsDebug.DrawSpaceCombatDebugDecals),
			Setter = (Action<bool>)delegate(bool value)
			{
				CheatsDebug.DrawSpaceCombatDebugDecals = value;
			}
		}, "draw_space_combat_debug_decals", "When false, space combat debug decals are disabled", "", ExecutionPolicy.PlayMode, "bool", "Debug"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CheatsJira.QaMode),
			Setter = (Action<bool>)delegate(bool value)
			{
				CheatsJira.QaMode = value;
			}
		}, "qa_mode", "When true, shows all exceptions as a message box.", "", ExecutionPolicy.All, "bool", "Debug"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => PointerController.PointerDebug),
			Setter = (Action<bool>)delegate(bool value)
			{
				PointerController.PointerDebug = value;
			}
		}, "pointer_debug", "Toggles collection of pointer raycast/hit debug info.", "", ExecutionPolicy.All, "bool", "Debug"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => DialogRewind.Enabled),
			Setter = (Action<bool>)delegate(bool value)
			{
				DialogRewind.Enabled = value;
			}
		}, "dialog_rewind_enabled", "Snapshot save at every top-level dialog start; dialog_rewind (Ctrl+Alt+Shift+R) rolls the game back to it and restarts the dialog.", "", ExecutionPolicy.All, "bool", "Dialogs"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<float>)(() => StarSystemTimeController.TimeMultiplier),
			Setter = (Action<float>)delegate(float value)
			{
				StarSystemTimeController.TimeMultiplier = value;
			}
		}, "space_time_multiplier", "Star-system time multiplier (game-time seconds elapsed per real second).", "", ExecutionPolicy.All, "float", "Time"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<float>)(() => SlowMoController.SlowMoFactor),
			Setter = (Action<float>)delegate(float value)
			{
				SlowMoController.SlowMoFactor = value;
			}
		}, "SlowMoFactor", "Time factor applied during slow-motion (default 0.1 = 10% speed).", "", ExecutionPolicy.All, "float", "Time"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => EditorSafeThreading.AsyncSaves),
			Setter = (Action<bool>)delegate(bool value)
			{
				EditorSafeThreading.AsyncSaves = value;
			}
		}, "enable_editor_async_save", "Toggles asynchronous (threaded) save serialization.", "", ExecutionPolicy.PlayMode, "bool", "Saves"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => SaveManager.AllowSaveInCutscenesAndDialogs),
			Setter = (Action<bool>)delegate(bool value)
			{
				SaveManager.AllowSaveInCutscenesAndDialogs = value;
			}
		}, "allow_save_in_cutscenes_and_dialogs", "Toggles allowing manual saves during cutscenes and dialogs.", "", ExecutionPolicy.All, "bool", "Saves"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => SteamSavesReplicator.ForceFullDownload),
			Setter = (Action<bool>)delegate(bool value)
			{
				SteamSavesReplicator.ForceFullDownload = value;
			}
		}, "steam_force_full_download", "Toggles forcing a full re-download of Steam cloud saves.", "", ExecutionPolicy.All, "bool", "Saves"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => BugReportControls.ForceDisableBugReporter),
			Setter = (Action<bool>)delegate(bool value)
			{
				BugReportControls.ForceDisableBugReporter = value;
			}
		}, "bug_report_force_disable", "Toggles force-disabling the bug reporter.", "", ExecutionPolicy.All, "bool", "Debug"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<float>)(() => UnitJumpAsideDodgeParams.Speed),
			Setter = (Action<float>)delegate(float value)
			{
				UnitJumpAsideDodgeParams.Speed = value;
			}
		}, "jump_aside_dodge_speed", "Speed of the jump-aside dodge movement (default 2).", "", ExecutionPolicy.All, "float", "Debug"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => IgnorePrerequisites.IgnorePrerequisitesAlways),
			Setter = (Action<bool>)delegate(bool value)
			{
				IgnorePrerequisites.IgnorePrerequisitesAlways = value;
			}
		}, "ignore_prereq", "When true, prerequisites will be ignored", "", ExecutionPolicy.All, "bool", "IgnorePrerequisites"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => SirenClient.SendAsSwitch),
			Setter = (Action<bool>)delegate(bool value)
			{
				SirenClient.SendAsSwitch = value;
			}
		}, "send_reports_as_switch", "Toggles sending reports as if from a Nintendo Switch build.", "", ExecutionPolicy.All, "bool", "Reporting"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CameraRig.DebugCameraScroll),
			Setter = (Action<bool>)delegate(bool value)
			{
				CameraRig.DebugCameraScroll = value;
			}
		}, "debug_camera_scroll", "Toggles camera edge-scroll debugging.", "", ExecutionPolicy.All, "bool", "Camera"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<float>)(() => CameraRig.ConsoleScrollMod),
			Setter = (Action<float>)delegate(float value)
			{
				CameraRig.ConsoleScrollMod = value;
			}
		}, "camera_scroll_mod", "Multiplier for camera scroll speed (default 1).", "", ExecutionPolicy.All, "float", "Camera"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<float>)(() => CameraRig.ConsoleRotationMod),
			Setter = (Action<float>)delegate(float value)
			{
				CameraRig.ConsoleRotationMod = value;
			}
		}, "camera_rotation_mod", "Multiplier for camera rotation speed (default 1).", "", ExecutionPolicy.All, "float", "Camera"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => CameraRig.IsShakingCheat),
			Setter = (Action<bool>)delegate(bool value)
			{
				CameraRig.IsShakingCheat = value;
			}
		}, "is_shaking", "Gets or sets whether the camera is currently shaking.", "", ExecutionPolicy.PlayMode, "bool", "Camera"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => UnitMovementAgentBase.FallbackToRayCast),
			Setter = (Action<bool>)delegate(bool value)
			{
				UnitMovementAgentBase.FallbackToRayCast = value;
			}
		}, "movement_use_raycast", "Toggles falling back to raycast for unit movement.", "", ExecutionPolicy.All, "bool", "Debug"),
		new CheatPropertyInfoInternal(new CheatPropertyMethods
		{
			Getter = (Func<bool>)(() => ForcedCullingService.CheatDisabled),
			Setter = (Action<bool>)delegate(bool value)
			{
				ForcedCullingService.CheatDisabled = value;
			}
		}, "forced_culling_disabled", "Toggles disabling the forced-culling service.", "", ExecutionPolicy.All, "bool", "Debug")
	};

	public static readonly List<(ArgumentConverter.ConvertDelegate, int)> ArgConverters = new List<(ArgumentConverter.ConvertDelegate, int)>
	{
		(CheatArgConverters.UnitConverter, 0),
		(CheatArgConverters.MechanicEntityConverter, 0),
		(CheatArgConverters.Vector3Converter, 0),
		(Utilities.BlueprintConverter, 0)
	};

	public static readonly List<(ArgumentConverter.PreprocessDelegate, int)> ArgPreprocessors = new List<(ArgumentConverter.PreprocessDelegate, int)>
	{
		(CheatArgPreprocessors.SelectedUnits, 0),
		(CheatArgPreprocessors.Mouseover, 0),
		(CheatArgPreprocessors.Cursor, 0)
	};
}
