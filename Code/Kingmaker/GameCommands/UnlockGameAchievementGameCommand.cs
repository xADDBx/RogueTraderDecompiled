using Kingmaker.Achievements;
using Kingmaker.Blueprints;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;
using Newtonsoft.Json;

namespace Kingmaker.GameCommands;

[MemoryPackable(GenerateType.Object)]
public sealed class UnlockGameAchievementGameCommand : GameCommand, IMemoryPackable<UnlockGameAchievementGameCommand>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class UnlockGameAchievementGameCommandFormatter : MemoryPackFormatter<UnlockGameAchievementGameCommand>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref UnlockGameAchievementGameCommand value)
		{
			UnlockGameAchievementGameCommand.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref UnlockGameAchievementGameCommand value)
		{
			UnlockGameAchievementGameCommand.Deserialize(ref reader, ref value);
		}
	}

	[JsonProperty]
	[MemoryPackInclude]
	private readonly AchievementDataReference m_Achievement;

	public override bool IsSynchronized => true;

	public override bool IsForcedSynced => true;

	[JsonConstructor]
	private UnlockGameAchievementGameCommand()
	{
	}

	[MemoryPackConstructor]
	private UnlockGameAchievementGameCommand(AchievementDataReference m_achievement)
	{
		m_Achievement = m_achievement;
	}

	public UnlockGameAchievementGameCommand(AchievementData achievement)
	{
		m_Achievement = achievement.ToReference<AchievementDataReference>();
	}

	protected override void ExecuteInternal()
	{
		AchievementData achievementData = m_Achievement?.Get();
		if (achievementData == null)
		{
			PFLog.GameCommands.Error(string.Format("[{0}] achievement not found: {1}", "UnlockGameAchievementGameCommand", m_Achievement));
		}
		else
		{
			Game.Instance.Player.Achievements.UnlockGameAchievement(achievementData);
		}
	}

	static UnlockGameAchievementGameCommand()
	{
		RegisterFormatter();
	}

	[Preserve]
	public static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<UnlockGameAchievementGameCommand>())
		{
			MemoryPackFormatterProvider.Register(new UnlockGameAchievementGameCommandFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<UnlockGameAchievementGameCommand[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<UnlockGameAchievementGameCommand>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref UnlockGameAchievementGameCommand? value)
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteObjectHeader(1);
		writer.WritePackable(in value.m_Achievement);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref UnlockGameAchievementGameCommand? value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = null;
			return;
		}
		AchievementDataReference value2;
		if (memberCount == 1)
		{
			if (value == null)
			{
				value2 = reader.ReadPackable<AchievementDataReference>();
			}
			else
			{
				value2 = value.m_Achievement;
				reader.ReadPackable(ref value2);
			}
		}
		else
		{
			if (memberCount > 1)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(UnlockGameAchievementGameCommand), 1, memberCount);
				return;
			}
			value2 = ((value != null) ? value.m_Achievement : null);
			if (memberCount != 0)
			{
				reader.ReadPackable(ref value2);
				_ = 1;
			}
			_ = value;
		}
		value = new UnlockGameAchievementGameCommand(value2);
	}
}
