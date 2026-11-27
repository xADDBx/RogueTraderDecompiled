using Kingmaker.EntitySystem.Entities.Base;
using Kingmaker.Globalmap.Blueprints.Exploration;
using Kingmaker.Globalmap.ProcessionalMap;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;
using Newtonsoft.Json;

namespace Kingmaker.GameCommands;

[MemoryPackable(GenerateType.Object)]
public class InteractProcessionalPointOfInterestGameCommand : GameCommand, IMemoryPackable<InteractProcessionalPointOfInterestGameCommand>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class InteractProcessionalPointOfInterestGameCommandFormatter : MemoryPackFormatter<InteractProcessionalPointOfInterestGameCommand>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref InteractProcessionalPointOfInterestGameCommand value)
		{
			InteractProcessionalPointOfInterestGameCommand.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref InteractProcessionalPointOfInterestGameCommand value)
		{
			InteractProcessionalPointOfInterestGameCommand.Deserialize(ref reader, ref value);
		}
	}

	[JsonProperty]
	[MemoryPackInclude]
	private EntityRef<ProcessionalMapObjectEntity> m_MapObjectRef;

	[JsonProperty]
	[MemoryPackInclude]
	private BlueprintPointOfInterest m_Poi;

	public override bool IsSynchronized => true;

	[MemoryPackConstructor]
	private InteractProcessionalPointOfInterestGameCommand()
	{
	}

	[JsonConstructor]
	public InteractProcessionalPointOfInterestGameCommand(ProcessionalMapObjectEntity mapObject, BlueprintPointOfInterest poi)
	{
		m_MapObjectRef = mapObject;
		m_Poi = poi;
	}

	protected override void ExecuteInternal()
	{
		ProcessionalMapObjectEntity entity = m_MapObjectRef.Entity;
		if (entity != null && m_Poi != null)
		{
			Game.Instance.ProcessionalMapController.InteractWithPointOfInterest(entity, m_Poi);
		}
	}

	static InteractProcessionalPointOfInterestGameCommand()
	{
		RegisterFormatter();
	}

	[Preserve]
	public static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<InteractProcessionalPointOfInterestGameCommand>())
		{
			MemoryPackFormatterProvider.Register(new InteractProcessionalPointOfInterestGameCommandFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<InteractProcessionalPointOfInterestGameCommand[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<InteractProcessionalPointOfInterestGameCommand>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref InteractProcessionalPointOfInterestGameCommand? value)
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteObjectHeader(2);
		writer.WritePackable(in value.m_MapObjectRef);
		writer.WriteValue(in value.m_Poi);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref InteractProcessionalPointOfInterestGameCommand? value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = null;
			return;
		}
		EntityRef<ProcessionalMapObjectEntity> value2;
		BlueprintPointOfInterest value3;
		if (memberCount == 2)
		{
			if (value != null)
			{
				value2 = value.m_MapObjectRef;
				value3 = value.m_Poi;
				reader.ReadPackable(ref value2);
				reader.ReadValue(ref value3);
				goto IL_00a0;
			}
			value2 = reader.ReadPackable<EntityRef<ProcessionalMapObjectEntity>>();
			value3 = reader.ReadValue<BlueprintPointOfInterest>();
		}
		else
		{
			if (memberCount > 2)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(InteractProcessionalPointOfInterestGameCommand), 2, memberCount);
				return;
			}
			if (value == null)
			{
				value2 = default(EntityRef<ProcessionalMapObjectEntity>);
				value3 = null;
			}
			else
			{
				value2 = value.m_MapObjectRef;
				value3 = value.m_Poi;
			}
			if (memberCount != 0)
			{
				reader.ReadPackable(ref value2);
				if (memberCount != 1)
				{
					reader.ReadValue(ref value3);
					_ = 2;
				}
			}
			if (value != null)
			{
				goto IL_00a0;
			}
		}
		value = new InteractProcessionalPointOfInterestGameCommand
		{
			m_MapObjectRef = value2,
			m_Poi = value3
		};
		return;
		IL_00a0:
		value.m_MapObjectRef = value2;
		value.m_Poi = value3;
	}
}
