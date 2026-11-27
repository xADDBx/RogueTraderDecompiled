using System.Collections.Generic;
using Kingmaker.Networking.Serialization;
using Kingmaker.StateHasher.Hashers;
using StateHasher.Core;
using UnityEngine;

namespace Kingmaker.Achievements;

[HashRoot]
public class UnlockedGameAchievements : IHashable
{
	[GameStateInclude]
	private readonly HashSet<AchievementData> _unlockedAchievements = new HashSet<AchievementData>();

	public bool Contains(AchievementData achievementData)
	{
		if (achievementData != null)
		{
			return _unlockedAchievements.Contains(achievementData);
		}
		return false;
	}

	public void Initialize(List<AchievementEntity> fromLoadedSave)
	{
		_unlockedAchievements.Clear();
		foreach (AchievementEntity item in fromLoadedSave)
		{
			if (item.IsUnlocked)
			{
				_unlockedAchievements.Add(item.Data);
			}
		}
	}

	public void Add(AchievementData achievementData)
	{
		if (achievementData != null)
		{
			_unlockedAchievements.Add(achievementData);
		}
	}

	public virtual Hash128 GetHash128()
	{
		Hash128 result = default(Hash128);
		HashSet<AchievementData> unlockedAchievements = _unlockedAchievements;
		if (unlockedAchievements != null)
		{
			int num = 0;
			foreach (AchievementData item in unlockedAchievements)
			{
				num ^= Kingmaker.StateHasher.Hashers.SimpleBlueprintHasher.GetHash128(item).GetHashCode();
			}
			result.Append(num);
		}
		return result;
	}
}
