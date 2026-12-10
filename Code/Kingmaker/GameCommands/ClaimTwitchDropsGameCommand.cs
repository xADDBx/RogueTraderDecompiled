using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Root;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;
using Newtonsoft.Json;

namespace Kingmaker.GameCommands;

[MemoryPackable(GenerateType.Object)]
public class ClaimTwitchDropsGameCommand : GameCommand, IMemoryPackable<ClaimTwitchDropsGameCommand>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class ClaimTwitchDropsGameCommandFormatter : MemoryPackFormatter<ClaimTwitchDropsGameCommand>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref ClaimTwitchDropsGameCommand value)
		{
			ClaimTwitchDropsGameCommand.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref ClaimTwitchDropsGameCommand value)
		{
			ClaimTwitchDropsGameCommand.Deserialize(ref reader, ref value);
		}
	}

	[JsonProperty]
	[MemoryPackInclude]
	private List<string> _twitchIds;

	public override bool IsSynchronized => true;

	[MemoryPackConstructor]
	private ClaimTwitchDropsGameCommand()
	{
	}

	[JsonConstructor]
	public ClaimTwitchDropsGameCommand(List<string> twitchIds)
	{
		_twitchIds = twitchIds;
	}

	protected override void ExecuteInternal()
	{
		if (_twitchIds == null)
		{
			return;
		}
		Player player = Game.Instance.Player;
		IReadOnlyList<BlueprintTwitchRoot.DropsReward> dropsRewards = BlueprintRoot.Instance.TwitchRoot.DropsRewards;
		foreach (string twitchId in _twitchIds)
		{
			if (player.ClaimedTwitchDrops.Contains(twitchId))
			{
				continue;
			}
			BlueprintTwitchRoot.DropsReward dropsReward = dropsRewards.FirstOrDefault((BlueprintTwitchRoot.DropsReward r) => r.TwitchId == twitchId);
			if (dropsReward == null)
			{
				continue;
			}
			foreach (BlueprintTwitchRoot.DropsRewardItem rewardItem in dropsReward.RewardItems)
			{
				player.Inventory.Add(rewardItem.Item, rewardItem.Count);
			}
			player.ClaimedTwitchDrops.Add(twitchId);
		}
	}

	static ClaimTwitchDropsGameCommand()
	{
		RegisterFormatter();
	}

	[Preserve]
	public static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<ClaimTwitchDropsGameCommand>())
		{
			MemoryPackFormatterProvider.Register(new ClaimTwitchDropsGameCommandFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<ClaimTwitchDropsGameCommand[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<ClaimTwitchDropsGameCommand>());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<List<string>>())
		{
			MemoryPackFormatterProvider.Register(new ListFormatter<string>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref ClaimTwitchDropsGameCommand? value)
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteObjectHeader(1);
		writer.WriteValue(in value._twitchIds);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref ClaimTwitchDropsGameCommand? value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = null;
			return;
		}
		List<string> value2;
		if (memberCount == 1)
		{
			if (value != null)
			{
				value2 = value._twitchIds;
				reader.ReadValue(ref value2);
				goto IL_006a;
			}
			value2 = reader.ReadValue<List<string>>();
		}
		else
		{
			if (memberCount > 1)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(ClaimTwitchDropsGameCommand), 1, memberCount);
				return;
			}
			value2 = ((value != null) ? value._twitchIds : null);
			if (memberCount != 0)
			{
				reader.ReadValue(ref value2);
				_ = 1;
			}
			if (value != null)
			{
				goto IL_006a;
			}
		}
		value = new ClaimTwitchDropsGameCommand
		{
			_twitchIds = value2
		};
		return;
		IL_006a:
		value._twitchIds = value2;
	}
}
