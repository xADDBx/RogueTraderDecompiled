using System;
using Kingmaker.Achievements;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;

namespace Kingmaker.Blueprints;

[Serializable]
[MemoryPackable(GenerateType.Object)]
public class AchievementDataReference : BlueprintReference<AchievementData>, IMemoryPackable<AchievementDataReference>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class AchievementDataReferenceFormatter : MemoryPackFormatter<AchievementDataReference>
	{
		[Preserve]
		public override void Serialize(ref MemoryPackWriter writer, ref AchievementDataReference value)
		{
			AchievementDataReference.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref AchievementDataReference value)
		{
			AchievementDataReference.Deserialize(ref reader, ref value);
		}
	}

	static AchievementDataReference()
	{
		RegisterFormatter();
	}

	[Preserve]
	public new static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<AchievementDataReference>())
		{
			MemoryPackFormatterProvider.Register(new AchievementDataReferenceFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<AchievementDataReference[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<AchievementDataReference>());
		}
	}

	[Preserve]
	public static void Serialize(ref MemoryPackWriter writer, ref AchievementDataReference? value)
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
	public static void Deserialize(ref MemoryPackReader reader, ref AchievementDataReference? value)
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
				MemoryPackSerializationException.ThrowInvalidPropertyCount(typeof(AchievementDataReference), 1, memberCount);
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
		value = new AchievementDataReference
		{
			guid = text
		};
		return;
		IL_0068:
		value.guid = text;
	}
}
