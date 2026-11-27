using System.Linq;
using Core.Cheats;
using Kingmaker.Code.Globalmap.Colonization;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.Globalmap.Blueprints.Colonization;
using Kingmaker.Globalmap.Blueprints.SystemMap;
using Kingmaker.Globalmap.Colonization;
using Kingmaker.Globalmap.SystemMap;

namespace Kingmaker.Cheats;

internal static class CheatsColonization
{
	[Cheat(Name = "colonize", Description = "Colonizes the given planet (marks it scanned first).", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void ColonizePlanet(BlueprintPlanet blueprintPlanet)
	{
		PlanetEntity planetEntity = (Game.Instance.State.StarSystemObjects.FirstOrDefault((StarSystemObjectEntity sso) => sso.Blueprint == blueprintPlanet) as PlanetEntity) ?? new PlanetEntity(null, blueprintPlanet);
		planetEntity.IsScanned = true;
		Game.Instance.ColonizationController.Colonize(planetEntity, isPlayerCommand: false);
	}

	[Cheat(Name = "enable_colonization", Description = "Lifts all colonization restrictions (allows colonizing).", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void EnableColonization()
	{
		Game.Instance.Player.ColoniesState.ForbidColonization.ReleaseAll();
	}

	[Cheat(Name = "finish_projects", Description = "Instantly finishes all in-progress colony projects.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void FinishAllCurrentProjects()
	{
		foreach (ColoniesState.ColonyData colony in Game.Instance.Player.ColoniesState.Colonies)
		{
			foreach (ColonyProject project in colony.Colony.Projects)
			{
				if (!project.IsFinished)
				{
					colony.Colony.FinishProject(project);
				}
			}
		}
	}

	[Cheat(Name = "add_colony_resource", Description = "Adds the given colony resource to the pool (a negative count spends it instead).", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void AddResourceToColoniesCheat(BlueprintResource resource, int resourceCount = 1)
	{
		if (resourceCount > 0)
		{
			Game.Instance.ColonizationController.AddResourceNotFromColonyToPool(resource, resourceCount);
		}
		else
		{
			Game.Instance.ColonizationController.UseResourceFromPool(resource, resourceCount);
		}
	}

	[Cheat(Name = "start_project", Description = "Starts the given project in the colony with the given blueprint.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void StartProject(BlueprintColony colonyBlueprint, BlueprintColonyProject project)
	{
		Colony colony = Game.Instance.Player.ColoniesState.Colonies.FirstOrDefault((ColoniesState.ColonyData state) => state.Colony.Blueprint == colonyBlueprint)?.Colony;
		if (colony == null)
		{
			PFLog.Default.Warning("No existing colony with blueprint " + colonyBlueprint.name);
		}
		else
		{
			colony.StartProject(project);
		}
	}

	[Cheat(Name = "use_miner", Description = "Places a resource miner for the given resource on the currently landed-on star-system object.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void UseMiner(BlueprintResource resource)
	{
		StarSystemObjectEntity data = Game.Instance.StarSystemMapController.StarSystemShip.StarSystemObjectLandOn.Data;
		if (data != null && data.ResourcesOnObject.ContainsKey(resource))
		{
			Game.Instance.ColonizationController.UseResourceMiner(data, resource);
		}
		else
		{
			PFLog.Default.Log("sso is null or doesn't have current resource on it");
		}
	}

	[Cheat(Name = "remove_miner", Description = "Removes the resource miner for the given resource from the currently landed-on star-system object.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void RemoveMiner(BlueprintResource resource)
	{
		StarSystemObjectEntity data = Game.Instance.StarSystemMapController.StarSystemShip.StarSystemObjectLandOn.Data;
		if (data != null && data.ResourceMiners.ContainsKey(resource))
		{
			Game.Instance.ColonizationController.RemoveResourceMiner(data, resource);
		}
		else
		{
			PFLog.Default.Log("sso is null or doesn't have current resource on it");
		}
	}

	[Cheat(Name = "add_pf", Description = "Adds the given amount to Profit Factor.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void AddPF(int value)
	{
		Game.Instance.Player.ProfitFactor.AddModifier(value);
	}

	[Cheat(Name = "add_combativity", Description = "Adds the given amount to Combativity.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void AddCombativity(int value)
	{
		Game.Instance.Player.Combativity.AddModifier(value);
	}

	[Cheat(Name = "add_colony_stat", Description = "Adds a modifier to a colony stat (contentment|efficiency|security) by the given value.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void AddColonyStat(BlueprintColony colonyBlueprint, string stat, int value)
	{
		ColoniesState.ColonyData colonyData = Game.Instance.Player.ColoniesState.Colonies.FirstOrDefault((ColoniesState.ColonyData state) => state.Colony.Blueprint == colonyBlueprint);
		if (colonyData == null)
		{
			PFLog.Default.Warning("No existing colony with blueprint " + colonyBlueprint.name);
			return;
		}
		if (stat == "contentment")
		{
			colonyData.Colony.Contentment.Modifiers.Add(new ColonyStatModifier
			{
				Value = value,
				Modifier = null,
				ModifierType = ColonyStatModifierType.Other
			});
		}
		if (stat == "efficiency")
		{
			colonyData.Colony.Efficiency.Modifiers.Add(new ColonyStatModifier
			{
				Value = value,
				Modifier = null,
				ModifierType = ColonyStatModifierType.Other
			});
		}
		if (stat == "security")
		{
			colonyData.Colony.Security.Modifiers.Add(new ColonyStatModifier
			{
				Value = value,
				Modifier = null,
				ModifierType = ColonyStatModifierType.Other
			});
		}
	}

	[Cheat(Name = "add_event_to_colony", Description = "Adds the given colony event to a planet's colony (optionally ignoring event requirements).", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void CheatAddEventToColony(BlueprintColonyEvent colonyEvent, BlueprintPlanet planet, bool ignoreColonyEventRequirements = false)
	{
		using (ContextData<IgnoreColonyEventRequirements>.RequestIf(ignoreColonyEventRequirements))
		{
			ColoniesGenerator.AddEventToColony(colonyEvent, planet);
		}
	}

	[Cheat(Name = "remove_event_from_colony", Description = "Removes the given colony event from colonies (with replace / exclusive-planet / allowed-planet options).", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void CheatRemoveEventFromColony(BlueprintColonyEvent colonyEvent, bool replaceWithOtherEvent = false, bool addToExclusivePlanet = false, bool ignoreColonyEventRequirements = false, bool removeFromAllowedPlanet = false)
	{
		using (ContextData<IgnoreColonyEventRequirements>.RequestIf(ignoreColonyEventRequirements))
		{
			ColoniesGenerator.RemoveEventFromColonies(colonyEvent, addToExclusivePlanet, replaceWithOtherEvent, removeFromAllowedPlanet);
		}
	}

	[Cheat(Name = "log_colonies_events", Description = "Logs each colony's planet and its colony events.", ExecutionPolicy = ExecutionPolicy.PlayMode)]
	public static void CheatLogColoniesEvents()
	{
		foreach (ColoniesState.ColonyData colony in Game.Instance.Player.ColoniesState.Colonies)
		{
			PFLog.Default.Log(string.Format("{0} : {1}", colony.Planet, string.Join(",", colony.Colony.AllEventsForColony.Select((BlueprintColonyEventsRoot.ColonyEventToTimer x) => x.ColonyEvent))));
		}
	}
}
