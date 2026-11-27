using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Globalmap.ProcessionalMap;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;
using Newtonsoft.Json;

namespace Kingmaker.GameCommands;

[MemoryPackable(GenerateType.Object)]
public class RunProcessionalMapObjectInteractionGameCommand : GameCommand, IMemoryPackable<RunProcessionalMapObjectInteractionGameCommand>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class RunProcessionalMapObjectInteractionGameCommandFormatter : MemoryPackFormatter<RunProcessionalMapObjectInteractionGameCommand>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref RunProcessionalMapObjectInteractionGameCommand value)
		{
			RunProcessionalMapObjectInteractionGameCommand.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref RunProcessionalMapObjectInteractionGameCommand value)
		{
			RunProcessionalMapObjectInteractionGameCommand.Deserialize(ref reader, ref value);
		}
	}

	[JsonProperty]
	[MemoryPackInclude]
	private EntityRef<ProcessionalMapObjectEntity> m_MapObjectRef;

	[JsonProperty]
	[MemoryPackInclude]
	private int m_InteractionIndex;

	public override bool IsSynchronized => true;

	[MemoryPackConstructor]
	private RunProcessionalMapObjectInteractionGameCommand()
	{
	}

	[JsonConstructor]
	public RunProcessionalMapObjectInteractionGameCommand(ProcessionalMapObjectEntity mapObject, int interactionIndex)
	{
		m_MapObjectRef = mapObject;
		m_InteractionIndex = interactionIndex;
	}

	protected override void ExecuteInternal()
	{
		ProcessionalMapObjectEntity entity = m_MapObjectRef.Entity;
		List<ProcessionalMapObjectInteraction> list = entity?.Blueprint?.Interactions;
		if (list != null && m_InteractionIndex >= 0 && m_InteractionIndex < list.Count)
		{
			Game.Instance.ProcessionalMapController.RunInteraction(entity, list[m_InteractionIndex]);
		}
	}

	static RunProcessionalMapObjectInteractionGameCommand()
	{
		RegisterFormatter();
	}

	[Preserve]
	public static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<RunProcessionalMapObjectInteractionGameCommand>())
		{
			MemoryPackFormatterProvider.Register(new RunProcessionalMapObjectInteractionGameCommandFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<RunProcessionalMapObjectInteractionGameCommand[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<RunProcessionalMapObjectInteractionGameCommand>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref RunProcessionalMapObjectInteractionGameCommand? value)
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteObjectHeader(2);
		writer.WritePackable(in value.m_MapObjectRef);
		writer.WriteUnmanaged(in value.m_InteractionIndex);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref RunProcessionalMapObjectInteractionGameCommand? value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = null;
			return;
		}
		EntityRef<ProcessionalMapObjectEntity> value2;
		int value3;
		if (memberCount == 2)
		{
			if (value != null)
			{
				value2 = value.m_MapObjectRef;
				value3 = value.m_InteractionIndex;
				reader.ReadPackable(ref value2);
				reader.ReadUnmanaged<int>(out value3);
				goto IL_00a1;
			}
			value2 = reader.ReadPackable<EntityRef<ProcessionalMapObjectEntity>>();
			reader.ReadUnmanaged<int>(out value3);
		}
		else
		{
			if (memberCount > 2)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(RunProcessionalMapObjectInteractionGameCommand), 2, memberCount);
				return;
			}
			if (value == null)
			{
				value2 = default(EntityRef<ProcessionalMapObjectEntity>);
				value3 = 0;
			}
			else
			{
				value2 = value.m_MapObjectRef;
				value3 = value.m_InteractionIndex;
			}
			if (memberCount != 0)
			{
				reader.ReadPackable(ref value2);
				if (memberCount != 1)
				{
					reader.ReadUnmanaged<int>(out value3);
					_ = 2;
				}
			}
			if (value != null)
			{
				goto IL_00a1;
			}
		}
		value = new RunProcessionalMapObjectInteractionGameCommand
		{
			m_MapObjectRef = value2,
			m_InteractionIndex = value3
		};
		return;
		IL_00a1:
		value.m_MapObjectRef = value2;
		value.m_InteractionIndex = value3;
	}
}
