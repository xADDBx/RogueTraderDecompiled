using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Globalmap.ProcessionalMap;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;
using Newtonsoft.Json;

namespace Kingmaker.GameCommands;

[MemoryPackable(GenerateType.Object)]
public class ScanProcessionalMapObjectGameCommand : GameCommand, IMemoryPackable<ScanProcessionalMapObjectGameCommand>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class ScanProcessionalMapObjectGameCommandFormatter : MemoryPackFormatter<ScanProcessionalMapObjectGameCommand>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref ScanProcessionalMapObjectGameCommand value)
		{
			ScanProcessionalMapObjectGameCommand.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref ScanProcessionalMapObjectGameCommand value)
		{
			ScanProcessionalMapObjectGameCommand.Deserialize(ref reader, ref value);
		}
	}

	[JsonProperty]
	[MemoryPackInclude]
	private EntityRef<ProcessionalMapObjectEntity> m_MapObjectRef;

	public override bool IsSynchronized => true;

	[MemoryPackConstructor]
	private ScanProcessionalMapObjectGameCommand()
	{
	}

	[JsonConstructor]
	public ScanProcessionalMapObjectGameCommand(ProcessionalMapObjectEntity mapObject)
	{
		m_MapObjectRef = mapObject;
	}

	protected override void ExecuteInternal()
	{
		ProcessionalMapObjectEntity entity = m_MapObjectRef.Entity;
		if (entity != null)
		{
			Game.Instance.ProcessionalMapController.ScanMapObject(entity);
		}
	}

	static ScanProcessionalMapObjectGameCommand()
	{
		RegisterFormatter();
	}

	[Preserve]
	public static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<ScanProcessionalMapObjectGameCommand>())
		{
			MemoryPackFormatterProvider.Register(new ScanProcessionalMapObjectGameCommandFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<ScanProcessionalMapObjectGameCommand[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<ScanProcessionalMapObjectGameCommand>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref ScanProcessionalMapObjectGameCommand? value)
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteObjectHeader(1);
		writer.WritePackable(in value.m_MapObjectRef);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref ScanProcessionalMapObjectGameCommand? value)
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
				value2 = value.m_MapObjectRef;
				reader.ReadPackable(ref value2);
				goto IL_0070;
			}
			value2 = reader.ReadPackable<EntityRef<ProcessionalMapObjectEntity>>();
		}
		else
		{
			if (memberCount > 1)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(ScanProcessionalMapObjectGameCommand), 1, memberCount);
				return;
			}
			value2 = ((value != null) ? value.m_MapObjectRef : default(EntityRef<ProcessionalMapObjectEntity>));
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
		value = new ScanProcessionalMapObjectGameCommand
		{
			m_MapObjectRef = value2
		};
		return;
		IL_0070:
		value.m_MapObjectRef = value2;
	}
}
