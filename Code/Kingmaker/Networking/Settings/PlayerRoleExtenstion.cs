using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Entities.Base;

namespace Kingmaker.Networking.Settings;

public static class PlayerRoleExtenstion
{
	public static bool Can(this PlayerRole playerRole, Entity entity)
	{
		return playerRole.Can(entity, NetworkingManager.LocalNetPlayer);
	}

	public static bool Can(this PlayerRole playerRole, Entity entity, NetPlayer player)
	{
		return playerRole.Can(entity.GetRoleEntityId(), player);
	}

	public static string GetRoleEntityId(this Entity entity)
	{
		if (entity is StarshipEntity)
		{
			return Game.Instance.Player.MainCharacter.Id;
		}
		if (entity is BaseUnitEntity { IsPet: not false, Master: not null } baseUnitEntity)
		{
			return baseUnitEntity.Master.UniqueId;
		}
		return entity.UniqueId;
	}
}
