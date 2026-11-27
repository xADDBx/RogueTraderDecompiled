using Kingmaker.BarkBanters;
using Kingmaker.Blueprints;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;
using Newtonsoft.Json;

namespace Kingmaker.GameCommands;

[MemoryPackable(GenerateType.Object)]
public sealed class PlayBarkBanterGameCommand : GameCommand, IMemoryPackable<PlayBarkBanterGameCommand>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class PlayBarkBanterGameCommandFormatter : MemoryPackFormatter<PlayBarkBanterGameCommand>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref PlayBarkBanterGameCommand value)
		{
			PlayBarkBanterGameCommand.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref PlayBarkBanterGameCommand value)
		{
			PlayBarkBanterGameCommand.Deserialize(ref reader, ref value);
		}
	}

	[JsonProperty]
	[MemoryPackInclude]
	private BlueprintBarkBanterReference m_Banter;

	public override bool IsSynchronized => true;

	[JsonConstructor]
	[MemoryPackConstructor]
	private PlayBarkBanterGameCommand()
	{
	}

	public PlayBarkBanterGameCommand(BlueprintBarkBanter banter)
	{
		m_Banter = banter.ToReference<BlueprintBarkBanterReference>();
	}

	protected override void ExecuteInternal()
	{
		BlueprintBarkBanter banter = m_Banter?.Get();
		if (banter != null)
		{
			EventBus.RaiseEvent(delegate(IBarkBanterPlayedHandler e)
			{
				e.HandleBarkBanter(banter);
			});
		}
	}

	static PlayBarkBanterGameCommand()
	{
		RegisterFormatter();
	}

	[Preserve]
	public static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<PlayBarkBanterGameCommand>())
		{
			MemoryPackFormatterProvider.Register(new PlayBarkBanterGameCommandFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<PlayBarkBanterGameCommand[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<PlayBarkBanterGameCommand>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref PlayBarkBanterGameCommand? value)
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteObjectHeader(1);
		writer.WritePackable(in value.m_Banter);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref PlayBarkBanterGameCommand? value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = null;
			return;
		}
		BlueprintBarkBanterReference value2;
		if (memberCount == 1)
		{
			if (value != null)
			{
				value2 = value.m_Banter;
				reader.ReadPackable(ref value2);
				goto IL_006a;
			}
			value2 = reader.ReadPackable<BlueprintBarkBanterReference>();
		}
		else
		{
			if (memberCount > 1)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(PlayBarkBanterGameCommand), 1, memberCount);
				return;
			}
			value2 = ((value != null) ? value.m_Banter : null);
			if (memberCount != 0)
			{
				reader.ReadPackable(ref value2);
				_ = 1;
			}
			if (value != null)
			{
				goto IL_006a;
			}
		}
		value = new PlayBarkBanterGameCommand
		{
			m_Banter = value2
		};
		return;
		IL_006a:
		value.m_Banter = value2;
	}
}
