using System;
using Kingmaker.BarkBanters;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;

namespace Kingmaker.Blueprints;

[Serializable]
[MemoryPackable(GenerateType.Object)]
public class BlueprintBarkBanterReference : BlueprintReference<BlueprintBarkBanter>, IMemoryPackable<BlueprintBarkBanterReference>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class BlueprintBarkBanterReferenceFormatter : MemoryPackFormatter<BlueprintBarkBanterReference>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref BlueprintBarkBanterReference value)
		{
			BlueprintBarkBanterReference.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref BlueprintBarkBanterReference value)
		{
			BlueprintBarkBanterReference.Deserialize(ref reader, ref value);
		}
	}

	static BlueprintBarkBanterReference()
	{
		RegisterFormatter();
	}

	[Preserve]
	public new static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<BlueprintBarkBanterReference>())
		{
			MemoryPackFormatterProvider.Register(new BlueprintBarkBanterReferenceFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<BlueprintBarkBanterReference[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<BlueprintBarkBanterReference>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref BlueprintBarkBanterReference? value)
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteObjectHeader(1);
		writer.WriteString(value.guid);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref BlueprintBarkBanterReference? value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = null;
			return;
		}
		string text;
		if (memberCount == 1)
		{
			if (value != null)
			{
				text = value.guid;
				text = reader.ReadString();
				goto IL_0068;
			}
			text = reader.ReadString();
		}
		else
		{
			if (memberCount > 1)
			{
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(BlueprintBarkBanterReference), 1, memberCount);
				return;
			}
			text = ((value != null) ? value.guid : null);
			if (memberCount != 0)
			{
				text = reader.ReadString();
				_ = 1;
			}
			if (value != null)
			{
				goto IL_0068;
			}
		}
		value = new BlueprintBarkBanterReference
		{
			guid = text
		};
		return;
		IL_0068:
		value.guid = text;
	}
}
