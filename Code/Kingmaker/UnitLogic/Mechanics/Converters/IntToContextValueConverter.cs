using System;
using Newtonsoft.Json;

namespace Kingmaker.UnitLogic.Mechanics.Converters;

public class IntToContextValueConverter : JsonConverter
{
	public override bool CanWrite => false;

	public override bool CanConvert(Type objectType)
	{
		return typeof(ContextValue).IsAssignableFrom(objectType);
	}

	public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
	{
		switch (reader.TokenType)
		{
		case JsonToken.Null:
			return null;
		case JsonToken.Integer:
		{
			ContextValue obj2 = (ContextValue)Activator.CreateInstance(objectType);
			obj2.ValueType = ContextValueType.Simple;
			obj2.Value = Convert.ToInt32(reader.Value);
			return obj2;
		}
		case JsonToken.StartObject:
		{
			object obj = Activator.CreateInstance(objectType);
			serializer.Populate(reader, obj);
			return obj;
		}
		default:
			throw new JsonSerializationException($"Cannot read {reader.TokenType} as {objectType.Name}");
		}
	}

	public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
	{
		throw new NotSupportedException();
	}
}
