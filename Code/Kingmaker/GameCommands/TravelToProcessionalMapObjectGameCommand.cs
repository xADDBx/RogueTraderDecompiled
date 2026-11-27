using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Globalmap.ProcessionalMap;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;
using Newtonsoft.Json;

namespace Kingmaker.GameCommands;

[MemoryPackable(GenerateType.Object)]
public class TravelToProcessionalMapObjectGameCommand : GameCommand, IMemoryPackable<TravelToProcessionalMapObjectGameCommand>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class TravelToProcessionalMapObjectGameCommandFormatter : MemoryPackFormatter<TravelToProcessionalMapObjectGameCommand>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref TravelToProcessionalMapObjectGameCommand value)
		{
			TravelToProcessionalMapObjectGameCommand.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref TravelToProcessionalMapObjectGameCommand value)
		{
			TravelToProcessionalMapObjectGameCommand.Deserialize(ref reader, ref value);
		}
	}

	[JsonProperty]
	[MemoryPackInclude]
	private EntityRef<ProcessionalMapObjectEntity> m_DestinationRef;

	public override bool IsSynchronized => true;

	[MemoryPackConstructor]
	private TravelToProcessionalMapObjectGameCommand()
	{
	}

	[JsonConstructor]
	public TravelToProcessionalMapObjectGameCommand(ProcessionalMapObjectEntity destination)
	{
		m_DestinationRef = destination;
	}

	protected override void ExecuteInternal()
	{
		ProcessionalMapObjectEntity entity = m_DestinationRef.Entity;
		if (entity != null)
		{
			Game.Instance.ProcessionalMapController.TravelTo(entity);
		}
	}

	static TravelToProcessionalMapObjectGameCommand()
	{
		RegisterFormatter();
	}

	[Preserve]
	public static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<TravelToProcessionalMapObjectGameCommand>())
		{
			MemoryPackFormatterProvider.Register(new TravelToProcessionalMapObjectGameCommandFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<TravelToProcessionalMapObjectGameCommand[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<TravelToProcessionalMapObjectGameCommand>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref TravelToProcessionalMapObjectGameCommand? value)
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteObjectHeader(1);
		writer.WritePackable(in value.m_DestinationRef);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref TravelToProcessionalMapObjectGameCommand? value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = null;
			return;
		}
		EntityRef<ProcessionalMapObjectEntity> value2;
		if (memberCount == 1)
		{
			if (value != null)
			{
				value2 = value.m_DestinationRef;
				reader.ReadPackable(ref value2);
				goto IL_0070;
			}
			value2 = reader.ReadPackable<EntityRef<ProcessionalMapObjectEntity>>();
		}
		else
		{
			if (memberCount > 1)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(TravelToProcessionalMapObjectGameCommand), 1, memberCount);
				return;
			}
			value2 = ((value != null) ? value.m_DestinationRef : default(EntityRef<ProcessionalMapObjectEntity>));
			if (memberCount != 0)
			{
				reader.ReadPackable(ref value2);
				_ = 1;
			}
			if (value != null)
			{
				goto IL_0070;
			}
		}
		value = new TravelToProcessionalMapObjectGameCommand
		{
			m_DestinationRef = value2
		};
		return;
		IL_0070:
		value.m_DestinationRef = value2;
	}
}
